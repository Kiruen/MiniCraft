using CSharpGL;
using System;

namespace MiniCraft.Core.Game
{
    internal static class GameplaySmoke
    {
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
        }

        private static void Expect(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("Gameplay smoke failed: " + message);
        }
    }
}
