using CSharpGL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MiniCraft.Core.Game
{
    public class Item
    {
        public int BindingObjId { get; internal set; }
        public int Count { get; internal set; }

        internal VoxelBase Spawn() => AssetManager.GenVoxel(BindingObjId);
    }
}
