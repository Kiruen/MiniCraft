using CSharpGL;
using MiniCraft.Core.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections;
using static MiniCraft.Core.Constant;
using System.Threading;

namespace MiniCraft.Core
{
    /// <summary>
    /// 区块缓存区，以二级缓冲的方式动态装卸区块。
    /// </summary>
    public class ChunkCache : IEnumerable<Chunk>
    {
        private WorldNode bindingWorld;
        private Dictionary<ivec3, Chunk> cached = new Dictionary<ivec3, Chunk>(512);
        private int loading;
        public bool IsLoading => Volatile.Read(ref loading) != 0;

        public ChunkCache(WorldNode bindingWorld)
        {
            this.bindingWorld = bindingWorld;
        }

        public void Add(ivec3 index, Chunk value)
        {
            //if (!cached.ContainsKey(index))
                cached.Add(index, value);
            //else
                //cached[index] = value;
        }

        public bool TryGetValue(ivec3 index, out Chunk chunk)
        {
            return cached.TryGetValue(index, out chunk);
        }

        public async Task<int> Update(ivec3 centerIndex)
        {
            if (Interlocked.CompareExchange(ref loading, 1, 0) != 0)
                return 0;

            try
            {
                var known = new HashSet<ivec3>(cached.Keys);
                var delta = pos - lastPos;
                var frustum = GameState.MainCamera.ExtractFrustum();
                var batch = new List<Chunk>();
                await Task.Run(() =>
                {
                    for (int i = 1; i <= RENDER_CHUNK_X_RADIUS * 2 + 1; i++)
                    {
                        for (int j = 1; j <= RENDER_CHUNK_Y_RADIUS * 2 + 1; j++)
                        {
                            for (int k = 1; k <= RENDER_CHUNK_Z_RADIUS * 2 + 1; k++)
                            {
                                ivec3 chunkIndex;
                                chunkIndex.x = centerIndex.x + (delta.x != 0 ? delta.x.ExtractSign() : (i % 2 == 0 ? -1 : 1)) * (i / 2);
                                chunkIndex.y = centerIndex.y + (delta.y != 0 ? delta.y.ExtractSign() : (j % 2 == 0 ? -1 : 1)) * (j / 2);
                                chunkIndex.z = centerIndex.z + (delta.z != 0 ? delta.z.ExtractSign() : (k % 2 == 0 ? -1 : 1)) * (k / 2);
                                //var chunkIndex = new ivec3(x, y, z);
                                //如果缓存中不存在该位置对应的区块，且这个位置处于玩家视野之内
                                if (known.Add(chunkIndex) &&
                                    //bindingWorld[x, y, z].Temporary == true &&
                                    frustum.IsCubeInFrustum
                                        (Utility.ChunkIndexToPos(chunkIndex).ToVec4(), new vec3(CHUNK_X_HALF_LEN)))
                                {
                                    batch.Add(ChunkLoader.Load(bindingWorld, chunkIndex));
                                }
                            }
                        }
                    }
                });

                foreach (var chunk in batch)
                    if (!cached.ContainsKey(chunk.Index))
                        Add(chunk.Index, chunk);
                return batch.Count;
            }
            finally
            {
                Volatile.Write(ref loading, 0);
            }
        }

        public bool ContainsKey(ivec3 key)
        {
            return cached.ContainsKey(key);
        }


        public int Clean(Func<Chunk, bool> selector)
        {
            int count = 0;
            var values = cached.ToArray();
            foreach (var pair in values)
            {
                var chunk = pair.Value;
                if (selector(chunk))
                {
                    AssetManager.ChunkFileManager.Update(chunk);
                    cached.Remove(pair.Key);
                    chunk.ReleaseSurfaces();
                    count++;

                }
                //cached[index] = null;
            }
            return count;
        }

        public IEnumerator<Chunk> GetEnumerator()
        {
            return cached.Values.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            throw new NotImplementedException();
        }

        static vec3 pos, lastPos;
        //static int seq = 0;
        public static void SamplePosition()
        {
            lastPos = pos;
            pos = GameState.player.WorldPosition;
            //else if (seq == 1)
            //    pos = GameState.player.WorldPosition;
            //seq = (seq + 1) % 2;
        }

        public static bool IsUpdateRequested
        {
            get
            {
                var chunk = GameState.currChunk;
                //如果向远离chunk体心的方向移动了，并且接近chunk的边界，则说明需要更新区块
                return Utility.IsNearChunkBound(pos, chunk)
                      && (pos - lastPos).length() > 0;
                     //&& (pos - chunk.WorldPosition).length() > (lastPos - chunk.WorldPosition).length();
            }
        }
        //(index - GameState.CurrChunkIndex).length() > RENDER_CHUNK_X_RADIUS
    }
}
