// WinForms / .NET 6+ (Windows). No third-party dependencies.
using System;
using System.Buffers.Binary;
using System.ComponentModel;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AssetReferenceViewer;

/// <summary>Layered: stable columns. ForceDirected: animated spring/repulsion layout.</summary>
public enum GraphLayoutMode { Layered, ForceDirected }

public sealed class AssetInfo
{
    public ulong Id { get; }
    public List<byte> Data { get; }
    public string Name { get; }

    // Accepts wmlTypeID (or any other enum) without requiring this file to know
    // the namespace in which your wmlTypeID enum is declared.
    public Enum? Type { get; }

    // The type parameter is optional to preserve existing AssetInfo(...) calls.
    public AssetInfo(ulong id, List<byte> data, string? name = null, Enum? type = null)
    {
        Id = id;
        Data = data ?? throw new ArgumentNullException(nameof(data));
        Name = string.IsNullOrWhiteSpace(name) ? $"0x{id:X16}" : name;
        Type = type;
    }
}

public sealed class AssetReferenceGraph : Control
{
    // Extra room for the type header, up to two lines of name, and UID.
    private const float NodeWidth = 276f;
    private const float NodeHeight = 112f;
    private const float HorizontalSpacing = 372f;
    private const float VerticalSpacing = 156f;
    private const float TypeHeaderHeight = 27f;

    private enum EdgeKind { AwayFromFocus, TowardFocus, SharedOrCyclic }

    private static readonly Color AwayColor = Color.FromArgb(25, 122, 163);
    private static readonly Color TowardColor = Color.FromArgb(213, 108, 38);
    private static readonly Color SharedColor = Color.FromArgb(132, 82, 170);
    private static readonly Color FocusOutline = Color.FromArgb(194, 127, 28);
    private static readonly Color AncestorOutline = Color.FromArgb(78, 117, 191);
    private static readonly Color DescendantOutline = Color.FromArgb(92, 111, 123);

    private readonly Dictionary<ulong, AssetInfo> _assets = new();
    private readonly Dictionary<ulong, HashSet<ulong>> _outgoing = new();
    private readonly Dictionary<ulong, HashSet<ulong>> _incoming = new();
    private readonly Dictionary<ulong, PointF> _positions = new();
    private readonly Dictionary<ulong, int> _layers = new();
    private readonly HashSet<ulong> _ancestorsOnly = new();
    private readonly List<(ulong From, ulong To, EdgeKind Kind)> _edges = new();
    private readonly HashSet<(ulong From, ulong To)> _reciprocalEdges = new();
    private readonly List<ulong> _drawOrder = new();
    private readonly ToolTip _nodeToolTip = new()
    {
        InitialDelay = 350,
        ReshowDelay = 100,
        AutoPopDelay = 12000,
        ShowAlways = true
    };

    private ulong _focusId;
    private float _zoom = 1f;
    private PointF _pan;
    private Size _lastClientSize;
    private ulong? _draggedNode;
    private ulong? _hoveredNode;
    private bool _panning;
    private Point _previousMouse;
    private Func<Enum?, Color>? _typeColorSelector;

    private readonly System.Windows.Forms.Timer _physicsTimer;
    private readonly Dictionary<ulong, Vector2> _velocities = new();
    private GraphLayoutMode _layoutMode = GraphLayoutMode.Layered;
    private bool _physicsIsAwake;
    private int _stableFrames;
    private int _physicsTicks;
    private bool _showLayoutToggle = true;
    private float _idealLinkLength = 320f;
    private float _arrowheadSizePixels = 20f;
    private float _springAttractionStrength = 1f;
    private float _springCompressionStrength = 1f;
    private float _nodeRepulsionStrength = 1f;
    private float _nodeCollisionStrength = 1f;
    private float _rightwardFlowStrength = 1f;

    // One spring-length multiplier per visible edge, calculated when the
    // focus changes (or the spacing setting changes), not every physics tick.
    private readonly List<float> _springLengthMultipliers = new();
    private float _connectivitySpacingStrength = 0.18f;

