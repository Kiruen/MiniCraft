using System;
using System.Collections.Generic;
using CSharpGL;

namespace MiniCraft.Core.Game
{
    // The U and V axes match BlockMesh's texture winding on all six faces.
    internal sealed class TerrainSurface : IDisposable
    {
        private static readonly ivec3[] U = { new ivec3(1,0,0), new ivec3(0,0,-1), new ivec3(1,0,0), new ivec3(-1,0,0), new ivec3(0,0,1), new ivec3(-1,0,0) };
        private static readonly ivec3[] V = { new ivec3(0,1,0), new ivec3(0,1,0), new ivec3(0,0,-1), new ivec3(0,1,0), new ivec3(0,1,0), new ivec3(0,0,-1) };
        private static readonly ivec3[] N = { new ivec3(0,0,1), new ivec3(1,0,0), new ivec3(0,1,0), new ivec3(0,0,-1), new ivec3(-1,0,0), new ivec3(0,-1,0) };
        private const int Size = Constant.CHUNK_X_LEN;
        private static ShaderProgram program;
        private VertexArrayObject vao;
        private VertexBuffer positions, texCoords;
        private IndexBuffer elements;
        internal int Quads { get; private set; }
        internal int SourceFaces { get; private set; }
        internal int Blocks { get; private set; }

        private static int Dot(ivec3 a, ivec3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
        private static vec3 Vector(ivec3 a) => new vec3(a.x,a.y,a.z);
        private static int AxisIndex(ivec3 p, ivec3 axis) =>
            Dot(p,axis) + Size/2 - (axis.x + axis.y + axis.z < 0 ? 1 : 0);

        internal TerrainSurface(Chunk chunk, LinkedList<GameObject> objects)
        {
            var vertices = new List<vec3>();
            var uv = new List<vec2>();
            var indices = new List<uint>();
            var mask = new bool[Size*Size*Size];
            foreach (VoxelBase voxel in objects)
                if (voxel.Visible) Blocks++;
            for (int face = 0; face < 6; face++)
            {
                var u = U[face];
                var v = V[face];
                var n = N[face];
                foreach (VoxelBase voxel in objects)
                {
                    if (!voxel.Visible || !voxel.FaceState[face]) continue;
                    var p = voxel.Index;
                    var neighbour = chunk[p+n];
                    if (neighbour != VoxelBase.None && neighbour.TransparentMode == TransparentMode.Opaque && neighbour is Block)
                        continue;
                    mask[(AxisIndex(p,n)*Size + AxisIndex(p,v))*Size + AxisIndex(p,u)] = true;
                    SourceFaces++;
                }
                for (int layer = 0; layer < Size; layer++)
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int start = (layer*Size+y)*Size+x;
                    if (!mask[start]) continue;
                    int w = 1, h = 1;
                    while (x+w < Size && mask[start+w]) w++;
                    while (y+h < Size)
                    {
                        int run = 0;
                        while (run < w && mask[start+h*Size+run]) run++;
                        if (run != w) break;
                        h++;
                    }
                    for (int row = 0; row < h; row++)
                        Array.Clear(mask, start+row*Size, w);

                    vec3 corner = chunk.WorldPosition + Vector(n)*(layer-Size/2+1) +
                        Vector(u)*(x-Size/2) + Vector(v)*(y-Size/2);
                    var right = Vector(u)*w;
                    var up = Vector(v)*h;
                    uint first = (uint)vertices.Count;
                    vertices.Add(corner);
                    vertices.Add(corner+right);
                    vertices.Add(corner+right+up);
                    vertices.Add(corner+up);
                    uv.Add(new vec2(0,0));
                    uv.Add(new vec2(w,0));
                    uv.Add(new vec2(w,h));
                    uv.Add(new vec2(0,h));
                    indices.Add(first); indices.Add(first+1); indices.Add(first+2);
                    indices.Add(first); indices.Add(first+2); indices.Add(first+3);
                }
            }
            Quads = indices.Count/6;
            if (Quads == 0) return;
            if (program == null)
            {
                program = new ShaderProgram();
                program.Initialize(new VertexShader(GameObject.SurfaceVertex), new FragmentShader(GameObject.SurfaceFragment));
            }
            positions = vertices.ToArray().GenVertexBuffer(VBOConfig.Vec3, BufferUsage.StaticDraw);
            texCoords = uv.ToArray().GenVertexBuffer(VBOConfig.Vec2, BufferUsage.StaticDraw);
            elements = indices.ToArray().GenIndexBuffer(BufferUsage.StaticDraw);
            vao = new VertexArrayObject(new DrawElementsCmd(elements, DrawMode.Triangles), program,
                new VertexShaderAttribute(positions, "inPosition"), new VertexShaderAttribute(texCoords, "inTexCoord"));
        }

        internal void Draw(MRenderEventArgs arg, int typeId)
        {
            GameState.visibleVoxelAcc += Blocks;
            if (vao == null) return;
            program.SetUniform("vp", arg.Camera.GetProjectionMatrix()*arg.Camera.GetViewMatrix());
            program.SetUniform("surfaceTexture", AssetManager.GetTexture(AssetManager.GetObjName(typeId)));
            program.Bind();
            program.PushUniforms();
            vao.Bind();
            vao.Draw(vao.DrawCommand);
            vao.Unbind();
            program.Unbind();
            MRenderAction.Draws++;
            MRenderAction.SurfaceQuads += Quads;
            MRenderAction.SurfaceFaces += SourceFaces;
        }

        public void Dispose()
        {
            vao?.Dispose();
            positions?.Dispose();
            texCoords?.Dispose();
            elements?.Dispose();
        }
    }
}
