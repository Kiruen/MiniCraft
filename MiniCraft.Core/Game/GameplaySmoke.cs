using CSharpGL;
using System;

namespace MiniCraft.Core.Game
{
    internal static class GameplaySmoke
    {
        internal static Chunk CreateLightFixture()
        {
            var world = GameState.currWorld;
            var index = new ivec3(GameState.CurrChunkIndex.x, -16, GameState.CurrChunkIndex.z);
            while (world.ChunkCache.ContainsKey(index))
                index.y--;
            var chunk = new Chunk(index, world);
            for (int x = -6; x <= 6; x++)
            for (int z = -6; z <= 5; z++)
            {
                chunk[x, 0, z] = AssetManager.GenVoxel(1);
                chunk[x, 5, z] = AssetManager.GenVoxel(1);
            }
            for (int y = 1; y < 5; y++)
            for (int x = -6; x <= 6; x++)
                chunk[x, y, 5] = AssetManager.GenVoxel(1);
            world.ChunkCache.Add(index, chunk);
            GameState.player.WorldPosition = chunk.WorldPosition + new vec3(0.5f, 1.6f, -3.5f);
            GameState.player.Physics.Velocity = new vec3(0);
            GameState.MainCamera.Target = GameState.MainCamera.Position + new vec3(0, -0.12f, 1);
            return chunk;
        }

        internal static void VerifyLighting(Chunk chunk)
        {
            var lighting = chunk.World.Lighting;
            var lamp = VoxelLighting.Origin(chunk) + new ivec3(Constant.CHUNK_X_HALF_LEN - 1,
                Constant.CHUNK_Y_HALF_LEN + 1, Constant.CHUNK_Z_HALF_LEN + 2);
            Expect(lighting.GetBlockLevel(lamp) == 15, "lantern emits level 15");
            Expect(lighting.GetBlockLevel(lamp + new ivec3(1, 0, 0)) == 14 &&
                lighting.GetBlockLevel(lamp + new ivec3(2, 0, 0)) == 13, "light drops one level per cell");
            Expect(lighting.GetBlockLevel(lamp + new ivec3(0, -1, 0)) == 0, "opaque blocks stop propagation");
            Expect(lighting.GetSkyLevel(lamp) == 0 && lighting.GetSkyLevel(lamp + new ivec3(0, 600, 0)) == 15,
                "underground skylight and open overhead light differ");
            chunk[-1, 1, 2] = AssetManager.GenVoxel(VoxelLighting.Torch);
            lighting.Refresh();
            Expect(lighting.GetBlockLevel(lamp) == 14, "torch emits level 14");
            chunk[-1, 1, 2] = VoxelBase.None;
            lighting.Refresh();
            Expect(lighting.GetBlockLevel(lamp + new ivec3(1, 0, 0)) == 0, "removing light clears illumination");
        }

        internal static void VerifyMovement(Chunk chunk)
        {
            var world = chunk.World;
            var start = chunk.WorldPosition + new vec3(0.5f, 1.9005f, -3.5f);
            var player = new Player(null) { WorldPosition = start };
            var motor = player.Motor;
            for (int i = 0; i < 60; i++)
                motor.Advance(player, world, new vec3(1, 0, 0), false, false, false, false, 1f / 60);
            float straight = (player.WorldPosition - start).length();
            player = new Player(null) { WorldPosition = start };
            motor = player.Motor;
            for (int i = 0; i < 30; i++)
                motor.Advance(player, world, new vec3(1, 0, 1), false, false, false, false, 1f / 30);
            float diagonal = (player.WorldPosition - start).length();
            Expect(straight > 3.8f && straight < 4.4f && Math.Abs(straight - diagonal) < 0.06f,
                "walking distance agrees across 30/60 Hz and normalized diagonal input");

            player.WorldPosition = start;
            motor.ResetInput();
            motor.PressJump(1);
            for (int i = 0; i < 12; i++)
                motor.Advance(player, world, new vec3(0), false, false, false, false, 1f / 60);
            Expect(player.WorldPosition.y > start.y + 0.7f, "grounded jump rises");
            for (int i = 0; i < 65; i++)
                motor.Advance(player, world, new vec3(0), false, false, false, false, 1f / 60);
            Expect(motor.Grounded && Math.Abs(player.WorldPosition.y - start.y) < 0.05f, "jump lands");

            motor.PressJump(3);
            motor.PressJump(3.2);
            Expect(motor.Flying, "double tap toggles flight");
            motor.Advance(player, world, new vec3(0), false, false, true, false, 0.1f);
            float hoverY = player.WorldPosition.y;
            Expect(hoverY > start.y + 0.4f, "flight ascends");
            motor.Advance(player, world, new vec3(0), false, false, false, false, 0.1f);
            Expect(Math.Abs(player.WorldPosition.y - hoverY) < 0.001f, "flight hovers without vertical input");
            motor.Advance(player, world, new vec3(0), false, false, false, true, 0.1f);
            Expect(player.WorldPosition.y < hoverY - 0.4f, "flight descends");
            player.WorldPosition = chunk.WorldPosition + new vec3(-1f, 2.2f, 4.5f);
            for (int i = 0; i < 16; i++)
                motor.Advance(player, world, new vec3(1, 0, 1), false, false, false, false, 1f / 60);
            Expect(player.WorldPosition.z < chunk.WorldPosition.z + 4.71f &&
                player.WorldPosition.x > chunk.WorldPosition.x - 0.2f, "diagonal flight slides along a wall");
            motor.PressJump(4);
            motor.PressJump(4.2);
            Expect(!motor.Flying, "second double tap exits flight");
        }

