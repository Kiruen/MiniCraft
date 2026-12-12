using CSharpGL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using static MiniCraft.Core.Game.GameObject;
namespace MiniCraft.Core.Game
{
    /// <summary>
    /// 透明渲染批处理结点
    /// </summary>
    public class ChunkBatchNode : BatchNode
    {
        public const int MAX_INSTANCE_COUNT_ONCE = 192;
        public const int GROUPS_ARRAY_LENGTH = 4;
        //Dictionary<int, List<GameObject>> opaqueGroups = new Dictionary<int, List<GameObject>>(16);
        //Dictionary<int, List<GameObject>> transparentGroups = new Dictionary<int, List<GameObject>>(16);
        //Dictionary<int, List<GameObject>> semitransparentGroups = new Dictionary<int, List<GameObject>>(16);

        Dictionary<int, LinkedList<GameObject>>[] groupsArray = new Dictionary<int, LinkedList<GameObject>>[GROUPS_ARRAY_LENGTH];

        //Dictionary<int, List<mat4>> modelMatsGroup = new Dictionary<int, List<mat4>>(16);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="source"></param>
        /// <param name="dest"></param>
        public ChunkBatchNode(Chunk chunk) : base(null)
        {
            owner = chunk;
            for (int i = 0; i < GROUPS_ARRAY_LENGTH; i++)
            {
                groupsArray[i] = new Dictionary<int, LinkedList<GameObject>>(16);
            }
        }

        //TODO:注意，严重依赖于TransparentMode，故TransparentMode不能随便修改！只读吧
        public void Push(GameObject obj)
        {
            Invalidate(obj.TypeId);
            int tmode = (int)obj.TransparentMode;
            //TODO:注意可能会出错
            int objTypeId = obj.TypeId;//AssetManager.GetObjId(obj.GetType());
            var groups = groupsArray[tmode];
            if(!groups.ContainsKey(objTypeId))
            {
                groups.Add(objTypeId, new LinkedList<GameObject>());
                //modelMatsGroup.Add(objTypeId, new List<mat4>(4096));
            }
            groups[objTypeId].AddLast(obj);
            //modelMatsGroup[objTypeId].Add(obj.GetModelMatrixFromParent());
        }

        public void Pop(GameObject obj)
        {
            Invalidate(obj.TypeId);
            int tmode = (int)obj.TransparentMode;
            //TODO:注意可能会出错
            int objTypeId = obj.TypeId; //AssetManager.GetObjId(obj.GetType());
            var groups = groupsArray[tmode];
            if (groups.ContainsKey(objTypeId))
                groups[objTypeId].Remove(obj);
        }

        // Shared by sequential terrain draws on the GL thread. Each uniform upload has its exact length.
        private static readonly mat4[][] batchBuffers = new mat4[MAX_INSTANCE_COUNT_ONCE + 1][];
        private static readonly mat4[] matrices = new mat4[MAX_INSTANCE_COUNT_ONCE];
        private readonly Dictionary<int, List<mat4[]>> staticBatches = new Dictionary<int, List<mat4[]>>();

        private readonly Chunk owner;
        private readonly Dictionary<int, TerrainSurface> surfaces = new Dictionary<int, TerrainSurface>();
        private readonly HashSet<int> dirty = new HashSet<int>();
        private static int remainingSurfaceBuilds;
        private static int remainingLightUploads;
        private static long preparationTicks;
        private static readonly long PreparationBudget = System.Diagnostics.Stopwatch.Frequency * 3 / 1000;

        internal static void BeginFrame()
        {
            remainingSurfaceBuilds = 4;
            remainingLightUploads = 3;
            preparationTicks = 0;
        }
        internal bool HasSurfaces => surfaces.Count != 0;
        internal TerrainSurface SurfaceFor(int typeId)
        {
            if (!surfaces.TryGetValue(typeId, out var surface) || dirty.Remove(typeId))
            {
                surface?.Dispose();
                surface = new TerrainSurface(owner, groupsArray[(int)TransparentMode.Opaque][typeId]);
                surfaces[typeId] = surface;
            }
            return surface;
        }

        internal void Invalidate(int typeId)
        {
            staticBatches.Remove(typeId);
            if (surfaces.ContainsKey(typeId)) dirty.Add(typeId);
        }

        internal void ReleaseSurfaces()
        {
            foreach (var surface in surfaces.Values) surface.Dispose();
            surfaces.Clear();
            dirty.Clear();
        }

