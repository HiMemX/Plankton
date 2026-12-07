using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HoArchive;

namespace Plankton.Rendering.Base
{
    public abstract class EffectBase : BaseClass
    {
        public EffectBase(TOCEntry asset, ResourcePool resourcePool) : base(asset, resourcePool) { }
        public abstract IEnumerable<ulong> GetShaderIDs();
        public abstract IEnumerable<ulong> GetRenderModeIDs();
        public abstract ulong GetFirstShaderID();
    }
}