    /// <summary>
    /// Switching to ForceDirected retains current node positions as the starting
    /// point, then continuously relaxes the graph. Switching back recomputes the
    /// original layered layout. Defaults to Layered for backwards compatibility.
    /// </summary>
    [Category("Layout")]
    [DefaultValue(GraphLayoutMode.Layered)]
    public GraphLayoutMode LayoutMode
    {
        get => _layoutMode;
        set
        {
            if (!Enum.IsDefined(typeof(GraphLayoutMode), value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_layoutMode == value) return;
            _layoutMode = value;
            if (value == GraphLayoutMode.Layered)
            {
                StopPhysics();
                ArrangeLayered();
            }
            else
            {
                if (_positions.Count != _layers.Count)
                    ArrangeLayered();
                WakePhysics(clearVelocities: true);
            }
            Invalidate();
        }
    }

    /// <summary>Show a small clickable Layered/Physics switch at the top right.</summary>
    [Category("Layout")]
    [DefaultValue(true)]
    public bool ShowLayoutToggle
    {
        get => _showLayoutToggle;
        set { _showLayoutToggle = value; Invalidate(); }
    }

    /// <summary>
    /// Arrowhead length in screen pixels at normal zoom. The renderer compensates
    /// for the graph zoom so arrowheads stay readable when zoomed out, with a
    /// small additional boost (up to 35%) at very low zoom levels.
    /// </summary>
    [Category("Appearance")]
    [DefaultValue(20f)]
    public float ArrowheadSizePixels
    {
        get => _arrowheadSizePixels;
        set
        {
            if (!float.IsFinite(value) || value < 8f || value > 60f)
                throw new ArgumentOutOfRangeException(nameof(value), "Use 8..60 screen pixels.");
            if (_arrowheadSizePixels == value) return;
            _arrowheadSizePixels = value;
            Invalidate();
        }
    }

    /// <summary>Preferred center-to-center distance of linked nodes in physics mode.</summary>
    [Category("Layout")]
    [DefaultValue(320f)]
    public float IdealLinkLength
    {
        get => _idealLinkLength;
        set
        {
            if (!float.IsFinite(value) || value < 180f || value > 3000f)
                throw new ArgumentOutOfRangeException(nameof(value), "Use 180..3000 world pixels.");
            _idealLinkLength = value;
            WakePhysics(clearVelocities: false);
        }
    }

    /// <summary>
    /// Controls how much longer springs become around highly connected assets.
    /// 0 disables degree-based spacing; 0.18 (default) adds moderate breathing room.
    /// Uses only the edges visible in the current graph, so excluded sibling
    /// references cannot affect the arrangement. Clamped to 2.1x base length.
    /// </summary>
    [Category("Layout")]
    [DefaultValue(0.18f)]
    public float ConnectivitySpacingStrength
    {
        get => _connectivitySpacingStrength;
        set
        {
            if (!float.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentOutOfRangeException(nameof(value), "Use 0..1; 0 disables adaptive spacing.");
            if (_connectivitySpacingStrength == value) return;
            _connectivitySpacingStrength = value;
            UpdateSpringLengthMultipliers();
            WakePhysics(clearVelocities: false);
        }
    }

    /// <summary>
    /// Physics only: strength of springs when directly linked nodes are farther
    /// apart than their desired distance. 0 disables pulling. Default: 1.
    /// </summary>
    [Category("Physics")]
    [DefaultValue(1f)]
    public float SpringAttractionStrength
    {
        get => _springAttractionStrength;
        set => SetPhysicsStrength(ref _springAttractionStrength, value, nameof(SpringAttractionStrength));
    }

    /// <summary>
    /// Physics only: strength of springs when directly linked nodes are too close.
    /// 0 disables spring pushing (collision avoidance still works). Default: 1.
    /// </summary>
    [Category("Physics")]
    [DefaultValue(1f)]
    public float SpringCompressionStrength
    {
        get => _springCompressionStrength;
        set => SetPhysicsStrength(ref _springCompressionStrength, value, nameof(SpringCompressionStrength));
    }

    /// <summary>
    /// Physics only: repulsion between ALL nearby pairs of nodes, regardless
    /// of whether they are linked. 0 disables distance-based repulsion.
    /// </summary>
    [Category("Physics")]
    [DefaultValue(1f)]
    public float NodeRepulsionStrength
    {
        get => _nodeRepulsionStrength;
        set => SetPhysicsStrength(ref _nodeRepulsionStrength, value, nameof(NodeRepulsionStrength));
    }

    /// <summary>
    /// Physics only: extra force that separates overlapping node rectangles.
    /// Independent of general node repulsion; 0 disables collision pushing.
    /// </summary>
    [Category("Physics")]
    [DefaultValue(1f)]
    public float NodeCollisionStrength
    {
        get => _nodeCollisionStrength;
        set => SetPhysicsStrength(ref _nodeCollisionStrength, value, nameof(NodeCollisionStrength));
    }

    /// <summary>
    /// Physics only: softly encourages references to flow from left to right.
    /// Applies only between the two endpoints of a visible, non-cyclic edge;
    /// there is no pull toward any global position or unrelated node.
    /// A directed cycle cannot have every edge point right, so cyclic edges
    /// are exempt from this preference. 0 disables the bias. Default: 1.
    /// </summary>
    [Category("Physics")]
    [DefaultValue(1f)]
    public float RightwardFlowStrength
    {
        get => _rightwardFlowStrength;
        set => SetPhysicsStrength(ref _rightwardFlowStrength, value, nameof(RightwardFlowStrength));
    }

    private void SetPhysicsStrength(ref float field, float value, string propertyName)
    {
        if (!float.IsFinite(value) || value < 0f || value > 5f)
            throw new ArgumentOutOfRangeException(propertyName, "Use a multiplier between 0 and 5.");
        if (field == value) return;
        field = value;
        WakePhysics(clearVelocities: true);
        Invalidate();
    }

    /// <summary>
    /// Optional override for type colors. Return a dark, saturated accent color;
    /// the graph automatically generates a matching pastel node background.
    /// The default color assignment is deterministic based on the enum type/name.
    /// </summary>
    public Func<Enum?, Color>? TypeColorSelector
    {
        get => _typeColorSelector;
        set { _typeColorSelector = value; Invalidate(); }
    }

    /// <summary>
    /// Screen coordinate supplied as the second argument, suitable for
    /// ContextMenuStrip.Show(point).
    /// </summary>
    public event Action<AssetInfo, Point>? AssetRightClicked;

    public AssetReferenceGraph()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = Color.FromArgb(248, 250, 253);
        _lastClientSize = ClientSize;
        _pan = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
        _physicsTimer = new System.Windows.Forms.Timer { Interval = 30 };
        _physicsTimer.Tick += OnPhysicsTick;
    }

    public void SetAssets(IEnumerable<AssetInfo> assets, ulong focusId)
    {
        ArgumentNullException.ThrowIfNull(assets);
        StopPhysics();
        _assets.Clear();
        _outgoing.Clear();
        _incoming.Clear();

        // Keep the FIRST asset for each UID; skip subsequent duplicates entirely.
        foreach (AssetInfo asset in assets)
        {
            if (!_assets.TryAdd(asset.Id, asset))
                continue;

            _outgoing.Add(asset.Id, new HashSet<ulong>());
            _incoming.Add(asset.Id, new HashSet<ulong>());
        }

        // UIDs are 8-byte aligned. Recognize either byte order.
        foreach (AssetInfo asset in _assets.Values)
        {
            ReadOnlySpan<byte> bytes = CollectionsMarshal.AsSpan(asset.Data);
            for (int offset = 0; offset <= bytes.Length - sizeof(ulong); offset += sizeof(ulong))
            {
                ReadOnlySpan<byte> segment = bytes.Slice(offset, sizeof(ulong));
                AddReference(asset.Id, BinaryPrimitives.ReadUInt64LittleEndian(segment));
                AddReference(asset.Id, BinaryPrimitives.ReadUInt64BigEndian(segment));
            }
        }

        SetFocusAsset(focusId);
    }

    private void AddReference(ulong sourceId, ulong targetId)
    {
        if (sourceId == targetId || !_assets.ContainsKey(targetId))
            return; // Ignore self references and unknown UIDs.

        if (_outgoing[sourceId].Add(targetId))
            _incoming[targetId].Add(sourceId);
    }

    public void SetFocusAsset(ulong focusId)
    {
        if (!_assets.ContainsKey(focusId))
            throw new ArgumentException($"Unknown asset ID: 0x{focusId:X16}", nameof(focusId));

        StopPhysics();
        _focusId = focusId;

        // Keep edge sets separate: their membership determines arrow colors.
        var awayEdges = new HashSet<(ulong From, ulong To)>();
        var towardEdges = new HashSet<(ulong From, ulong To)>();
        Dictionary<ulong, int> descendants = Traverse(focusId, _outgoing, false, awayEdges);
        Dictionary<ulong, int> ancestors = Traverse(focusId, _incoming, true, towardEdges);

        // Ancestors are left of focus, descendants are right. A node reachable
        // in both directions belongs to a cycle and uses descendant placement.
        var levels = new Dictionary<ulong, int>(descendants);
        _ancestorsOnly.Clear();
        foreach (var pair in ancestors)
        {
            if (levels.TryAdd(pair.Key, -pair.Value))
                _ancestorsOnly.Add(pair.Key);
        }

        _layers.Clear();
        foreach (var pair in levels)
            _layers.Add(pair.Key, pair.Value);

        _drawOrder.Clear();
        _drawOrder.AddRange(_layers.Keys.Where(id => id != _focusId));
        _drawOrder.Add(_focusId);

        _edges.Clear();
        _reciprocalEdges.Clear();
        // Use strongly connected components (SCCs) to detect every edge that
        // participates in a directed cycle. The previous away/toward overlap
        // heuristic missed descendant-only and ancestor-only cycles.
        HashSet<(ulong From, ulong To)> visibleEdges = awayEdges.Union(towardEdges).ToHashSet();
        HashSet<(ulong From, ulong To)> cyclicEdges = FindCyclicEdges(_layers.Keys, visibleEdges);

        foreach (var edge in visibleEdges.OrderBy(edge => edge.From).ThenBy(edge => edge.To))
        {
            EdgeKind kind = cyclicEdges.Contains(edge)
                ? EdgeKind.SharedOrCyclic
                : awayEdges.Contains(edge)
                    ? EdgeKind.AwayFromFocus
                    : EdgeKind.TowardFocus;
            _edges.Add((edge.From, edge.To, kind));

            // Both arrows of a two-way reference need separate, straight
            // tracks so their opposite arrowheads don't overlap visually.
            if (visibleEdges.Contains((edge.To, edge.From)))
                _reciprocalEdges.Add(edge);
        }
        UpdateSpringLengthMultipliers();

        // Layout after the edges are known, so connected nodes can influence
        // each other's placement. This does not change the visible edge set.
        AutoArrange();
        _hoveredNode = null;
        _nodeToolTip.SetToolTip(this, string.Empty);
        ResetView();
    }

    /// <summary>
    /// Returns edges that belong to a directed cycle in the visible graph.
    /// Kosaraju's SCC algorithm is iterative to avoid stack overflow on large
    /// archives. An edge is cyclic exactly when its endpoints belong to the
    /// same strongly connected component (with more than one node, since
    /// self-references are intentionally omitted).
    /// </summary>
    private static HashSet<(ulong From, ulong To)> FindCyclicEdges(
        IEnumerable<ulong> visibleNodes,
        HashSet<(ulong From, ulong To)> visibleEdges)
    {
        var forward = visibleNodes.ToDictionary(id => id, _ => new List<ulong>());
        var backward = visibleNodes.ToDictionary(id => id, _ => new List<ulong>());
        foreach (var edge in visibleEdges)
        {
            forward[edge.From].Add(edge.To);
            backward[edge.To].Add(edge.From);
        }

        var visited = new HashSet<ulong>();
        var finishingOrder = new List<ulong>(forward.Count);
        foreach (ulong start in forward.Keys)
        {
            if (!visited.Add(start)) continue;
            var dfs = new Stack<(ulong Node, int NextNeighbor)>();
            dfs.Push((start, 0));
            while (dfs.Count != 0)
            {
                var (node, neighborIndex) = dfs.Pop();
                if (neighborIndex == forward[node].Count)
                {
                    finishingOrder.Add(node);
                    continue;
                }

                dfs.Push((node, neighborIndex + 1));
                ulong next = forward[node][neighborIndex];
                if (visited.Add(next))
                    dfs.Push((next, 0));
            }
        }

        var componentOf = new Dictionary<ulong, int>(forward.Count);
        var componentSizes = new List<int>();
        for (int i = finishingOrder.Count - 1; i >= 0; i--)
        {
            ulong start = finishingOrder[i];
            if (componentOf.ContainsKey(start)) continue;

            int component = componentSizes.Count;
            int size = 0;
            var dfs = new Stack<ulong>();
            dfs.Push(start);
            componentOf.Add(start, component);
            while (dfs.Count != 0)
            {
                ulong node = dfs.Pop();
                size++;
                foreach (ulong previous in backward[node])
                    if (componentOf.TryAdd(previous, component))
                        dfs.Push(previous);
            }
            componentSizes.Add(size);
        }

        var result = new HashSet<(ulong From, ulong To)>();
        foreach (var edge in visibleEdges)
            if (componentOf[edge.From] == componentOf[edge.To] &&
                componentSizes[componentOf[edge.From]] > 1)
                result.Add(edge);
        return result;
    }

    /// <summary>
    /// Rebuilds the visual layout to reduce edge crossings and overlaps.
    /// Does not alter which nodes or edges are visible, or reset pan/zoom.
    /// Call this after manual dragging to tidy the graph again (or press L).
    /// </summary>
    public void AutoArrange()
    {
        ArrangeLayered();
        if (_layoutMode == GraphLayoutMode.ForceDirected)
            WakePhysics(clearVelocities: true);
    }

    private void ArrangeLayered()
    {
        _positions.Clear();
        if (_layers.Count == 0)
        {
            Invalidate();
            return;
        }

        // Layer columns remain fixed to preserve the incoming -> focus ->
        // outgoing mental model. Only the ordering/vertical positions change.
        var columns = _layers.GroupBy(p => p.Value)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Key).OrderBy(id => id).ToList());
        int[] keys = columns.Keys.OrderBy(k => k).ToArray();

