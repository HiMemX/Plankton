using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using Plankton.Rendering;
using Plankton.Rendering.SB09Wii;
using SB09WiiAsset;

namespace Plankton.Rendering.Base
{
    public abstract class GeometryBase : BaseClass // Copy pasted from deprecated CSHO internal shenanigans
    {
        public GeometryBase(TOCEntry asset, ResourcePool resourcePool) : base(asset, resourcePool) { }
        
        public abstract List<ulong> GetBufferIDs();
        public abstract ulong GetIndexBufferID();
        public abstract List<ulong> GetRendTextureIDs();

        public abstract ulong GetMaterialID();
        public abstract System.Numerics.Vector3 GetBoundSphereCenter();
        public abstract float GetBoundSphereRadius();
        public abstract System.Numerics.Vector3 GetAABBCenter();



        public virtual void RenderInstance(int instanceindex)
        {
            /*
            ApplyShaderConstants(shader);
            foreach (RenderPassBase pass in passes)
            {
                if (!pass.CanRender) { continue; }
                pass.SetShaderConstants(shader);
                pass.ApplyRenderStates();

                GL.BindVertexArray(VertexArray.handle);
                GL.DrawElementsInstancedBaseInstance(
                    OpenTK.Graphics.OpenGL4.PrimitiveType.Triangles,
                    elementCount,
                    DrawElementsType.UnsignedInt,
                    IntPtr.Zero,
                    1,
                    instanceindex);

                GL.BindVertexArray(0);

            }*/
            GL.BindVertexArray(VertexArray.handle);
            GL.DrawElementsInstancedBaseInstance(
                OpenTK.Graphics.OpenGL4.PrimitiveType.Triangles,
                elementCount,
                DrawElementsType.UnsignedInt,
                IntPtr.Zero,
                1,
                instanceindex);

            GL.BindVertexArray(0);


        }

        public virtual void Render()
        {
            GL.BindVertexArray(VertexArray.handle);
            GL.DrawElementsInstanced(OpenTK.Graphics.OpenGL4.PrimitiveType.Triangles, elementCount, DrawElementsType.UnsignedInt, (IntPtr)0, CulledInstanceInfos.Count);

            GL.BindVertexArray(0);
            /*
            ApplyShaderConstants(shader);
            foreach (RenderPassBase pass in passes)
            {
                if (!pass.CanRender) { continue; }
                pass.SetShaderConstants(shader);
                pass.ApplyRenderStates();

                GL.BindVertexArray(VertexArray.handle);
                GL.DrawElementsInstanced(OpenTK.Graphics.OpenGL4.PrimitiveType.Triangles, elementCount, DrawElementsType.UnsignedInt, (IntPtr)0, CulledInstanceInfos.Count);

                GL.BindVertexArray(0);
            }*/
        }

        public abstract void ApplyShaderConstants(Shader shader);
        

        // Stuff the renderer needs to handle

        public GenericBuffer InstanceBuffer = new();
        public List<InstanceInfo> CulledInstanceInfos = new();// Temporary storage space for culled instance infos
        public List<InstanceInfo> InstanceInfos = new(); // Contains instancing data
        public List<RenderPassBase> passes = new();

        public bool CanRender => passes.Any(k => k.CanRender);
        
        internal List<List<float>> vertexdata = new List<List<float>>();
        internal List<int> indexdata = new List<int>();
        internal int elementCount = 0;
        internal GenericBuffer VertexBuffer = new();
        internal GenericBuffer ElementBuffer = new();
        internal GenericBuffer VertexArray = new();

        internal int Flags = 0;

        //public int maximumInstanceCount = 65536 * 256;
    }
}
