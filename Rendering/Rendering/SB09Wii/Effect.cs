using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using Plankton.Rendering.Base;
using SB09WiiAsset;

namespace Plankton.Rendering.SB09Wii
{
    public class Effect : Rendering.Base.EffectBase
    {
        public SB09WiiAsset.Effect entity;

        public Effect(TOCEntry asset, ResourcePool resourcePool) : base(asset, resourcePool)
        {
            entity = (SB09WiiAsset.Effect)asset.entity;
        }

        public override IEnumerable<ulong> GetRenderModeIDs()
        {
            byte lodIndex = entity.techniques[0].stages.element3.lodIndex;
            ushort featureIndex = entity.lods[lodIndex].featureIndex;
            ushort passIndex = entity.features[featureIndex].passIndex;
            ushort passCount = entity.features[featureIndex].passCount;

            List<ulong> renderModeIDs = new List<ulong>();
            for (int i = 0; i < passCount; i++)
            {
                ushort shaderIndex = entity.passes[passIndex + i].shaderIndex;
                renderModeIDs.Add(entity.shaders[shaderIndex].renderModeID);
            }

            return renderModeIDs;
        }

        public override ulong GetFirstShaderID()
        {
            return entity.shaders[0].shaderID;
        }

        public override IEnumerable<ulong> GetShaderIDs()
        {

            byte lodIndex = entity.techniques[0].stages.element3.lodIndex;
            ushort featureIndex = entity.lods[lodIndex].featureIndex;
            ushort passIndex = entity.features[featureIndex].passIndex;
            ushort passCount = entity.features[featureIndex].passCount;

            List<ulong> shaderIDs = new List<ulong>();
            for (int i = 0; i < passCount; i++)
            {
                ushort shaderIndex = entity.passes[passIndex + i].shaderIndex;
                shaderIDs.Add(entity.shaders[shaderIndex].shaderID);
            }

            return shaderIDs;
        }

        public override void Init()
        {
            
        }

        public override void UpdateAssociates()
        {
            resourcePool.DoActionOnPool(resourcePool.aMaterialPool, (entry) => {
                if (((MaterialBase)entry).GetEffectID() == asset.uidSelf) { entry.UpdateAssociates(); }
            });
        }
    }
}