        var neighbors = _layers.Keys.ToDictionary(id => id, _ => new List<ulong>());
        foreach (var edge in _edges)
        {
            neighbors[edge.From].Add(edge.To);
            neighbors[edge.To].Add(edge.From);
        }

        // Sugiyama-style barycenter passes. A node is placed near the center
        // of its connected nodes in columns already processed this pass.
        // Alternating sweep directions removes most avoidable crossings.
        for (int pass = 0; pass < 28; pass++)
        {
            bool forward = pass % 2 == 0;
            IEnumerable<int> scan = forward ? keys : keys.Reverse();
            var order = new Dictionary<ulong, float>(_layers.Count);
            foreach (var column in columns)
                for (int i = 0; i < column.Value.Count; i++)
                    order[column.Value[i]] = i - (column.Value.Count - 1) / 2f;

            foreach (int layer in scan)
            {
                List<ulong> list = columns[layer];
                if (list.Count < 2) continue;
                var priorOrder = list.Select((id, i) => (id, i))
                    .ToDictionary(p => p.id, p => p.i);

                float Barycenter(ulong id)
                {
                    double sum = 0, weightSum = 0;
                    foreach (ulong other in neighbors[id])
                    {
                        int otherLayer = _layers[other];
                        if (forward ? otherLayer >= layer : otherLayer <= layer)
                            continue;
                        double weight = 1.0 / Math.Sqrt(Math.Abs(otherLayer - layer));
                        sum += order[other] * weight;
                        weightSum += weight;
                    }
                    // Vertices with no neighbors on the preceding side retain
                    // their prior relative position rather than jumping around.
                    return weightSum > 0 ? (float)(sum / weightSum)
                        : priorOrder[id] - (list.Count - 1) / 2f;
                }

                // Score once per vertex; the sort comparator stays cheap.
                var scores = list.ToDictionary(id => id, Barycenter);
                list.Sort((a, b) =>
                {
                    int compare = scores[a].CompareTo(scores[b]);
                    return compare != 0 ? compare : priorOrder[a].CompareTo(priorOrder[b]);
                });
                for (int i = 0; i < list.Count; i++)
                    order[list[i]] = i - (list.Count - 1) / 2f;
            }
        }

