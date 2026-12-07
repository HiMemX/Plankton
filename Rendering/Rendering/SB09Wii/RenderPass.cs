using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using HoArchive;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Plankton.Rendering.Base;
using RenderingInternal;
using SB09WiiAsset;
using static Assimp.Metadata;

namespace Plankton.Rendering.SB09Wii
{
    public class RenderPass : RenderPassBase
    {
        public override GeometryBase geometry { get; set; }
        private SB09WiiAsset.GeometryAsset entity => (geometry as Geometry).entity;

        private uint ShaderOpsFlags = 0;
        private uint MaterialOpsFlags = 0;

        private Color4 ambientScale = new Color4(1.0f, 1.0f, 1.0f, 1.0f);
        private float environmentScale = 1.0f;

        
        private RenderMode? materialRenderMode;
        private RenderMode? effectRenderMode;


        public override TextureSet textureSet { get; set; } = new TextureSet();
        public override bool sort { get; set; } = false;
        public override bool CanRender { get; set; } = false;

        public override void Render()
        {
            
        }

        public override void RenderInstance(int instanceindex)
        {
            
        }


        public override void SetShaderConstants(Plankton.Rendering.Shader shader)
        {
            shader.SetInt("ShaderOpsFlags", (int)ShaderOpsFlags);
            shader.SetInt("MaterialOpsFlags", (int)MaterialOpsFlags);
            shader.SetColor4("ambientScale", ambientScale);
            shader.SetFloat("environmentScale", environmentScale);
        }

        public RenderPass(ResourcePool resourcePool, ShaderBase shader, RenderModeBase? effectRenderMode, RenderModeBase? materialRenderMode, Geometry geometry)
        {
            this.geometry = geometry;
            this.effectRenderMode = effectRenderMode as RenderMode;
            this.materialRenderMode = materialRenderMode as RenderMode;

            CanRender = false;

            //BaseClass shader = resourcePool.GetAssetFromPool(resourcePool.aShaderPool, ((EffectBase)effect).GetShaderID());
            //if (shader == null) { return; }





            BaseClass material = resourcePool.GetAssetFromPool(resourcePool.aMaterialPool, geometry.GetMaterialID());
            if (material == null) { return; }

            BaseClass effect = resourcePool.GetAssetFromPool(resourcePool.aEffectPool, ((MaterialBase)material).GetEffectID());
            if (effect == null) { return; }



            ShaderInfo info = ((ShaderBase)shader).GetShaderInfo();
            ShaderOpsFlags = ((GenericShader)((Shader)shader).entity)._shaderOps.flags;
            MaterialOpsFlags = ((GenericShader)((Shader)shader).entity)._materialOps.flags;
            //Debug.debugWindow.AddEntry("Geometry", ShaderOpsFlags.ToString("X4"));

            
            // Copy texturebuffers
            List<TextureBase> textures = GetTextures(resourcePool, (MaterialBase)material);
            List<TextureBase> rendTextures = GetRendTextures(resourcePool);

            if (info.materialSettings.ambientScaleIndex != 255)
            {
                int idx = info.materialSettings.ambientScaleIndex;
                Pointer32_f ptr = (Pointer32_f)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                ambientScale = new OpenTK.Mathematics.Color4(ptr.f[0], ptr.f[1], ptr.f[2], 1);
            }
            if (info.materialSettings.environmentMapIndex != 255)
            {
                int idx = info.materialSettings.environmentMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                textureSet.environmentMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.environmentMap = t.buffer;
            }

            if (info.materialSettings.diffuseMapIndex != 255)
            {
                int idx = info.materialSettings.diffuseMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                textureSet.diffuseMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.diffuseMap = t.buffer;
            }
            if (info.rendParamSettings.diffuseMapIndex != 255)
            {
                int idx = info.rendParamSettings.diffuseMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.GeometryAsset)entity)._rendParams[idx].__anon;
                textureSet.diffuseMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.diffuseMap = t.buffer;
            }