        internal static void Verify(string mapPath)
        {
            var world = GameState.currWorld;
            var player = GameState.player;
            var bag = player.Bag;
            var index = GameState.CurrChunkIndex + new ivec3(0, 8, 0);
            while (world.ChunkCache.ContainsKey(index))
                index.y++;
            var fixture = new Chunk(index, world);
            world.ChunkCache.Add(index, fixture);
            var baseCell = new ivec3(0);
            var upperCell = new ivec3(0, 1, 0);
            var support = AssetManager.GenVoxel(1);
            fixture[baseCell] = support;
            var adjacent = new ivec3(-1, 0, 0);
            fixture[adjacent] = AssetManager.GenVoxel(1);
            var pairSurface = fixture.SurfaceFor(1);
            Expect(pairSurface.SourceFaces == 10 && pairSurface.Quads == 6, "two joined cubes merge to six quads");
            Expect(object.ReferenceEquals(pairSurface, fixture.SurfaceFor(1)), "unchanged surface reuses GPU buffers");
            Input.Interact(new RaycastHit { Obj = fixture[adjacent], Face = Direction3D.Up }, GLMouseButtons.Left);
            var singleSurface = fixture.SurfaceFor(1);
            Expect(!object.ReferenceEquals(pairSurface, singleSurface) && singleSurface.SourceFaces == 6 &&
                singleSurface.Quads == 6, "mining rebuilds the remaining cube with its exposed face");
            fixture[upperCell] = AssetManager.GenVoxel(10);
            fixture.Modified = false;

            Expect(bag.Select(10), "log slot exists");
            var log = bag.SelectedItem;
            var planks = bag.Find(15);
            log.Count = 0;
            planks.Count = 0;
            Expect(!bag.CraftSelected(), "crafting requires a log");

            // Drive the same interaction entry point as the mouse, with a known voxel target.
            var logCenter = Utility.ToGlobalPos(fixture, upperCell.x, upperCell.y, upperCell.z);
            var logHit = PhysicsEngine.Raycast(world, new Ray(logCenter + new vec3(0, 2, 0), new vec3(0, -1, 0), 4));
            Expect(logHit.Obj == fixture[upperCell] && logHit.Face == Direction3D.Up, "ray picks the log's upper face");
            Input.Interact(logHit, GLMouseButtons.Left);
            Expect(log.Count == 1 && fixture[upperCell] == VoxelBase.None && fixture.Modified,
                "mining collects a log and marks the chunk dirty");
            Input.Interact(logHit, GLMouseButtons.Left);
            Expect(log.Count == 1, "stale hits cannot collect a block twice");
            Expect(bag.CraftSelected() && log.Count == 0 && planks.Count == 3 && bag.SelectedItem == planks,
                "crafting consumes one log and selects three planks");

            var placeHit = new RaycastHit { Obj = support, Face = Direction3D.Up };
            var playerPosition = player.WorldPosition;
            player.WorldPosition = Utility.ToGlobalPos(fixture, upperCell.x, upperCell.y, upperCell.z);
            Input.Interact(placeHit, GLMouseButtons.Right);
            Expect(fixture[upperCell] == VoxelBase.None && planks.Count == 3,
                "placement inside player is rejected");
            player.WorldPosition = playerPosition;
            Input.Interact(placeHit, GLMouseButtons.Right);
            Expect(fixture[upperCell].TypeId == 15 && planks.Count == 2, "placing costs one plank");
            Input.Interact(placeHit, GLMouseButtons.Right);
            Expect(fixture[upperCell].TypeId == 15 && planks.Count == 2, "occupied cells do not consume stock");

            fixture[new ivec3(1, 0, 0)] = AssetManager.GenVoxel(1);
            Expect(bag.Select(12), "dirt slot exists");
            bag.SelectedItem.Count = 0;
            Input.Interact(new RaycastHit { Obj = fixture[new ivec3(1, 0, 0)], Face = Direction3D.Up }, GLMouseButtons.Right);
            Expect(fixture[new ivec3(1, 1, 0)] == VoxelBase.None, "empty slots cannot place blocks");

            Expect(bag.Select(6), "door slot exists");
            var door = bag.SelectedItem;
            door.Count = 1;
            var doorAnchor = new RaycastHit { Obj = fixture[new ivec3(1, 0, 0)], Face = Direction3D.Up };
            var doorBottom = new ivec3(1, 1, 0);
            var doorTop = new ivec3(1, 2, 0);
            fixture[doorTop] = AssetManager.GenVoxel(1);
            Input.Interact(doorAnchor, GLMouseButtons.Right);
            Expect(door.Count == 1 && fixture[doorBottom] == VoxelBase.None, "door needs two free cells");
            fixture[doorTop] = VoxelBase.None;
            Input.Interact(doorAnchor, GLMouseButtons.Right);
            Expect(door.Count == 0 && fixture[doorBottom].TypeId == 6 && fixture[doorTop].TypeId == 5,
                "placing one door fills both cells");
            var doorHit = new RaycastHit { Obj = fixture[doorTop], Face = Direction3D.Front };
            Input.Interact(doorHit, GLMouseButtons.Right);
            Expect(doorHit.Obj == fixture[doorTop] && fixture[doorTop].Pitch == 90 && fixture[doorBottom].Pitch == 90,
                "right click opens both halves of the door");
            Input.Interact(doorHit, GLMouseButtons.Left);
            Expect(door.Count == 1 && fixture[doorBottom] == VoxelBase.None && fixture[doorTop] == VoxelBase.None,
                "mining an open door yields one item and removes both halves");
            bag.Select(15);

            GameState.OnGameExit();
            var reloaded = new NBTChunkManager(mapPath);
            player.Bag = new ItemContainer();
            reloaded.LoadPlayerData();
            Expect(player.Bag.Find(10).Count == 0 && player.Bag.Find(15).Count == 2 &&
                player.Bag.Find(6).Count == 1 && player.Bag.SelectedItem.BindingObjId == 15,
                "inventory and selected slot reload from disk");
            var restored = reloaded.Fetch(world, index);
            Expect(restored[upperCell].TypeId == 15, "placed block reloads from disk");
            fixture[baseCell].FaceState.StateValue = 0;
            fixture.Modified = true;
            reloaded.Save(new[] { fixture });
            restored = new NBTChunkManager(mapPath).Fetch(world, index);
            Expect(!restored[baseCell].Visible, "buried block stays culled on reload");
            fixture[baseCell].Visible = false;
            Input.Interact(new RaycastHit { Obj = fixture[upperCell], Face = Direction3D.Up }, GLMouseButtons.Left);
            Expect(fixture[baseCell].Visible && fixture[baseCell].FaceState.StateValue != 0,
                "mining reveals a previously hidden face");
            VerifyBuildingCatalog(world, fixture, mapPath);
            Expect(FormMain.ShouldCapturePointer(true, true, false, false), "active gameplay captures the pointer");
            Expect(!FormMain.ShouldCapturePointer(true, true, true, false) &&
                !FormMain.ShouldCapturePointer(true, false, false, false) &&
                !FormMain.ShouldCapturePointer(false, true, false, false) &&
                !FormMain.ShouldCapturePointer(true, true, false, true), "menus, focus loss and tests release capture");
        }

