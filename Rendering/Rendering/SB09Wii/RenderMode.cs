using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using HoArchive;
using SB09WiiAsset;
using Plankton.Rendering.Base;
using OpenTK.Graphics.OpenGL4;

namespace Plankton.Rendering.SB09Wii
{
    public class RenderMode : RenderModeBase
    {
        private SB09WiiAsset.RenderMode rendermode;

        public override sbyte Layer => rendermode.spaceLayer;

        public RenderMode(TOCEntry asset, ResourcePool resourcePool) : base(asset, resourcePool)
        {
            rendermode = asset.entity as SB09WiiAsset.RenderMode;
        }

        public override void Init()
        {
            
        }

        public override void ApplyRenderStates(Rendering.Shader shader)
        {
            foreach(RenderState state in rendermode.states) RenderStateApplier.Apply(state, shader);
        }


        public override void UpdateAssociates()
        {
            resourcePool.DoActionOnPool(resourcePool.aMaterialPool, (entry) => {
                if (asset.uidSelf == ((MaterialBase)entry).GetRenderModeID()) { entry.Init(); } // If geometry asset has this material, init it again
            });
            resourcePool.DoActionOnPool(resourcePool.aEffectPool, (entry) => {
                if (((Effect)entry).GetRenderModeIDs().Contains(asset.uidSelf)) { entry.Init(); } // If geometry asset has this material, init it again
            });
        }
    }
}