        // Adjacent swaps can improve on barycenters, particularly around
        // cycles and edges that skip over intermediate columns. Only accept
        // a swap when it strictly reduces crossing pairs at that column.
        for (int pass = 0; pass < 8; pass++)
        {
            bool anyChange = false;
            var indices = columns.Values.SelectMany(c => c.Select((id, i) => (id, i)))
                .ToDictionary(p => p.id, p => p.i);
            foreach (int layer in (pass % 2 == 0 ? keys : keys.Reverse()))
            {
                List<ulong> list = columns[layer];
                for (int i = 0; i + 1 < list.Count; i++)
                {
                    ulong a = list[i], b = list[i + 1];
                    int delta = 0;
                    foreach (ulong na in neighbors[a])
                    {
                        int targetLayer = _layers[na];
                        if (targetLayer == layer) continue;
                        foreach (ulong nb in neighbors[b])
                        {
                            if (na == nb || _layers[nb] != targetLayer) continue;
                            // If A is above B, the edges cross when A's
                            // neighbor is below B's neighbor.
                            if (indices[na] > indices[nb]) delta--;
                            else if (indices[na] < indices[nb]) delta++;
                        }
                    }
                    if (delta >= 0) continue;
                    (list[i], list[i + 1]) = (b, a);
                    indices[a] = i + 1;
                    indices[b] = i;
                    anyChange = true;
                }
            }
            if (!anyChange) break;
        }

        // Start with separated, ordered rows. Then relax vertical positions
        // toward neighbors, while keeping each column's order and node gap.
        var preferredY = new Dictionary<ulong, float>();
        foreach (var column in columns)
        {
            List<ulong> ids = column.Value;
            for (int i = 0; i < ids.Count; i++)
            {
                float y = (i - (ids.Count - 1) / 2f) * VerticalSpacing;
                ulong id = ids[i];
                preferredY[id] = y;
                _positions[id] = new PointF(column.Key * HorizontalSpacing, y);
            }
        }

