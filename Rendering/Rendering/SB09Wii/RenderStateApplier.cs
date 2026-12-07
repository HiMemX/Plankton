// OpenTK 4 / OpenGL 4.x. Uses enRenderStateID.cs from this directory.
using System;
using OpenTK.Graphics.OpenGL4;
using HoArchive;
using SB09WiiAsset;
using System.Windows.Forms;

namespace Plankton.Rendering.SB09Wii;

// Replace this with your own parsed type if its property names differ.


// Call on the thread with the current OpenGL context.
// The caller handles RenderMode priority, scope/restoration, and draw ordering.
public static class RenderStateApplier
{
    public static void ApplyAlphaTest(
            Plankton.Rendering.Shader shader,
            uint enabled, uint comparison, uint reference)
    {
        shader.SetInt("alphaTestEnabled", enabled != 0 ? 1 : 0);
        shader.SetInt("alphaCompare", (int)comparison);
        shader.SetFloat("alphaReference", (reference & 0xFF) / 255f);
    }

    public static void Apply(RenderState state, Rendering.Shader shader)
    {
        uint value = state.rawValue;
        switch (state.id)
        {
            case enRenderStateID.GX_DEPTH_WRITE_ENABLE:
                GL.DepthMask((value & 0xFF) != 0);
                return;
            case enRenderStateID.GX_DEPTH_TEST_ENABLE:
                SetEnabled(EnableCap.DepthTest, (value & 0xFF) != 0);
                return;
            case enRenderStateID.GX_DEPTH_COMPARE_FUNCTION:
                GL.DepthFunc(Compare(value));
                return;
            case enRenderStateID.GX_BLEND_MODE:
                switch (value)
                {
                    case 0: GL.Disable(EnableCap.Blend); return;
                    case 1:
                        GL.Enable(EnableCap.Blend);
                        GL.BlendEquation(BlendEquationMode.FuncAdd);
                        return;
                    default:
                        throw new NotSupportedException($"GX blend mode {value} is not mapped.");
                }
            case enRenderStateID.GX_BLEND_SOURCE_FACTOR_INDEX:
                GL.GetInteger(GetPName.BlendDstRgb, out int currentDst);
                GL.BlendFunc(SourceFactor(value), (BlendingFactor)currentDst);
                return;
            case enRenderStateID.GX_BLEND_DESTINATION_FACTOR_INDEX:
                GL.GetInteger(GetPName.BlendSrcRgb, out int currentSrc);
                GL.BlendFunc((BlendingFactor)currentSrc, DestinationFactor(value));
                return;
            case enRenderStateID.GX_CULL_MODE:
                switch (value)
                {
                    case 0: GL.Disable(EnableCap.CullFace); return;
                    case 1:
                        GL.Enable(EnableCap.CullFace);
                        GL.CullFace(CullFaceMode.Front);
                        return;
                    case 2:
                        GL.Enable(EnableCap.CullFace);
                        GL.CullFace(CullFaceMode.Back);
                        return;
                    default:
                        throw new NotSupportedException($"GX cull mode {value} is not mapped.");
                }
            case enRenderStateID.GX_COLOR_WRITE_MASK:
                // Basic approximation. GX destination-alpha states 19/38/39 are skipped below.
                bool rgb = (value & 1) != 0;
                bool alpha = (value & 8) != 0;
                GL.ColorMask(rgb, rgb, rgb, alpha);
                return;
            case enRenderStateID.GX_DITHER_ENABLE:
                SetEnabled(EnableCap.Dither, value != 0);
                return;

            case enRenderStateID.GX_ALPHA_TEST_ENABLE:
                shader.SetInt("alphaTestEnabled", value != 0 ? 1 : 0);
                MessageBox.Show("test");
                return;
            case enRenderStateID.GX_ALPHA_COMPARE_FUNCTION:
                shader.SetInt("alphaCompare", (int)value);
                return;
            case enRenderStateID.GX_ALPHA_REFERENCE:
                shader.SetFloat("alphaReference", NormalizeAlphaReference(value));
                return;

            // GX destination-alpha override has no direct OpenGL state equivalent.
            case enRenderStateID.GX_DST_ALPHA_PATH_ENABLE:
            case enRenderStateID.GX_DST_ALPHA_PATH_BYPASS:
            case enRenderStateID.GX_ALPHA_UPDATE_SUPPRESS_IF_ONE:
                return;

            // These serialized IDs are disabled in this Wii RenderMode dispatcher.
            case enRenderStateID.WII_INACTIVE_STATE_10:
            case enRenderStateID.WII_INACTIVE_STATE_25:
            case enRenderStateID.WII_INACTIVE_STATE_27:
            case enRenderStateID.WII_INACTIVE_STATE_28:
            case enRenderStateID.WII_INACTIVE_STATE_29:
            case enRenderStateID.WII_INACTIVE_STATE_30:
            case enRenderStateID.WII_INACTIVE_STATE_40:
            case enRenderStateID.WII_INACTIVE_STATE_41:
            case enRenderStateID.WII_INACTIVE_STATE_42:
            case enRenderStateID.WII_INACTIVE_STATE_43:
            case enRenderStateID.WII_INACTIVE_STATE_45:
                return;
            default:
                throw new NotSupportedException($"No verified mapping for RenderState ID {(ushort)state.id}.");
        }
    }

    private static float NormalizeAlphaReference(uint reference)
    {
        return (reference & 0xFF) / 255f;
    }

    private static BlendingFactor SourceFactor(uint index)
    {
        switch (index)
        {
            case 0: return BlendingFactor.Zero;
            case 1: return BlendingFactor.One;
            case 4: return BlendingFactor.SrcAlpha;
            case 5: return BlendingFactor.OneMinusSrcAlpha;
            default: throw new NotSupportedException($"GX source blend-factor index {index} is not mapped.");
        }
    }

    private static BlendingFactor DestinationFactor(uint index)
    {
        switch (index)
        {
            case 0: return BlendingFactor.Zero;
            case 1: return BlendingFactor.One;
            case 4: return BlendingFactor.SrcAlpha;
            case 5: return BlendingFactor.OneMinusSrcAlpha;
            default: throw new NotSupportedException($"GX destination blend-factor index {index} is not mapped.");
        }
    }

    private static DepthFunction Compare(uint gx)
    {
        switch (gx) // GXCompare order.
        {
            case 0: return DepthFunction.Never;
            case 1: return DepthFunction.Less;
            case 2: return DepthFunction.Equal;
            case 3: return DepthFunction.Lequal;
            case 4: return DepthFunction.Greater;
            case 5: return DepthFunction.Notequal;
            case 6: return DepthFunction.Gequal;
            case 7: return DepthFunction.Always;
            default: throw new NotSupportedException($"GX compare function {gx} is not mapped.");
        }
    }

    private static void SetEnabled(EnableCap cap, bool enabled)
    {
        if (enabled) GL.Enable(cap); else GL.Disable(cap);
    }
}
