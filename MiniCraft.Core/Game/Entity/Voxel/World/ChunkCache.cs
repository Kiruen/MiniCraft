using CSharpGL;
using MiniCraft.Core.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Concurrent;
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
        private readonly ConcurrentDictionary<ivec3, Chunk> cached = new ConcurrentDictionary<ivec3, Chunk>();
        private readonly Queue<Chunk> pendingDisposal = new Queue<Chunk>();
        private int loading;
        public bool IsLoading => Volatile.Read(ref loading) != 0;

        public ChunkCache(WorldNode bindingWorld)
        {
            this.bindingWorld = bindingWorld;
        }

        public void Add(ivec3 index, Chunk value)
        {
            if (!cached.TryAdd(index, value))
                throw new ArgumentException("Chunk already loaded", nameof(index));
            value.LightingAttached = true;
            bindingWorld.Lighting.ChunkChanged(value, value.LightSources.Count);
        }

        public bool TryGetValue(ivec3 index, out Chunk chunk)
        {
            return cached.TryGetValue(index, out chunk);
        }

        internal int LoadedBatches { get; private set; }

        public async Task<int> Update(ivec3 centerIndex, int maxChunks = int.MaxValue)
        {
            if (IsLoading) return 0;
            var frustum = GameState.MainCamera.ExtractFrustum();
            var candidates = new List<ivec3>();
            for (int y = -RENDER_CHUNK_Y_RADIUS; y <= RENDER_CHUNK_Y_RADIUS; y++)
            for (int z = -RENDER_CHUNK_Z_RADIUS; z <= RENDER_CHUNK_Z_RADIUS; z++)
            for (int x = -RENDER_CHUNK_X_RADIUS; x <= RENDER_CHUNK_X_RADIUS; x++)
            {
                var index = centerIndex + new ivec3(x, y, z);
                if (cached.ContainsKey(index)) continue;
                bool nearPlayer = Math.Abs(x) <= 1 && Math.Abs(z) <= 1 && y >= -1 && y <= 0;
                if (nearPlayer || frustum.IsCubeInFrustum(Utility.ChunkIndexToPos(index).ToVec4(), new vec3(CHUNK_X_HALF_LEN)))
                    candidates.Add(index);
            }
            if (candidates.Count == 0) return 0;

            var requested = candidates.OrderBy(index =>
            {
                var offset = index - centerIndex;
                return offset.x * offset.x + offset.y * offset.y + offset.z * offset.z;
            }).Take(maxChunks).ToArray();

            Volatile.Write(ref loading, 1);
            try
            {
                var batch = await Task.Run(() => requested.Select(index => ChunkLoader.Load(bindingWorld, index)).ToArray());
                foreach (var chunk in batch)
                    if (!cached.ContainsKey(chunk.Index))
                        Add(chunk.Index, chunk);
                LoadedBatches++;
                return batch.Length;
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
                    cached.TryRemove(pair.Key, out _);
                    chunk.LightingAttached = false;
                    bindingWorld.Lighting.ChunkChanged(chunk, -chunk.LightSources.Count);
                    pendingDisposal.Enqueue(chunk);
                    count++;

                }
                //cached[index] = null;
            }
            return count;
        }

        public IEnumerator<Chunk> GetEnumerator()
        {
            foreach (var pair in cached)
                yield return pair.Value;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        internal void ReleaseUnloadedGpuResources()
        {
            for (int i = 0; i < 4 && pendingDisposal.Count > 0; i++)
                pendingDisposal.Dequeue().ReleaseSurfaces();
        }
    }
}
