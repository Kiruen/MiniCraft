using CSharpGL;
using fNbt;
using MiniCraft.Core.Game;
using System;
using System.IO;
using System.Linq;

namespace Test
{
    static class Program
    {
        static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            Console.WriteLine("PASS " + name);
        }

        static void Main(string[] args)
        {
            var index = new ivec3(-1, 0, 21);
            var first = NBTChunkManager.DecorationRandom(42, index);
            NBTChunkManager.DecorationRandom(42, new ivec3(2)).Next();
            var second = NBTChunkManager.DecorationRandom(42, index);
            Check(Enumerable.Range(0, 100).All(i => first.Next() == second.Next()), "repeatable chunk");
            Check(NBTChunkManager.DecorationRandom(1, index).Next() !=
                NBTChunkManager.DecorationRandom(2, index).Next(), "seed variation");

            var path = Path.GetTempFileName();
            try
            {
                if (args.Length > 0 && Directory.Exists(args[0]))
                {
                    foreach (string map in Directory.GetFiles(args[0], "*.nbt"))
                    {
                        if (new FileInfo(map).Length == 0)
                        {
                            Console.WriteLine("SKIP empty file: " + Path.GetFileName(map));
                            continue;
                        }
                        File.Copy(map, path, true);
                        var source = new NbtFile(path);
                        NBTChunkManager.WriteAtomically(path, s => source.SaveToStream(s, NbtCompression.GZip));
                        var copy = new NbtFile(path);
                        Check(copy.RootTag.Count == source.RootTag.Count && copy.RootTag.Contains("player_data"),
                            Path.GetFileName(map) + " NBT round trip");
                    }
                }
                File.WriteAllText(path, "original");
                try
                {
                    NBTChunkManager.WriteAtomically(path, stream =>
                    {
                        stream.WriteByte(1);
                        throw new IOException("simulated");
                    });
                    throw new Exception("failure swallowed");
                }
                catch (IOException ex) when (ex.Message == "simulated") { }
                Check(File.ReadAllText(path) == "original", "failed write preserves original");
                var file = new NbtFile(new NbtCompound("world") { new NbtInt("value", 42) });
                NBTChunkManager.WriteAtomically(path, s => file.SaveToStream(s, NbtCompression.GZip));
                Check(File.ReadAllText(path + ".bak") == "original", "backup");
                Check(new NbtFile(path).RootTag["value"].IntValue == 42, "compressed round trip");
                NBTChunkManager.WriteAtomically(path, s => s.WriteByte(1));
                Check(new NbtFile(path + ".bak").RootTag["value"].IntValue == 42, "rotate backup");
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
            }
        }
    }
}
