using System;
using System.Collections.Generic;
using CSharpGL;
using static MiniCraft.Core.Constant;

namespace MiniCraft.Core.Game
{
    internal sealed class VoxelLighting
    {
        internal const int Torch = 88, Lantern = 89;
        private const int Side = CHUNK_X_LEN + 2;
        private const int MaxLevel = 15;
        private static readonly ivec3[] Directions =
        {
            new ivec3(1,0,0), new ivec3(-1,0,0), new ivec3(0,1,0),
            new ivec3(0,-1,0), new ivec3(0,0,1), new ivec3(0,0,-1)
        };

        private readonly WorldNode world;
        private readonly Dictionary<ivec3, byte> emitted = new Dictionary<ivec3, byte>();
        private readonly Dictionary<ivec2, int[]> ceilings = new Dictionary<ivec2, int[]>();
        private bool pending;
        private int emitterCount;

        internal VoxelLighting(WorldNode world) { this.world = world; }

        internal static int Emission(int id) => id == Lantern ? 15 : id == Torch ? 14 : 0;

        internal static bool BlocksLight(VoxelBase block) =>
            block != VoxelBase.None && block.TransparentMode == TransparentMode.Opaque;

        internal void ChunkChanged(Chunk chunk, int emitterChange)
        {
            emitterCount += emitterChange;
            pending |= emitterCount > 0 || emitted.Count > 0;
            ceilings.Remove(new ivec2(chunk.Index.x, chunk.Index.z));
            foreach (var loaded in world.ChunkCache)
                if (Math.Abs(loaded.Index.x - chunk.Index.x) <= 1 &&
                    Math.Abs(loaded.Index.z - chunk.Index.z) <= 1)
                    loaded.LightTextureDirty = true;
        }

        internal static ivec3 Origin(Chunk chunk) => new ivec3(
            (int)chunk.WorldPosition.x - CHUNK_X_HALF_LEN,
            (int)chunk.WorldPosition.y - CHUNK_Y_HALF_LEN,
            (int)chunk.WorldPosition.z - CHUNK_Z_HALF_LEN);

        internal void Refresh()
        {
            if (!pending) return;
            pending = false;
            var affected = new HashSet<ivec3>();
            foreach (var cell in emitted.Keys)
                affected.Add(ChunkIndex(cell));
            emitted.Clear();
            var queue = new Queue<ivec3>();
            foreach (var chunk in world.ChunkCache)
            foreach (var index in chunk.LightSources)
            {
                var cell = Origin(chunk) + index + new ivec3(CHUNK_X_HALF_LEN, CHUNK_Y_HALF_LEN, CHUNK_Z_HALF_LEN);
                emitted[cell] = (byte)Emission(chunk[index].TypeId);
                queue.Enqueue(cell);
            }

            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                int next = emitted[cell] - 1;
                if (next == 0) continue;
                foreach (var offset in Directions)
                {
                    var neighbour = cell + offset;
                    if (GetBlockLevel(neighbour) >= next) continue;
                    var pos = new vec3(neighbour.x + 0.5f, neighbour.y + 0.5f, neighbour.z + 0.5f);
                    var chunk = world[pos];
                    if (chunk.Temporary || BlocksLight(chunk[pos])) continue;
                    emitted[neighbour] = (byte)next;
                    queue.Enqueue(neighbour);
                }
            }
            foreach (var cell in emitted.Keys)
                affected.Add(ChunkIndex(cell));
            foreach (var chunk in world.ChunkCache)
                foreach (var index in affected)
                    if (Math.Abs(chunk.Index.x - index.x) <= 1 && Math.Abs(chunk.Index.y - index.y) <= 1 &&
                        Math.Abs(chunk.Index.z - index.z) <= 1)
                    {
                        chunk.LightTextureDirty = true;
                        break;
                    }
        }

        private static ivec3 ChunkIndex(ivec3 cell) =>
            Utility.PosToChunkIndex(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);

        internal int GetBlockLevel(ivec3 cell) => emitted.TryGetValue(cell, out var level) ? level : 0;