        for (int iteration = 0; iteration < 60; iteration++)
        {
            var desired = new Dictionary<ulong, float>();
            foreach (ulong id in _positions.Keys)
            {
                if (id == _focusId)
                {
                    desired[id] = 0f;
                    continue;
                }
                PointF here = _positions[id];
                double sum = 0, total = 0;
                foreach (ulong other in neighbors[id])
                {
                    int distance = Math.Abs(_layers[id] - _layers[other]);
                    double weight = 1.0 / (1.0 + distance * 0.5);
                    sum += _positions[other].Y * weight;
                    total += weight;
                }
                float target = total > 0 ? (float)(sum / total) : preferredY[id];
                desired[id] = here.Y * 0.55f + target * 0.40f + preferredY[id] * 0.05f;
            }

            foreach (var column in columns)
            {
                List<ulong> ids = column.Value;
                // Isotonic regression: closest vertically ordered placement
                // with at least VerticalSpacing between adjacent nodes.
                var means = new List<double>();
                var counts = new List<int>();
                for (int i = 0; i < ids.Count; i++)
                {
                    means.Add(desired[ids[i]] - i * VerticalSpacing);
                    counts.Add(1);
                    while (means.Count > 1 && means[^2] > means[^1])
                    {
                        int last = means.Count - 1;
                        int count = counts[last - 1] + counts[last];
                        double mean = (means[last - 1] * counts[last - 1] +
                                       means[last] * counts[last]) / count;
                        means[last - 1] = mean;
                        counts[last - 1] = count;
                        means.RemoveAt(last);
                        counts.RemoveAt(last);
                    }
                }

                int index = 0;
                for (int block = 0; block < means.Count; block++)
                    for (int j = 0; j < counts[block]; j++, index++)
                    {
                        ulong id = ids[index];
                        _positions[id] = new PointF(column.Key * HorizontalSpacing,
                            id == _focusId ? 0f : (float)(means[block] + index * VerticalSpacing));
                    }
            }
        }
        Invalidate();
    }

    /// <summary>
    /// Derive an adaptive rest length for each *visible* connection.
    /// A degree-one leaf doesn't add any extra length. At high degrees the
    /// increase becomes logarithmic and is capped, so hubs spread their
    /// neighbors out without forcing the whole graph to explode in size.
    /// Incoming and outgoing references both contribute to a node's degree.
    /// </summary>
    private void UpdateSpringLengthMultipliers()
    {
        _springLengthMultipliers.Clear();
        if (_edges.Count == 0) return;

        var incomingCount = _layers.Keys.ToDictionary(id => id, _ => 0);
        var outgoingCount = _layers.Keys.ToDictionary(id => id, _ => 0);
        foreach (var edge in _edges)
        {
            outgoingCount[edge.From]++;
            incomingCount[edge.To]++;
        }

        var logDegree = _layers.Keys.ToDictionary(
            id => id,
            id => MathF.Log2(Math.Max(1, incomingCount[id] + outgoingCount[id])));

        foreach (var edge in _edges)
        {
            float extra = logDegree[edge.From] + logDegree[edge.To];
            float multiplier = MathF.Min(2.1f, 1f + _connectivitySpacingStrength * extra);
            _springLengthMultipliers.Add(multiplier);
        }
    }

    // Physics uses a damped spring system. It modifies ONLY positions, never
    // reference traversal or edge membership. The focus node stays fixed during
    // simulation, but can still be dragged manually (then becomes fixed there).
    private void StopPhysics()
    {
        _physicsTimer.Stop();
        _physicsIsAwake = false;
        _stableFrames = 0;
        _physicsTicks = 0;
        _velocities.Clear();
    }

    private void WakePhysics(bool clearVelocities = false)
    {
        if (_layoutMode != GraphLayoutMode.ForceDirected) return;
        if (clearVelocities) _velocities.Clear();
        _physicsIsAwake = _positions.Count > 1;
        _stableFrames = 0;
        _physicsTicks = 0;
        UpdatePhysicsTimer();
    }

    private void UpdatePhysicsTimer()
    {
        _physicsTimer.Enabled = !IsDisposed && IsHandleCreated && Visible &&
                                _layoutMode == GraphLayoutMode.ForceDirected && _physicsIsAwake;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdatePhysicsTimer();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdatePhysicsTimer();
    }

    private void OnPhysicsTick(object? sender, EventArgs e)
    {
        if (!_physicsIsAwake || _layoutMode != GraphLayoutMode.ForceDirected)
        {
            UpdatePhysicsTimer();
            return;
        }
        // Two short steps per tick improve collision behavior without adding
        // another UI redraw. Timer is driven by the WinForms message loop.
        float movement = Math.Max(PhysicsStep(), PhysicsStep());
        Invalidate();
        if (!_draggedNode.HasValue)
        {
            _stableFrames = movement < 0.32f ? _stableFrames + 1 : 0;
            if (_stableFrames >= 35 || ++_physicsTicks >= 900)
            {
                // Sleep once visually settled; dragging nodes, changing the
                // length, or switching modes immediately wakes the solver.
                _physicsIsAwake = false;
                UpdatePhysicsTimer();
            }
        }
    }

    private float PhysicsStep()
    {
        ulong[] ids = _positions.Keys.ToArray();
        int count = ids.Length;
        if (count <= 1) return 0f;

        var indices = new Dictionary<ulong, int>(count);
        var position = new Vector2[count];
        var force = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            ulong id = ids[i];
            indices.Add(id, i);
            PointF p = _positions[id];
            position[i] = new Vector2(p.X, p.Y);
        }

        // Repel near-neighbors and explicitly prevent overlapping node boxes.
        // Small graphs use exact pairwise checks; large ones use a spatial grid
        // to avoid O(nodes^2) per animation frame.
        void Repel(int i, int j)
        {
            Vector2 diff = position[j] - position[i];
            float distSq = diff.LengthSquared();
            if (distSq > 780f * 780f) return;
            if (distSq < 0.01f)
            {
                diff = new Vector2((i % 3) - 1.2f, (j % 3) - 1.4f);
                distSq = diff.LengthSquared();
            }
            float length = MathF.Sqrt(distSq);
            Vector2 unit = diff / length;
            float repulsion = _nodeRepulsionStrength * 135000f / (distSq + 6000f);
            Vector2 f = unit * repulsion;
            force[i] -= f;
            force[j] += f;

            float overlapX = NodeWidth + 26f - MathF.Abs(diff.X);
            float overlapY = NodeHeight + 26f - MathF.Abs(diff.Y);
            if (overlapX > 0 && overlapY > 0)
            {
                // Push along the shallowest penetration axis. Unlike
                // circular repulsion, this understands wide rectangular nodes.
                if (overlapX < overlapY)
                {
                    float sign = diff.X < 0 ? -1f : 1f;
                    f = new Vector2(sign * overlapX * 0.062f * _nodeCollisionStrength, 0f);
                }
                else
                {
                    float sign = diff.Y < 0 ? -1f : 1f;
                    f = new Vector2(0f, sign * overlapY * 0.062f * _nodeCollisionStrength);
                }
                force[i] -= f;
                force[j] += f;
            }
        }

        if (count <= 260)
        {
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                    Repel(i, j);
        }
        else
        {
            const float cellSize = 390f;
            var grid = new Dictionary<(int X, int Y), List<int>>();
            for (int i = 0; i < count; i++)
            {
                var key = ((int)MathF.Floor(position[i].X / cellSize),
                           (int)MathF.Floor(position[i].Y / cellSize));
                if (!grid.TryGetValue(key, out var bin))
                    grid[key] = bin = new List<int>();
                bin.Add(i);
            }
            for (int i = 0; i < count; i++)
            {
                int x = (int)MathF.Floor(position[i].X / cellSize);
                int y = (int)MathF.Floor(position[i].Y / cellSize);
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                        if (grid.TryGetValue((x + dx, y + dy), out var bin))
                            foreach (int j in bin)
                                if (j > i) Repel(i, j);
            }
        }

        // Linked nodes attract/repel each other toward per-edge rest lengths.
        // Hubs have longer springs to leave space for their many connections;
        // low-degree nodes remain closer. Spring push and pull are independently
        // adjustable, and only apply along actual (visible) references.
        for (int edgeIndex = 0; edgeIndex < _edges.Count; edgeIndex++)
        {
            var edge = _edges[edgeIndex];
            int i = indices[edge.From], j = indices[edge.To];
            Vector2 diff = position[j] - position[i];
            float dist = diff.Length();
            if (dist < 0.001f) continue;
            float targetLength = _idealLinkLength * _springLengthMultipliers[edgeIndex];
            float extension = dist - targetLength;
            float multiplier = extension >= 0f
                ? _springAttractionStrength : _springCompressionStrength;
            // Preserve the previous force at multiplier 1; scale it up/down.
            float strength = Math.Clamp(extension * 0.015f, -6f, 11f) * multiplier;
            Vector2 f = diff / dist * strength;
            force[i] += f;
            force[j] -= f;

            // Soft direction preference: for A -> B, encourage B to sit to
            // the right of A. This is a pairwise force along X, NOT a pull
            // toward a global column or the viewport center. Once the edge
            // has sufficient rightward separation, the preference vanishes.
            // Exclude cyclic edges because a closed directed loop cannot have
            // all of its arrows point right simultaneously.
            if (_rightwardFlowStrength > 0f && edge.Kind != EdgeKind.SharedOrCyclic)
            {
                float desiredX = MathF.Min(NodeWidth + 40f, targetLength * 0.55f);
                float deficit = desiredX - diff.X;
                if (deficit > 0f)
                {
                    float push = MathF.Min(6f, deficit * 0.012f) * _rightwardFlowStrength;
                    force[i].X -= push;
                    force[j].X += push;
                }
            }
        }

        // No global gravity or layer-based attraction: nodes are attracted
        // ONLY by their directly connected neighbors (springs above).
        // All nodes can still repel each other to avoid crowding. The focus
        // remains anchored as a viewport reference, not as a source of force.
        float maxMovement = 0f;
        for (int i = 0; i < count; i++)
        {
            ulong id = ids[i];
            if (id == _focusId || _draggedNode == id)
            {
                _velocities[id] = Vector2.Zero;
                continue;
            }

            _velocities.TryGetValue(id, out Vector2 velocity);
            velocity = (velocity + force[i]) * 0.81f;
            if (velocity.LengthSquared() > 19f * 19f)
                velocity = Vector2.Normalize(velocity) * 19f;
            position[i] += velocity;
            _velocities[id] = velocity;
            maxMovement = Math.Max(maxMovement, velocity.Length());
            _positions[id] = new PointF(position[i].X, position[i].Y);
        }
        return maxMovement;
    }

    private static Dictionary<ulong, int> Traverse(
        ulong root,
        Dictionary<ulong, HashSet<ulong>> links,
        bool backwards,
        HashSet<(ulong From, ulong To)> edges)
    {
        var distances = new Dictionary<ulong, int> { [root] = 0 };
        var queue = new Queue<ulong>();
        queue.Enqueue(root);

        while (queue.Count != 0)
        {
            ulong current = queue.Dequeue();
            foreach (ulong next in links[current].OrderBy(id => id))
            {
                // Record edges even when the target was already visited;
                // cycles and cross links remain visible, without recursion.
                edges.Add(backwards ? (next, current) : (current, next));
                if (distances.TryAdd(next, distances[current] + 1))
                    queue.Enqueue(next);
            }
        }
        return distances;
    }

    public void ResetView()
    {
        _zoom = 1f;
        PointF focus = _positions.TryGetValue(_focusId, out PointF p)
            ? p : PointF.Empty;
        _pan = new PointF(ClientSize.Width / 2f - focus.X,
                          ClientSize.Height / 2f - focus.Y);
        Invalidate();
    }

    private PointF ToWorld(Point screen) => new(
        (screen.X - _pan.X) / _zoom,
        (screen.Y - _pan.Y) / _zoom);

    private ulong? HitTest(Point screen)
    {
        PointF p = ToWorld(screen);
        for (int i = _drawOrder.Count - 1; i >= 0; i--)
        {
            ulong id = _drawOrder[i];
            if (NodeRect(_positions[id]).Contains(p))
                return id;
        }
        return null;
    }

    private static RectangleF NodeRect(PointF center) =>
        new(center.X - NodeWidth / 2f, center.Y - NodeHeight / 2f, NodeWidth, NodeHeight);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _pan = new PointF(
            _pan.X + (ClientSize.Width - _lastClientSize.Width) / 2f,
            _pan.Y + (ClientSize.Height - _lastClientSize.Height) / 2f);
        _lastClientSize = ClientSize;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Focus();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            if (LayoutToggleHitTest(e.Location)) return;
            ulong? id = HitTest(e.Location);
            if (id.HasValue)
                AssetRightClicked?.Invoke(_assets[id.Value], PointToScreen(e.Location));
            return;
        }

        if (e.Button != MouseButtons.Left) return;
        Focus();
        if (LayoutToggleHitTest(e.Location))
        {
            Rectangle bounds = LayoutToggleBounds;
            LayoutMode = e.X < bounds.Left + bounds.Width / 2
                ? GraphLayoutMode.Layered : GraphLayoutMode.ForceDirected;
            return;
        }
        _draggedNode = HitTest(e.Location);
        _panning = !_draggedNode.HasValue;
        _previousMouse = e.Location;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if ((e.Button & MouseButtons.Left) != 0 && (_draggedNode.HasValue || _panning))
        {
            float dx = e.X - _previousMouse.X;
            float dy = e.Y - _previousMouse.Y;
            if (_draggedNode.HasValue)
            {
                ulong id = _draggedNode.Value;
                PointF p = _positions[id];
                _positions[id] = new PointF(p.X + dx / _zoom, p.Y + dy / _zoom);
                WakePhysics(); // Nearby nodes follow the dragged node.
            }
            else
            {
                _pan = new PointF(_pan.X + dx, _pan.Y + dy);
            }
            _previousMouse = e.Location;
            Invalidate();
        }
        else
        {
            bool hoveringToggle = LayoutToggleHitTest(e.Location);
            ulong? hovered = hoveringToggle ? null : HitTest(e.Location);
            Cursor = hoveringToggle || hovered.HasValue
                ? Cursors.Hand : Cursors.SizeAll;
            if (_hoveredNode != hovered)
            {
                _hoveredNode = hovered;
                _nodeToolTip.SetToolTip(this, hovered.HasValue
                    ? $"{_assets[hovered.Value].Name}\n{_assets[hovered.Value].Type?.ToString() ?? "Unknown type"}\n0x{hovered.Value:X16}"
                    : string.Empty);
            }
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoveredNode = null;
        _nodeToolTip.SetToolTip(this, string.Empty);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            _draggedNode = null;
            _panning = false;
            Capture = false;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        PointF anchor = ToWorld(e.Location);
        _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.15f : 1f / 1.15f), 0.15f, 4f);
        _pan = new PointF(e.X - anchor.X * _zoom, e.Y - anchor.Y * _zoom);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Home)
        {
            ResetView();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.L)
        {
            AutoArrange();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F)
        {
            LayoutMode = LayoutMode == GraphLayoutMode.Layered
                ? GraphLayoutMode.ForceDirected : GraphLayoutMode.Layered;
            e.Handled = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        GraphicsState saved = g.Save();
        g.TranslateTransform(_pan.X, _pan.Y);
        g.ScaleTransform(_zoom, _zoom);

        using (var awayPen = MakeArrowPen(AwayColor))
        using (var towardPen = MakeArrowPen(TowardColor))
        using (var sharedPen = MakeArrowPen(SharedColor, true))
        using (var awayBrush = new SolidBrush(AwayColor))
        using (var towardBrush = new SolidBrush(TowardColor))
        using (var sharedBrush = new SolidBrush(SharedColor))
        {
            foreach (var edge in _edges)
            {
                Pen pen;
                Brush arrowBrush;
                switch (edge.Kind)
                {
                    case EdgeKind.AwayFromFocus:
                        pen = awayPen;
                        arrowBrush = awayBrush;
                        break;
                    case EdgeKind.TowardFocus:
                        pen = towardPen;
                        arrowBrush = towardBrush;
                        break;
                    default:
                        pen = sharedPen;
                        arrowBrush = sharedBrush;
                        break;
                }

                // Straight segment between the points where the center-to-center
                // ray meets each rounded node border; arrowhead at its midpoint.
                DrawEdge(g, pen, arrowBrush, _positions[edge.From], _positions[edge.To],
                    _zoom, _arrowheadSizePixels,
                    _reciprocalEdges.Contains((edge.From, edge.To)));
            }
        }

        using var nameFont = new Font("Segoe UI", 9.25f, FontStyle.Bold);
        using var typeFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var badgeFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var idFont = new Font("Consolas", 8.5f);
        using var nameBrush = new SolidBrush(Color.FromArgb(28, 42, 54));
        using var idBrush = new SolidBrush(Color.FromArgb(90, 102, 115));
        using var whiteBrush = new SolidBrush(Color.White);
        using var typeFormat = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        using var nameFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.LineLimit
        };
        using var idFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };

        foreach (ulong id in _drawOrder)
        {
            AssetInfo asset = _assets[id];
            RectangleF rect = NodeRect(_positions[id]);
            Color accent = _typeColorSelector?.Invoke(asset.Type) ?? DefaultTypeColor(asset.Type);
            Color fill = Mix(Color.White, accent, 0.13f);
            Color border = id == _focusId ? FocusOutline
                : _ancestorsOnly.Contains(id) ? AncestorOutline : DescendantOutline;

            using var path = RoundedRect(rect, 10f);
            using var fillBrush = new SolidBrush(fill);
            using var accentBrush = new SolidBrush(accent);
            using var borderPen = new Pen(border, id == _focusId ? 3f : 1.6f);
            g.FillPath(fillBrush, path);

            // Clip the colored type strip to the rounded corners at the top.
            GraphicsState stripState = g.Save();
            g.SetClip(path);
            g.FillRectangle(accentBrush, rect.Left, rect.Top, rect.Width, TypeHeaderHeight);
            g.Restore(stripState);
            g.DrawPath(borderPen, path);

            string typeLabel = asset.Type?.ToString() ?? "Unknown type";
            float typeLabelWidth = rect.Width - (id == _focusId ? 83f : 24f);
            g.DrawString(typeLabel, typeFont, whiteBrush,
                new RectangleF(rect.X + 12f, rect.Y + 2f, typeLabelWidth, TypeHeaderHeight - 4f),
                typeFormat);

            if (id == _focusId)
            {
                using var badgePen = new Pen(Color.FromArgb(210, 230, 237, 244), 0.8f);
                RectangleF badgeRect = new(rect.Right - 65f, rect.Y + 5f, 55f, 17f);
                g.DrawRectangle(badgePen, badgeRect.X, badgeRect.Y, badgeRect.Width, badgeRect.Height);
                using var focusFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString("FOCUS", badgeFont, whiteBrush, badgeRect, focusFormat);
            }

            // Wrapping is enabled. The name has enough space for two lines;
            // overly long names are clipped with an ellipsis. Tooltip is full.
            g.DrawString(asset.Name, nameFont, nameBrush,
                new RectangleF(rect.X + 12f, rect.Y + 33f, rect.Width - 24f, 52f), nameFormat);
            g.DrawString($"0x{id:X16}", idFont, idBrush,
                new RectangleF(rect.X + 8f, rect.Y + 89f, rect.Width - 16f, 18f), idFormat);
        }

        g.Restore(saved);
        DrawLegend(g);
        DrawLayoutToggle(g);
    }

    private Rectangle LayoutToggleBounds =>
        new(Math.Max(12, ClientSize.Width - 212), 12, 200, 34);

    private bool LayoutToggleHitTest(Point p) =>
        _showLayoutToggle && ClientSize.Width >= 440 && LayoutToggleBounds.Contains(p);

    private void DrawLayoutToggle(Graphics g)
    {
        if (!_showLayoutToggle || ClientSize.Width < 440) return;
        Rectangle r = LayoutToggleBounds;
        using var background = new SolidBrush(Color.FromArgb(250, 253, 255));
        using var active = new SolidBrush(Color.FromArgb(47, 91, 150));
        using var border = new Pen(Color.FromArgb(210, 220, 231));
        using var activeText = new SolidBrush(Color.White);
        using var inactiveText = new SolidBrush(Color.FromArgb(75, 88, 103));
        using var font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var fmt = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        g.FillRectangle(background, r);
        g.DrawRectangle(border, r);
        var left = new Rectangle(r.X + 3, r.Y + 3, 96, r.Height - 6);
        var right = new Rectangle(r.X + 101, r.Y + 3, 96, r.Height - 6);
        g.FillRectangle(active, _layoutMode == GraphLayoutMode.Layered ? left : right);
        g.DrawString("Layered", font,
            _layoutMode == GraphLayoutMode.Layered ? activeText : inactiveText, left, fmt);
        g.DrawString("Physics", font,
            _layoutMode == GraphLayoutMode.ForceDirected ? activeText : inactiveText, right, fmt);
    }

    private static Pen MakeArrowPen(Color color, bool dashed = false)
    {
        var pen = new Pen(color, 2.25f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        if (dashed)
            pen.DashPattern = new[] { 4f, 2.7f };
        return pen;
    }

    private static void DrawLegend(Graphics g)
    {
        using var bg = new SolidBrush(Color.FromArgb(240, 255, 255, 255));
        using var frame = new Pen(Color.FromArgb(215, 221, 228), 1f);
        using var legendFont = new Font("Segoe UI", 8.5f);
        using var helpFont = new Font("Segoe UI", 8f);
        using var ink = new SolidBrush(Color.FromArgb(66, 77, 91));

        g.FillRectangle(bg, 12, 12, 202, 87);
        g.DrawRectangle(frame, 12, 12, 202, 87);
        DrawLegendRow(g, AwayColor, "Away from focus", 28f, legendFont, ink);
        DrawLegendRow(g, TowardColor, "Toward focus", 51f, legendFont, ink);
        DrawLegendRow(g, SharedColor, "Directed cycle", 74f, legendFont, ink, true);

        string help = "Drag node: move   ·   Drag background: pan   ·   Wheel: zoom   ·   F: switch layout   ·   L: rearrange   ·   Home: recenter";
        float y = g.VisibleClipBounds.Bottom - 26f;
        if (y > 106)
            g.DrawString(help, helpFont, ink, new PointF(12, y));
    }

    private static void DrawLegendRow(Graphics g, Color color, string text, float centerY,
        Font font, Brush textBrush, bool dashed = false)
    {
        using var pen = MakeArrowPen(color, dashed);
        using var arrowBrush = new SolidBrush(color);
        DrawMidpointArrow(g, pen, arrowBrush,
            new PointF(23f, centerY), new PointF(55f, centerY), 1f, 14f);
        g.DrawString(text, font, textBrush, new PointF(66, centerY - 9f));
    }

    /// <summary>Stable per-type color without needing a fixed list of enum members.</summary>
    private static Color DefaultTypeColor(Enum? type)
    {
        if (type is null)
            return Color.FromArgb(95, 109, 123);

        // FNV-1a; unlike string.GetHashCode(), this does not change between runs.
        uint hash = 2166136261;
        string key = $"{type.GetType().FullName}:{type}";
        unchecked
        {
            foreach (char character in key)
            {
                hash ^= character;
                hash *= 16777619;
            }
        }

        float hue = hash % 36000u / 100f;
        return HslColor(hue, 0.60f, 0.38f);
    }

    private static Color HslColor(float hue, float saturation, float lightness)
    {
        float chroma = (1f - Math.Abs(2f * lightness - 1f)) * saturation;
        float h = hue / 60f;
        float x = chroma * (1f - Math.Abs(h % 2f - 1f));
        float r = 0f, g = 0f, b = 0f;
        if (h < 1f) { r = chroma; g = x; }
        else if (h < 2f) { r = x; g = chroma; }
        else if (h < 3f) { g = chroma; b = x; }
        else if (h < 4f) { g = x; b = chroma; }
        else if (h < 5f) { r = x; b = chroma; }
        else { r = chroma; b = x; }
        float m = lightness - chroma / 2f;
        return Color.FromArgb(
            (int)Math.Clamp((r + m) * 255f, 0f, 255f),
            (int)Math.Clamp((g + m) * 255f, 0f, 255f),
            (int)Math.Clamp((b + m) * 255f, 0f, 255f));
    }

    private static Color Mix(Color a, Color b, float amount) => Color.FromArgb(
        (int)(a.R * (1 - amount) + b.R * amount),
        (int)(a.G * (1 - amount) + b.G * amount),
        (int)(a.B * (1 - amount) + b.B * amount));

    // Find the boundary of a rounded rectangle along a straight line.
    // An optional lateral offset separates opposite-direction arrows in a
    // two-node cycle without snapping their endpoints to fixed side ports.
    private static PointF NodeBorderToward(PointF center, PointF other, float lateralOffset = 0f)
    {
        float dx = other.X - center.X;
        float dy = other.Y - center.Y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance < 0.001f) return center;
        dx /= distance;
        dy /= distance;

        // The perpendicular is measured in world units. It is deliberately
        // capped well within the smaller half-size of the node rectangle.
        float localX = -dy * lateralOffset;
        float localY = dx * lateralOffset;
        float halfWidth = NodeWidth / 2f;
        float halfHeight = NodeHeight / 2f;
        float horizontalExit = dx > 0f ? (halfWidth - localX) / dx
            : dx < 0f ? (-halfWidth - localX) / dx : float.PositiveInfinity;
        float verticalExit = dy > 0f ? (halfHeight - localY) / dy
            : dy < 0f ? (-halfHeight - localY) / dy : float.PositiveInfinity;
        float t = MathF.Min(horizontalExit, verticalExit);

        // Refine a corner intersection against the rounded corner arc.
        const float radius = 10f; // Must match RoundedRect(rect, 10f).
        float borderX = localX + dx * t;
        float borderY = localY + dy * t;
        if (MathF.Abs(borderX) > halfWidth - radius &&
            MathF.Abs(borderY) > halfHeight - radius)
        {
            float cornerX = (borderX >= 0f ? halfWidth - radius : radius - halfWidth);
            float cornerY = (borderY >= 0f ? halfHeight - radius : radius - halfHeight);
            float ox = localX - cornerX;
            float oy = localY - cornerY;
            float projection = ox * dx + oy * dy;
            float discriminant = projection * projection -
                (ox * ox + oy * oy - radius * radius);
            if (discriminant >= 0f)
                t = -projection + MathF.Sqrt(discriminant);
        }
        return new PointF(center.X + localX + dx * t,
                          center.Y + localY + dy * t);
    }

    private static void DrawEdge(Graphics g, Pen pen, Brush arrowBrush,
        PointF fromCenter, PointF toCenter, float zoom, float arrowheadSizePixels,
        bool reciprocal)
    {
        float centerDx = toCenter.X - fromCenter.X;
        float centerDy = toCenter.Y - fromCenter.Y;
        if (centerDx * centerDx + centerDy * centerDy < 0.0001f)
            return;

        // Each direction uses its own track: reversing the line also flips
        // its perpendicular, so opposite arrows land on opposite sides.
        float lateralOffset = reciprocal
            ? MathF.Min(36f, 10f / MathF.Max(0.15f, zoom)) : 0f;
        PointF from = NodeBorderToward(fromCenter, toCenter, lateralOffset);
        PointF to = NodeBorderToward(toCenter, fromCenter, -lateralOffset);

        // Avoid drawing reversed lines when node rectangles overlap.
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        if (dx * centerDx + dy * centerDy <= 1f)
            return;

        DrawMidpointArrow(g, pen, arrowBrush, from, to, zoom, arrowheadSizePixels);
    }

    private static void DrawMidpointArrow(Graphics g, Pen pen, Brush arrowBrush,
        PointF from, PointF to, float zoom, float arrowheadSizePixels)
    {
        float dx = to.X - from.X;
        float dy = to.Y - from.Y;
        float length = MathF.Sqrt(dx * dx + dy * dy);
        if (length < 1f)
            return;

        g.DrawLine(pen, from, to);

        // The graphics transform scales world-space geometry, so a fixed world-
        // space triangle would become unreadably small when zooming out. Instead,
        // size it in screen pixels, then convert back into world-space units.
        float visibleLength = length * zoom;
        if (visibleLength < 4f)
            return;

        // Give the arrow a little additional emphasis as the user zooms out,
        // while capping growth so arrows do not overwhelm distant nodes.
        float zoomOut = MathF.Max(0f, MathF.Log2(1f / MathF.Max(zoom, 0.001f)));
        float emphasis = MathF.Min(1.35f, 1f + 0.12f * zoomOut);
        float desiredLength = arrowheadSizePixels * emphasis / zoom;

        // Avoid extending a large arrowhead into neighboring node rectangles
        // when two nodes appear very close together on screen.
        float headLength = MathF.Min(desiredLength, length * 0.85f);
        float halfLength = headLength * 0.5f;
        float halfWidth = headLength * 0.34f;

        float ux = dx / length;
        float uy = dy / length;
        float midX = (from.X + to.X) / 2f;
        float midY = (from.Y + to.Y) / 2f;
        PointF tip = new(midX + ux * halfLength, midY + uy * halfLength);
        PointF back = new(midX - ux * halfLength, midY - uy * halfLength);
        g.FillPolygon(arrowBrush, new[]
        {
            tip,
            new PointF(back.X - uy * halfWidth, back.Y + ux * halfWidth),
            new PointF(back.X + uy * halfWidth, back.Y - ux * halfWidth)
        });
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;
        path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopPhysics();
            _physicsTimer.Dispose();
            _nodeToolTip.Dispose();
        }
        base.Dispose(disposing);
    }
}

// Optional convenience form. You can ignore/delete this if embedding the control.
public sealed class AssetReferenceGraphForm : Form
{
    public AssetReferenceGraph Graph { get; }

    public AssetReferenceGraphForm(IEnumerable<AssetInfo> assets, ulong focusId)
    {
        Text = "Asset Reference Graph";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1200, 800);
        Graph = new AssetReferenceGraph { Dock = DockStyle.Fill };
        Controls.Add(Graph);
        Graph.SetAssets(assets, focusId);
    }
}
