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

namespace Plankton.Special_Editors.Level_Editor.EditableContainers.SB09Wii
{
    public class WallNetContainer : EditableContainer
    {
        public WallNet asset => (WallNet)entry.entity;

        public WallNetContainer(TOCEntry entry)
        {
            this.entry = entry;
            renderType = SelectableRenderableRenderType.NONE;

        }
        

        public override void AddRenderInstances(PrimitiveInstance baseinstance, RenderHelper helper) // Optimize this lol
        {
            baseinstance.data.matrix = GetInstanceMatrix();
            baseinstance.data.color = GlobalRenderSettings.curveColor;

            Vector3 prev = asset.Vertices[0].GetVector3();
            for (int i = 1; i < asset.Vertices.Count; i += 1)
            {
                Vector3 next = asset.Vertices[i].GetVector3();

                helper.AddLine(baseinstance.Clone(
                    helper.GetLineMatrix(prev, next)
                    ));

                prev = next;

            }
        }


    }
}
