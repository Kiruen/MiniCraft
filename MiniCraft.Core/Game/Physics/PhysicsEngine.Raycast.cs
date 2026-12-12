using CSharpGL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace MiniCraft.Core.Game
{
    public class RaycastHit
    {
        public Direction3D Face;
        public uint[] Triangle;
        public vec3 HitPoint;
        public GameObject Obj;
    }

    public struct Ray
    {
        public vec3 Start;
        public vec3 Direction;
        public vec3 End;
        public float MaxDistance;

        /// <summary>
        /// 射线
        /// </summary>
        /// <param name="start">起始点</param>
        /// <param name="dir">方向。不必是单位向量，因为将会自动单位化</param>
        /// <param name="maxDist">射线延伸的最大值，可为负数</param>
        public Ray(vec3 start, vec3 dir, float maxDist)
        {
            Start = start;
            Direction = dir.normalize();
            MaxDistance = maxDist;
            End = Start + Direction * MaxDistance;
        }

        public Ray(vec3 start, vec3 end)
        {
            Start = start;
            var rawDir = end - start;
            Direction = rawDir.normalize();
            MaxDistance = rawDir.length();
            End = end;
        }

        public vec3 Extend(float dist)
        {
            return Start + dist * Direction;
        }
    }

    public static partial class PhysicsEngine
    {
        public static RaycastHit Raycast(WorldNode world, Ray ray)
        {
            var cell = new ivec3((int)Math.Floor(ray.Start.x), (int)Math.Floor(ray.Start.y), (int)Math.Floor(ray.Start.z));
            int sx = Math.Sign(ray.Direction.x), sy = Math.Sign(ray.Direction.y), sz = Math.Sign(ray.Direction.z);
            float dx = Math.Abs(1 / ray.Direction.x), dy = Math.Abs(1 / ray.Direction.y), dz = Math.Abs(1 / ray.Direction.z);
            float tx = NextBoundary(ray.Start.x, cell.x, sx, dx);
            float ty = NextBoundary(ray.Start.y, cell.y, sy, dy);
            float tz = NextBoundary(ray.Start.z, cell.z, sz, dz);
            Direction3D face = Direction3D.Unknown;
            float distance = 0;
            while (distance <= ray.MaxDistance)
            {
                var center = new vec3(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
                var chunk = world[center];
                if (!chunk.Temporary && chunk.Visible)
                {
                    var voxel = chunk[center];
                    if (voxel != VoxelBase.None && voxel.Visible)
                    {
                        if (voxel is Block && face != Direction3D.Unknown)
                            return new RaycastHit { Obj = voxel, Face = face, HitPoint = ray.Extend(distance) };
                        if (IntersectAABB(ray, voxel.Physics.Wrapper as AABB, out var triangle, out var point)
                            && (point - ray.Start).length() <= ray.MaxDistance)
                            return new RaycastHit { Obj = voxel, Triangle = triangle, HitPoint = point,
                                Face = (Direction3D)(triangle[0] / 4 + 1) };
                    }
                }

                if (tx <= ty && tx <= tz)
                {
                    distance = tx; tx += dx; cell.x += sx;
                    face = sx > 0 ? Direction3D.Left : Direction3D.Right;
                }
                else if (ty <= tz)
                {
                    distance = ty; ty += dy; cell.y += sy;
                    face = sy > 0 ? Direction3D.Down : Direction3D.Up;
                }
                else
                {
                    distance = tz; tz += dz; cell.z += sz;
                    face = sz > 0 ? Direction3D.Back : Direction3D.Front;
                }
            }
            return new RaycastHit { Obj = VoxelBase.None };
        }

        private static float NextBoundary(float start, int cell, int step, float reciprocal) =>
            step == 0 ? float.PositiveInfinity : Math.Abs(cell + (step > 0 ? 1 : 0) - start) * reciprocal;
    }
}