            if (info.materialSettings.lightMapIndex != 255)
            {
                int idx = info.materialSettings.lightMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                textureSet.lightMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.lightMap = t.buffer;
            }
            if (info.rendParamSettings.lightMapIndex != 255)
            {
                int idx = info.rendParamSettings.lightMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.GeometryAsset)entity)._rendParams[idx].__anon;
                textureSet.lightMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.lightMap = t.buffer;
            }

            if (info.materialSettings.diffuseMap1Index != 255)
            {
                int idx = info.materialSettings.diffuseMap1Index;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                textureSet.diffuseMap1ID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.diffuseMap1 = t.buffer;
            }
            if (info.rendParamSettings.diffuseMap1Index != 255)
            {
                int idx = info.rendParamSettings.diffuseMap1Index;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.GeometryAsset)entity)._rendParams[idx].__anon;
                textureSet.diffuseMap1ID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.diffuseMap1 = t.buffer;
            }

            if (info.materialSettings.blendMapIndex != 255)
            {
                int idx = info.materialSettings.blendMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                textureSet.blendMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.blendMap = t.buffer;
            }
            if (info.rendParamSettings.blendMapIndex != 255)
            {
                int idx = info.rendParamSettings.blendMapIndex;
                Pointer32_SamplerParamData ptr = (Pointer32_SamplerParamData)((SB09WiiAsset.GeometryAsset)entity)._rendParams[idx].__anon;
                textureSet.blendMapID = ptr.samp[0].textureID;
                TextureBase t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, ptr.samp[0].textureID);
                textureSet.blendMap = t.buffer;
            }

            if (info.materialSettings.environmentScaleIndex != 255)
            {
                int idx = info.materialSettings.environmentScaleIndex;
                Pointer32_f ptr = (Pointer32_f)((SB09WiiAsset.Material)material.asset.entity).materialParams[idx].__anon;
                environmentScale = ptr.f[0];
            }

            List<MaterialSettings> settings = new List<MaterialSettings>() { info.materialSettings, info.rendParamSettings };
            List<List<TextureBase>> textureSets = new List<List<TextureBase>>() { textures, rendTextures }; // Not Rendering.TextureSet


            int bit = 0;
            TextureBase texture;



            // TEMPORARY UNTIL WE FIND OUT HOW RENDERMODES WORK // This ends RIGHT THE FUCK now
            //isTransparent = (((MaterialBase)material).GetRenderModeID() != 0 || ((EffectBase)effect).GetRenderModeID() != 0);
            
            sort = false;
            if (effectRenderMode != null && effectRenderMode.Layer != -1) sort = effectRenderMode.Layer > 3;
            if (materialRenderMode != null && materialRenderMode.Layer != -1) sort = materialRenderMode.Layer > 3;
            
            // Init instance buffer
            //GenerateHandle(geometry.InstanceBuffer);
            // TRY TO DEBUG THE OTHER STUFF FIRST // Alright, all debugged!



            //
            //if(geometry.asset.uidSelf == 0xFF372B0195367BE0) { MessageBox.Show(effectRenderMode == null ? "null" : effectRenderMode.Layer.ToString()); }
            //if (geometry.asset.uidSelf == 0xFF372B0195367BE0) { MessageBox.Show(materialRenderMode == null ? "null" : materialRenderMode.Layer.ToString()); }
            //if (geometry.asset.uidSelf == 0xFF372B0195367BE0) { MessageBox.Show(sort.ToString()); }

            CanRender = true;
        }

        

        public override void ApplyRenderStates()
        {
            if (effectRenderMode != null) effectRenderMode.ApplyRenderStates();
            if (materialRenderMode != null) materialRenderMode.ApplyRenderStates();
        }



        public List<TextureBase> GetTextures(ResourcePool resourcePool, MaterialBase material)
        {
            List<TextureBase> textures = new();
            TextureBase t;

            foreach (ulong id in material.GetTextureIDs())
            {
                t = (TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, id);
                textures.Add(t);
            }

            return textures;
        }

        public List<TextureBase> GetRendTextures(ResourcePool resourcePool)
        {
            List<TextureBase> textures = new();
            TextureBase t;

            foreach (ulong id in geometry.GetRendTextureIDs())
            {
                textures.Add((TextureBase)resourcePool.GetAssetFromPool(resourcePool.aTexturePool, id));
            }

            return textures;
        }

        



        
    }
}