        private static void VerifyBuildingCatalog(WorldNode world, Chunk fixture, string mapPath)
        {
            var usedIds = new System.Collections.Generic.HashSet<int>();
            var usedPixels = new System.Collections.Generic.HashSet<int>();
            var player = GameState.player;
            int index = 0;
            foreach (var material in BuildingMaterial.Catalog)
            {
                Expect(material.Id <= byte.MaxValue && usedIds.Add(material.Id), "unique byte-sized material ID");
                var image = (System.Drawing.Bitmap)AssetManager.GetImage(material.TextureName);
                Expect(image.Width == 32 && image.Height == 32, "generated texture has expected dimensions");
                int hash = 17;
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                        hash = unchecked(hash * 31 + image.GetPixel(x, y).ToArgb());
                Expect(usedPixels.Add(hash), "material texture differs from every other catalog tile");
                Expect(AssetManager.GetTexture(material.TextureName) != null, "material uploads to OpenGL");

                var cell = new ivec3(index % 8 - 4, 4, index / 8 - 4);
                fixture[cell] = AssetManager.GenVoxel(material.Id);
                if (material.Id != VoxelLighting.Torch)
                    Expect(fixture.SurfaceFor(material.Id).Quads > 0, "material uses the greedy surface path");
                player.Bag.Find(material.Id).Count = 0;
                player.Bag.TakeBuildingStack(material);
                Expect(player.Bag.SelectedItem.BindingObjId == material.Id && player.Bag.SelectedItem.Count == 32,
                    "catalog loads the requested stack into the hotbar");
                index++;
            }
            Expect(usedIds.Count >= 50, "at least 50 new building materials");
            GameState.OnGameExit();
            var reader = new NBTChunkManager(mapPath);
            var restored = reader.Fetch(world, fixture.Index);
            player.Bag = new ItemContainer();
            reader.LoadPlayerData();
            index = 0;
            foreach (var material in BuildingMaterial.Catalog)
            {
                var cell = new ivec3(index % 8 - 4, 4, index / 8 - 4);
                Expect(restored[cell].TypeId == material.Id && player.Bag.Find(material.Id).Count == 32,
                    "world and inventory round-trip every new material");
                index++;
            }
            fixture.ReleaseSurfaces();
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("Gameplay smoke failed: " + message);
        }
    }
}
