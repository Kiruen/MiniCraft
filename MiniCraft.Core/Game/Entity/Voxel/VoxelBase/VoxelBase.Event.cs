using CSharpGL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace MiniCraft.Core.Game
{
    public abstract partial class VoxelBase : GameObject
    {
        public event MVoxelEventHandler OnSettledEvent;
        /// <summary>
        /// 当体素被放置到实体上时将被调用
        /// </summary>
        /// <param name="args"></param>
        public virtual void OnSettled(GameObject sender, MVoxelEventArgs args)
        {
            OnSettledEvent?.Invoke(sender, args);
        }

        public event MVoxelEventHandler OnStepInEvent;
        /// <summary>
        /// 当某个对象接触到体素时
        /// </summary>
        /// <param name="args"></param>
        public virtual void OnStepIn(GameObject sender, MVoxelEventArgs args)
        {
            OnStepInEvent?.Invoke(sender, args);
        }


        public event MVoxelEventHandler OnStepOutEvent;
        /// <summary>
        /// 当某个对象从该体素离开时
        /// </summary>
        /// <param name="args"></param>
        public virtual void OnStepOut(GameObject sender, MVoxelEventArgs args)
        {
            OnStepOutEvent?.Invoke(sender, args);
        }

        protected override void InitEventHandlers()
        {
            OnSettledEvent += VoxelBase_OnSettledEvent;
            OnMouseClickedEvent += VoxelBase_OnMouseClickedEvent;
            OnDestroyEvent += VoxelBase_OnDestroyEvent;
        }


        private bool IsPlaced => this != None && Chunk != null && !Chunk.Temporary && Chunk[Index] == this;

        private bool CanPlaceAt(vec3 center, Player player)
        {
            var target = World[center];
            if (target.Temporary || target[center] != None)
                return false;

            var offset = player.GlobalPosition - center;
            var limit = (player.ModelSize + new vec3(1)) * 0.5f;
            return Math.Abs(offset.x) >= limit.x ||
                   Math.Abs(offset.y) >= limit.y ||
                   Math.Abs(offset.z) >= limit.z;
        }

        internal bool TryPlaceFromBag(Player player, Direction3D face)
        {
            var item = player.Bag.SelectedItem;
            int direction = (int)face - 1;
            if (item.Count <= 0 || direction < 0 || direction >= faceCheckSeq.Length ||
                !IsPlaced || this is Water)
                return false;

            var center = Utility.ToGlobalPos(Chunk, Index.x, Index.y, Index.z) + faceCheckSeq[direction];
            if (!CanPlaceAt(center, player) ||
                (item.BindingObjId == 6 && !CanPlaceAt(center + new vec3(0, 1, 0), player)))
                return false;

            var block = item.Spawn();
            World[center][center] = block;
            block.OnSettled(this, new MVoxelEventArgs { Face = face, Voxel = block });
            item.Count--;
            return true;
        }

        internal bool TryMineToBag(Player player)
        {
            if (!IsPlaced || this is Water)
                return false;

            var chunk = Chunk;
            var cell = Index;
            OnDestroy(player, new MVoxelEventArgs());
            if (chunk[cell] == this)
                return false;
            player.Bag.Collect(TypeId);
            return true;
        }

        private void VoxelBase_OnMouseClickedEvent(MMouseEventArgs args)
        {
            if (args.Button == GLMouseButtons.Right)
                TryPlaceFromBag(GameState.player, args.Face);
            else if (args.Button == GLMouseButtons.Left)
                TryMineToBag(GameState.player);
        }

        protected static vec3[] faceCheckSeq = new[]
        {
            new vec3(0, 0, 1), new vec3(1, 0, 0), new vec3(0, 1, 0),
            new vec3(0, 0, -1), new vec3(-1, 0, 0), new vec3(0, -1, 0),
        };
        protected static int[] opposites = new[]
        {
            3, 4, 5, 0, 1, 2
        };
        private void VoxelBase_OnSettledEvent(GameObject sender, MVoxelEventArgs args)
        {
            var origpos = GlobalPosition;
            for (int i = 0; i < 6; i++)
            {
                var gpos = origpos + faceCheckSeq[i];
                //如果参数没有指定发生事件的区块，则从全局访问
                var chunk = args.Chunk ?? World[gpos];
                //若访问到的方块所在的区块未加载，则忽略此方块
                if (chunk.Temporary == true) continue;
                var voxel = chunk[gpos]; /*World[gpos]?[gpos] ?? None;*/
                if (voxel != None)
                {
                    if(voxel.TransparentMode == TransparentMode.Opaque)
                    {
                        this.FaceState[i] = false;
                        if (this.FaceState.StateValue == 0)
                            this.Visible = false;
                    }
                    if(this.TransparentMode == TransparentMode.Opaque)
                    {
                        voxel.FaceState[opposites[i]] = false;
                        chunk.InvalidateRenderBatch(voxel.TypeId);
                        chunk.Modified = true;
                        if (voxel.FaceState.StateValue == 0)
                            voxel.Visible = false;
                    }
                }
            }
        }

        private void VoxelBase_OnDestroyEvent(GameObject sender, MEventArgs args)
        {
            var origpos = GlobalPosition;
            for (int i = 0; i < 6; i++)
            {
                var gpos = origpos + faceCheckSeq[i];
                //如果参数没有指定发生事件的区块，则从全局访问
                var chunk = args.Chunk ?? World[gpos];
                //若访问到的方块所在的区块未加载，则忽略此方块
                if (chunk.Temporary == true) continue;
                var voxel = chunk[gpos]; //World[gpos]?[gpos] ?? None;
                if (voxel != None)
                {
                    voxel.FaceState[opposites[i]] = true;
                    chunk.InvalidateRenderBatch(voxel.TypeId);
                    voxel.Visible = true;
                    chunk.Modified = true;
                }
            }
            //注意回收非托管资源。终接器会自动调用
            //this.Dispose();
            //通知区块自己被销毁了
            Chunk.OnObjDestroy(this, args);
        }
    }
}
