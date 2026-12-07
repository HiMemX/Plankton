using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;
using Plankton.Rendering;
using Plankton.Rendering.Base;

namespace Plankton.Rendering.Base
{
    public abstract class RenderModeBase : BaseClass
    {
        public RenderModeBase(TOCEntry asset, ResourcePool resourcePool) : base(asset, resourcePool) { }

        public abstract sbyte Layer { get; }

        public abstract void ApplyRenderStates(Rendering.Shader shader);

    }
}