        private int[] Ceiling(ivec2 column)
        {
            if (ceilings.TryGetValue(column, out var result)) return result;
            result = new int[CHUNK_X_LEN * CHUNK_Z_LEN];
            int startX = column.x * CHUNK_X_LEN - CHUNK_X_HALF_LEN;
            int startZ = column.y * CHUNK_Z_LEN - CHUNK_Z_HALF_LEN;
            for (int z = 0; z < CHUNK_Z_LEN; z++)
            for (int x = 0; x < CHUNK_X_LEN; x++)
            {
                int approximate = -64 + (int)(90 + NBTChunkManager.GenBiome(new vec3(startX + x + 0.5f, 0, startZ + z + 0.5f)) * 30);
                result[z * CHUNK_X_LEN + x] = world.ChunkCache.ContainsKey(
                    Utility.PosToChunkIndex(startX + x, approximate, startZ + z)) ? int.MinValue : approximate;
            }

            foreach (var chunk in world.ChunkCache)
                if (chunk.Index.x == column.x && chunk.Index.z == column.y)
                    chunk.AccumulateCeiling(result);
            ceilings[column] = result;
            return result;
        }

        private int CeilingAt(ivec3 cell)
        {
            var index = ChunkIndex(cell);
            var columns = Ceiling(new ivec2(index.x, index.z));
            int lx = cell.x - index.x * CHUNK_X_LEN + CHUNK_X_HALF_LEN;
            int lz = cell.z - index.z * CHUNK_Z_LEN + CHUNK_Z_HALF_LEN;
            return columns[lz * CHUNK_X_LEN + lx];
        }

        internal int GetSkyLevel(ivec3 cell) => SkyLevel(cell.y, CeilingAt(cell));

        private static int SkyLevel(int y, int top) =>
            y > top ? MaxLevel : (int)Math.Max(0, 11L - 2L * ((long)top - y));

        // One texel per cell, plus a one-cell border for faces along chunk seams.
        internal unsafe void Upload(Chunk chunk)
        {
            var bytes = new byte[Side * Side * Side * 2];
            var start = Origin(chunk) - new ivec3(1);
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                var column = start + new ivec3(x, 0, z);
                int top = CeilingAt(column);
                for (int y = 0; y < Side; y++)
                {
                    var cell = column + new ivec3(0, y, 0);
                    int offset = 2 * (y * Side * Side + z * Side + x);
                    if (emitted.Count != 0) bytes[offset] = (byte)(GetBlockLevel(cell) * 17);
                    bytes[offset + 1] = (byte)(SkyLevel(cell.y, top) * 17);
                }
            }
            var gl = GL.Instance;
            if (chunk.LightTexture == 0)
            {
                var texture = new uint[1];
                gl.GenTextures(1, texture);
                chunk.LightTexture = texture[0];
            }
            gl.BindTexture(GL.GL_TEXTURE_2D, chunk.LightTexture);
            const uint rg8 = 0x822B, rg = 0x8227;
            fixed (byte* pixels = bytes)
                gl.TexImage2D(GL.GL_TEXTURE_2D, 0, rg8, Side * Side, Side, 0, rg, GL.GL_UNSIGNED_BYTE, (IntPtr)pixels);
            gl.TexParameteri(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_MIN_FILTER, (int)GL.GL_NEAREST);
            gl.TexParameteri(GL.GL_TEXTURE_2D, GL.GL_TEXTURE_MAG_FILTER, (int)GL.GL_NEAREST);
            chunk.LightTextureDirty = false;
        }

        private static GLDelegates.void_uint activeTexture;
        private static void ActivateLightUnit()
        {
            if (activeTexture == null)
                activeTexture = (GLDelegates.void_uint)GL.Instance.GetDelegateFor("glActiveTexture", typeof(GLDelegates.void_uint));
            activeTexture(0x84C1); // GL_TEXTURE1
        }

        internal static void UploadForDrawing(Chunk chunk)
        {
            ActivateLightUnit();
            chunk.World.Lighting.Upload(chunk);
            activeTexture(0x84C0); // GL_TEXTURE0
        }

        internal static void SetUniforms(ShaderProgram program, Chunk chunk, int typeId)
        {
            program.SetUniform("hasVoxelLight", chunk != null);
            program.SetUniform("emission", (float)Emission(typeId) / MaxLevel);
            if (chunk == null) return;
            var origin = Origin(chunk);
            program.SetUniform("lightOrigin", new vec3(origin.x - 1, origin.y - 1, origin.z - 1));
            program.SetUniform("voxelLight", 1);
        }
        internal static void Bind(Chunk chunk)
        {
            ActivateLightUnit();
            GL.Instance.BindTexture(GL.GL_TEXTURE_2D, chunk.LightTexture);
            activeTexture(0x84C0); // GL_TEXTURE0
        }
    }
}
