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
            baseinstance.data.color = GlobalRenderSettings.wallNetColor;

            foreach(WallNet.Edge edge in asset.Edges)
            {
                Vector3 src = asset.Vertices[edge.srcVertex].GetVector3();
                Vector3 dst = asset.Vertices[edge.dstVertex].GetVector3();

                PrimitiveInstance prim = baseinstance.Clone(
                    helper.GetLineMatrix(src, dst)
                    );

                prim.data.color = GlobalRenderSettings.wallNetColor;

                helper.AddLine(prim);


            }
        }


    }
}
