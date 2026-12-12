using System;
using CSharpGL;

namespace MiniCraft.Core.Game
{
    internal sealed class PlayerMotor
    {
        internal const float Step = 1f / 120f;
        private float accumulated;
        private float verticalSpeed;
        private vec3 horizontalSpeed;
        private double lastJump = double.NegativeInfinity;
        private bool jumpQueued;

        internal bool Flying { get; private set; }
        internal bool Grounded { get; private set; }

        internal void ResetInput()
        {
            jumpQueued = false;
            lastJump = double.NegativeInfinity;
            accumulated = 0;
            horizontalSpeed = new vec3(0);
        }

        internal void ToggleFlight()
        {
            Flying = !Flying;
            verticalSpeed = 0;
            jumpQueued = false;
            lastJump = double.NegativeInfinity;
        }

        internal void PressJump(double seconds)
        {
            if (seconds - lastJump <= 0.30)
                ToggleFlight();
            else
            {
                lastJump = seconds;
                jumpQueued = true;
            }
        }

        internal void Advance(Player player, WorldNode world, vec3 intent, bool sprint,
            bool crouch, bool ascend, bool descend, float seconds)
        {
            accumulated += Math.Min(seconds, 0.10f);
            var p = player.WorldPosition;
            if (Intersects(world, p, player.ModelSize) && !world[p].Temporary)
                for (int step = 1; step <= 8; step++)
                {
                    var lifted = p + new vec3(0, step * 0.25f, 0);
                    if (Intersects(world, lifted, player.ModelSize)) continue;
                    p = lifted;
                    break;
                }
            float speed = Flying ? (sprint ? 11f : 7.2f) : crouch ? 1.5f : sprint ? 5.7f : 4.3f;
            if (intent.dot(intent) > 1f) intent = intent.normalize();

            while (accumulated >= Step)
            {
                accumulated -= Step;
                Grounded = !Flying && Intersects(world, p - new vec3(0, 0.025f, 0), player.ModelSize);
                if (Flying)
                    verticalSpeed = ((ascend ? 1 : 0) - (descend ? 1 : 0)) * 5f;
                else
                {
                    bool swimming = world[p][p] is Water;
                    if (jumpQueued && Grounded) verticalSpeed = 8f;
                    else if (swimming && ascend) verticalSpeed = 3.5f;
                    else if (Grounded && verticalSpeed <= 0) verticalSpeed = 0;
                    else verticalSpeed = Math.Max(-32f, verticalSpeed - (swimming ? 4f : 25f) * Step);
                }
                jumpQueued = false;

                var target = intent * speed;
                float blend = Math.Min(1, (Flying ? 19 : Grounded ? 26 : 14) * Step);
                horizontalSpeed += (target - horizontalSpeed) * blend;
                bool stayOnLedge = crouch && Grounded && !Flying;
                MoveAxis(world, ref p, new vec3(horizontalSpeed.x * Step, 0, 0), player.ModelSize, stayOnLedge);
                MoveAxis(world, ref p, new vec3(0, 0, horizontalSpeed.z * Step), player.ModelSize, stayOnLedge);
                if (!MoveAxis(world, ref p, new vec3(0, verticalSpeed * Step, 0), player.ModelSize, false))
                {
                    Grounded = verticalSpeed < 0 && !Flying;
                    verticalSpeed = 0;
                }
            }
            float targetEye = crouch && !Flying ? 0.62f : 0.8f;
            player.EyeOffset += (targetEye - player.EyeOffset) * Math.Min(1f, seconds * 15);
            player.WorldPosition = p;
        }

        private static bool MoveAxis(WorldNode world, ref vec3 position, vec3 movement, vec3 size, bool stayOnLedge)
        {
            if (movement == new vec3(0)) return true;
            var end = position + movement;
            if (stayOnLedge && !Intersects(world, end - new vec3(0, 0.06f, 0), size)) return false;
            if (Intersects(world, end, size))
            {
                // Find the last free point on this axis to avoid visible hover gaps.
                float free = 0f, blocked = 1f;
                for (int iteration = 0; iteration < 7; iteration++)
                {
                    float probe = (free + blocked) * 0.5f;
                    if (Intersects(world, position + movement * probe, size)) blocked = probe;
                    else free = probe;
                }
                position += movement * free;
                return false;
            }
            position = end;
            return true;
        }

        internal static bool Intersects(WorldNode world, vec3 position, vec3 size)
        {
            var half = size * 0.5f - new vec3(0.0005f);
            var min = position - half;
            var max = position + half;
            for (int y = (int)Math.Floor(min.y); y <= Math.Floor(max.y); y++)
            for (int z = (int)Math.Floor(min.z); z <= Math.Floor(max.z); z++)
            for (int x = (int)Math.Floor(min.x); x <= Math.Floor(max.x); x++)
            {
                var cell = new vec3(x + 0.5f, y + 0.5f, z + 0.5f);
                var chunk = world[cell];
                if (chunk.Temporary) return true;
                var voxel = chunk[cell];
                if (voxel == VoxelBase.None || PhysicsEngine.IsPassable(voxel.Physics)) continue;
                if (voxel is Block) return true;
                var box = voxel.Physics.Wrapper as AABB;
                if (box == null) return true;
                var a = box.Min;
                var b = box.Max;
                if (max.x > Math.Min(a.x, b.x) && min.x < Math.Max(a.x, b.x) &&
                    max.y > Math.Min(a.y, b.y) && min.y < Math.Max(a.y, b.y) &&
                    max.z > Math.Min(a.z, b.z) && min.z < Math.Max(a.z, b.z)) return true;
            }
            return false;
        }
    }
}
