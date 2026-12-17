using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using OpenTK.Graphics;
using Plankton.Rendering;
using SB09WiiAsset;
using _3DLevelEditorPlugin.Level_Editor.EditableContainers.SB09Wii.SubEditors;

namespace Plankton.Special_Editors.Level_Editor.EditableContainers.SB09Wii
{
    public class CurveContainer : EditableContainer
    {
        public Curve asset => (Curve)entry.entity;

        private List<SelectableRenderable> controlPoints = new List<SelectableRenderable>();

        public CurveContainer(TOCEntry entry)
        {
            this.entry = entry;
            renderType = SelectableRenderableRenderType.NONE;

        }

        public override List<SelectableRenderable> GetEditors()
        {
            controlPoints.Clear();

            for(int i=0; i<asset._Coefficients.Count; i+=4)
            {
                Vector3 d = asset._Coefficients[i].GetVector3();
                Vector3 c = asset._Coefficients[i + 1].GetVector3();
                Vector3 b = asset._Coefficients[i + 2].GetVector3();
                Vector3 a = asset._Coefficients[i + 3].GetVector3();

                if(i == 0) controlPoints.Add(new CurveControlPoint(this, CurveControlPointEdited, GetControlPointPosition(d,c,b,a,0) / 2.0f));
                controlPoints.Add(new CurveControlPoint(this, CurveControlPointEdited, GetControlPointPosition(d,c,b,a,1) / 2.0f));
                controlPoints.Add(new CurveControlPoint(this, CurveControlPointEdited, GetControlPointPosition(d,c,b,a,2) / 2.0f));
                controlPoints.Add(new CurveControlPoint(this, CurveControlPointEdited, GetControlPointPosition(d,c,b,a,3) / 2.0f));
            }
            return controlPoints;
        }

        private Vector3 GetControlPointPosition(Vector3 d, Vector3 c, Vector3 b, Vector3 a, int controlpointnumber)
        {
            switch(controlpointnumber)
            {
                case 0:
                    return d;
                case 1:
                    return d + c/3;
                case 2:
                    return d + (2*c + b) / 3;
                case 3:
                    return a+b+c+d;
                default:
                    return Vector3.Zero;
            }
        }

        private void RecalculateCoefficients()
        {
            int k = 0;
            for(int i=0; i<asset._Coefficients.Count; i+=4)
            {
                Vector3 d = controlPoints[k].GetPosition();
                Vector3 c = 3 * (controlPoints[k + 1].GetPosition() - d);
                Vector3 b = 3 * (controlPoints[k + 2].GetPosition() - d) - 2*c;
                Vector3 a = controlPoints[k + 3].GetPosition() - d - c - b;
                asset._Coefficients[i] = new float3(2 *d);
                asset._Coefficients[i + 1] = new float3(2 * c);
                asset._Coefficients[i + 2] = new float3(2 * b);
                asset._Coefficients[i + 3] = new float3(2 * a);

                k += 3;
            }
        }

        private void CurveControlPointEdited(SelectableRenderable point)
        {
            RecalculateCoefficients();
            asset.Update(this.entry);
        }

        public override void AddRenderInstances(PrimitiveInstance baseinstance, RenderHelper helper) // Optimize this lol
        {
            baseinstance.data.matrix = GetInstanceMatrix();
            baseinstance.data.color = GlobalRenderSettings.curveColor;

            Vector3 prev = asset._Coefficients[0].GetVector3();
            for (int i = 0; i < asset._Coefficients.Count; i += 4)
            {
                for (float t = 0; t <= 1; t += 1.0f / (float)GlobalRenderSettings.curveRenderResolution)
                {
                    Vector3 next = asset._Coefficients[i].GetVector3() + t * asset._Coefficients[i + 1].GetVector3() + t*t * asset._Coefficients[i + 2].GetVector3() + t*t*t * asset._Coefficients[i + 3].GetVector3();

                    helper.AddLine(baseinstance.Clone(
                        helper.GetLineMatrix(prev / 2.0f, next / 2.0f)
                        ));

                    prev = next;
                }

            }
        }


    }
}
