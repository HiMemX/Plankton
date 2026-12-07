using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenTK.Mathematics;
using Plankton.Rendering.SB09Wii;

namespace Plankton.Rendering.Base
{
    public abstract class RenderPassBase
    {
        public abstract TextureSet textureSet { get; set; } // Only references to the actual textures

        public abstract void SetShaderConstants(Plankton.Rendering.Shader shader);
        public abstract void ApplyRenderStates();
        public abstract void Render();
        public abstract void RenderInstance(int instanceindex);

        public abstract GeometryBase geometry { get; set; }

        //public abstract bool CanRender { get; set; } // General control flag, if something failed just set this to false
        public abstract bool sort { get; set; }
        public abstract bool CanRender { get; set; } // General control flag, if something failed just set this to false


        //public abstract int elementCount { get; set; }

        //public abstract GenericBuffer VertexBuffer { get; set; }
        //public abstract GenericBuffer ElementBuffer { get; set; }
        //public abstract GenericBuffer VertexArray { get; set; }

        //public SB09Wii.RenderMode? materialRenderMode;
        //public SB09Wii.RenderMode? effectRenderMode;


        //public int ShaderHandle; // Global Shader is used

        //public List<List<float>> vertexdata;
        //public List<int> indexdata;
    }
}
