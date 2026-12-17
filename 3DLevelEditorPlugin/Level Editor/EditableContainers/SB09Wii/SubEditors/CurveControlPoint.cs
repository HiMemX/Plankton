using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Plankton.Rendering;

namespace _3DLevelEditorPlugin.Level_Editor.EditableContainers.SB09Wii.SubEditors
{
    internal class CurveControlPoint : SelectableRenderable
    {
        public SelectableRenderable parent;
        public Action<SelectableRenderable> editedCallback;
        public Vector3 position;

        public CurveControlPoint(SelectableRenderable parent, Action<SelectableRenderable> editedCallback, Vector3 position)
        {
            renderType = SelectableRenderableRenderType.NONE;
            this.parent = parent;

            this.editedCallback = editedCallback;
            this.position = position;
        }
        public override Vector3 GetPosition() // Used for focusing on object
        {
            return position;
        }
        public override void SetPosition(Vector3 pos)
        {
            position = pos;
            editedCallback?.Invoke(this);
        }

        public override Matrix4x4 GetInstanceMatrix()
        {
            return Matrix4x4.CreateTranslation(GetPosition());
        }

        public override void AddRenderInstances(PrimitiveInstance baseinstance, RenderHelper helper)
        {
            baseinstance.data.matrix = GetInstanceMatrix();
            helper.AddEmpty(baseinstance);
        }
    }
}
