using CSharpGL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MiniCraft.Core.Game
{
    public sealed class TorchBlock : CrossPlant
    {
        public TorchBlock() { ModelSize = new vec3(0.3f, 0.8f, 0.3f); }

        protected override MRenderUnit InitRenderUnit()
        {
            var unit = base.InitRenderUnit();
            var vertices = unit.Mesh.Vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new vec3(vertices[i].x * 0.42f, vertices[i].y * 0.85f - 0.12f, vertices[i].z * 0.42f);
            return unit;
        }
    }

    public class CrossPlant : VoxelBase
    {
        public CrossPlant()
        {
            TransparentMode = TransparentMode.SemiTransparent;
            Physics.State = PhysicsStates.Fragile;
        }

        protected override void DoInitRenderParams()
        {
            base.DoInitRenderParams();
            EnableRendering = RenderingFlags.Self;
        }

        protected override MRenderUnit InitRenderUnit()
        {
            var unit = base.InitRenderUnit();
            unit.Mesh = new CrossBoardMesh();
            return unit;
        }

        //protected override void InitEventHandlers()
        //{
        //    base.InitEventHandlers();
        //    OnMouseClickedEvent += (args) =>
        //    {
        //        Chunk[GlobalPosition] = VoxelBase.None;
        //        var newpos = GlobalPosition + new vec3(0, 17, 0);
        //        var chunk = GameState.currWorld[newpos];
        //        chunk.Visible = true;
        //        chunk[newpos] = this;
        //    };
        //}

        public override void RenderBefore(MRenderEventArgs arg)
        {
            throw new NotImplementedException();
        }

        public override void RenderAfter(MRenderEventArgs arg)
        {
            throw new NotImplementedException();
        }
    }
}