        private void RenderGroups(Dictionary<int, LinkedList<GameObject>> group, MRenderEventArgs arg)
        {
            foreach (var objects in group.Values)
            {
                var material = objects.First?.Value;
                if (material == null) continue;
                if (material.GetType() == typeof(Block) || material is SandBlock)
                {
                    int id = material.TypeId;
                    surfaces.TryGetValue(id, out var surface);
                    if ((surface == null || dirty.Contains(id)) && remainingSurfaceBuilds > 0 &&
                        preparationTicks < PreparationBudget)
                    {
                        long started = System.Diagnostics.Stopwatch.GetTimestamp();
                        remainingSurfaceBuilds--;
                        surface = SurfaceFor(id);
                        preparationTicks += System.Diagnostics.Stopwatch.GetTimestamp() - started;
                    }
                    surface?.Draw(arg, id);
                    continue;
                }
                bool cacheable = material is Block && material.TransparentMode == TransparentMode.Opaque;
                List<mat4[]> cached = null;
                if (cacheable && staticBatches.TryGetValue(material.TypeId, out cached))
                {
                    foreach (var batch in cached)
                        Draw(material, arg, batch);
                    continue;
                }
                if (cacheable)
                    staticBatches.Add(material.TypeId, cached = new List<mat4[]>());
                int count = 0;
                foreach (var obj in objects)
                {
                    if (!obj.Visible) continue;
                    matrices[count++] = obj.GetModelMatrixFromParent();
                    if (count == matrices.Length)
                    {
                        Submit(material, arg, count, cached);
                        count = 0;
                    }
                }
                if (count > 0)
                    Submit(material, arg, count, cached);
            }
        }

        private static void Submit(GameObject material, MRenderEventArgs arg, int count, List<mat4[]> cached)
        {
            var upload = matrices;
            if (cached != null)
            {
                upload = new mat4[count];
                Array.Copy(matrices, upload, count);
                cached.Add(upload);
            }
            else if (count < matrices.Length)
            {
                upload = batchBuffers[count] ?? (batchBuffers[count] = new mat4[count]);
                Array.Copy(matrices, upload, count);
            }
            Draw(material, arg, upload);
        }

        private static void Draw(GameObject material, MRenderEventArgs arg, mat4[] upload)
        {
            arg.MethodName = RenderStrategy.INSTANCING;
            arg.Obj = upload;
            material.RenderSelf(arg);
            GameState.visibleVoxelAcc += upload.Length;
            MRenderAction.Draws++;
            MRenderAction.Instances += upload.Length;
        }


        internal void DrawPass(MRenderEventArgs arg, bool opaque)
        {
            if (opaque && groupsArray[(int)TransparentMode.Opaque].Count == 0) return;
            if (!opaque && groupsArray[(int)TransparentMode.Transparent].Count == 0 &&
                groupsArray[(int)TransparentMode.SemiTransparent].Count == 0) return;
            if (owner.LightTextureDirty && remainingLightUploads > 0 &&
                (remainingLightUploads == 3 || preparationTicks < PreparationBudget))
            {
                long started = System.Diagnostics.Stopwatch.GetTimestamp();
                VoxelLighting.UploadForDrawing(owner);
                remainingLightUploads--;
                preparationTicks += System.Diagnostics.Stopwatch.GetTimestamp() - started;
            }
            if (owner.LightTexture == 0) return;
            arg.TerrainChunk = owner;
            VoxelLighting.Bind(owner);
            if (opaque)
                RenderGroups(groupsArray[(int)TransparentMode.Opaque], arg);
            else
            {
                GLState.CullFace.On();
                RenderGroups(groupsArray[(int)TransparentMode.Transparent], arg);
                GLState.CullFace.Off();
                RenderGroups(groupsArray[(int)TransparentMode.SemiTransparent], arg);
            }
            arg.TerrainChunk = null;
        }

        public override RenderMethod RenderSelf(MRenderEventArgs arg, bool doRender = true)
        {
            GLState.CullFace.On();
            DrawPass(arg, true);
            BeginTransparency();
            DrawPass(arg, false);
            EndTransparency();
            return null;
        }

        internal static void BeginTransparency()
        {
            GLState.DepthMask.On();
            GLState.Blending.SourceFactor = BlendSrcFactor.SrcAlpha;
            GLState.Blending.DestFactor = BlendDestFactor.OneMinusSrcAlpha;
            GLState.Blending.On();
            GLState.CullFace.Off();
        }

        internal static void EndTransparency()
        {
            GLState.CullFace.Off();
            GLState.Blending.Off();
            GLState.DepthMask.Off();
        }
    }
}
