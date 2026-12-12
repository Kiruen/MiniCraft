using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace MiniCraft.Core.Game
{
    internal sealed class BuildingMaterial
    {
        private enum Pattern { Stone, Brick, Wood, Metal, Ceramic, Ore, Fabric, Torch, Lantern }

        internal static IReadOnlyList<BuildingMaterial> Catalog { get; } = Array.AsReadOnly(new[]
        {
            new BuildingMaterial(32, "石材", "花岗岩", 0x987770, Pattern.Stone),
            new BuildingMaterial(33, "石材", "板岩", 0x4c596b, Pattern.Stone),
            new BuildingMaterial(34, "石材", "灰岩", 0xaaa79b, Pattern.Stone),
            new BuildingMaterial(35, "石材", "玄武岩", 0x434047, Pattern.Stone),
            new BuildingMaterial(36, "石材", "砂岩", 0xc4a77d, Pattern.Stone),
            new BuildingMaterial(37, "石材", "大理石", 0xd6d2ce, Pattern.Stone),
            new BuildingMaterial(38, "石材", "蛇纹石", 0x63866e, Pattern.Stone),
            new BuildingMaterial(39, "石材", "红砂岩", 0xb27254, Pattern.Stone),
            new BuildingMaterial(40, "砌砖", "赤陶砖", 0xa6503b, Pattern.Brick),
            new BuildingMaterial(41, "砌砖", "青砖", 0x58666b, Pattern.Brick),
            new BuildingMaterial(42, "砌砖", "火山砖", 0x6a5055, Pattern.Brick),
            new BuildingMaterial(43, "砌砖", "蜜色砖", 0xb98d54, Pattern.Brick),
            new BuildingMaterial(44, "砌砖", "白釉砖", 0xc9c2af, Pattern.Brick),
            new BuildingMaterial(45, "砌砖", "苔纹砖", 0x718562, Pattern.Brick),
            new BuildingMaterial(46, "砌砖", "海盐砖", 0x759c9e, Pattern.Brick),
            new BuildingMaterial(47, "砌砖", "暮紫砖", 0x82728f, Pattern.Brick),
            new BuildingMaterial(48, "木板", "胡桃木", 0x79513a, Pattern.Wood),
            new BuildingMaterial(49, "木板", "赤杨木", 0xb86946, Pattern.Wood),
            new BuildingMaterial(50, "木板", "白桦木", 0xcdb388, Pattern.Wood),
            new BuildingMaterial(51, "木板", "雪松木", 0x9a6548, Pattern.Wood),
            new BuildingMaterial(52, "木板", "乌木", 0x51403e, Pattern.Wood),
            new BuildingMaterial(53, "木板", "橄榄木", 0x988451, Pattern.Wood),
            new BuildingMaterial(54, "木板", "金合欢", 0xb67d44, Pattern.Wood),
            new BuildingMaterial(55, "木板", "银灰木", 0x928e81, Pattern.Wood),
            new BuildingMaterial(56, "金属", "铜板", 0xb47756, Pattern.Metal),
            new BuildingMaterial(57, "金属", "青铜板", 0x9f8757, Pattern.Metal),
            new BuildingMaterial(58, "金属", "漆钢板", 0x4e6c73, Pattern.Metal),
            new BuildingMaterial(59, "金属", "铁板", 0x777d86, Pattern.Metal),
            new BuildingMaterial(60, "金属", "蓝钢板", 0x587aa0, Pattern.Metal),
            new BuildingMaterial(61, "金属", "黑铁板", 0x50505b, Pattern.Metal),
            new BuildingMaterial(62, "金属", "氧化铜", 0x549681, Pattern.Metal),
            new BuildingMaterial(63, "金属", "黄铜板", 0xb2a05a, Pattern.Metal),
            new BuildingMaterial(64, "陶瓷", "月白瓷", 0xc7d2d3, Pattern.Ceramic),
            new BuildingMaterial(65, "陶瓷", "湖蓝瓷", 0x5e93a6, Pattern.Ceramic),
            new BuildingMaterial(66, "陶瓷", "松绿瓷", 0x578477, Pattern.Ceramic),
            new BuildingMaterial(67, "陶瓷", "石榴釉", 0xa34d54, Pattern.Ceramic),
            new BuildingMaterial(68, "陶瓷", "琥珀釉", 0xbd874d, Pattern.Ceramic),
            new BuildingMaterial(69, "陶瓷", "鸢尾釉", 0x7970a6, Pattern.Ceramic),
            new BuildingMaterial(70, "陶瓷", "粉霞釉", 0xbb7e88, Pattern.Ceramic),
            new BuildingMaterial(71, "陶瓷", "烟墨釉", 0x515664, Pattern.Ceramic),
            new BuildingMaterial(72, "矿石", "赤铁矿", 0xb15248, Pattern.Ore),
            new BuildingMaterial(73, "矿石", "青铜矿", 0x68a18b, Pattern.Ore),
            new BuildingMaterial(74, "矿石", "黄铁矿", 0xc5ad56, Pattern.Ore),
            new BuildingMaterial(75, "矿石", "蓝晶矿", 0x648ec2, Pattern.Ore),
            new BuildingMaterial(76, "矿石", "紫晶矿", 0xa079c2, Pattern.Ore),
            new BuildingMaterial(77, "矿石", "冰晶矿", 0xa1d2df, Pattern.Ore),
            new BuildingMaterial(78, "矿石", "绿晶矿", 0x83bc76, Pattern.Ore),
            new BuildingMaterial(79, "矿石", "橙辉矿", 0xd79554, Pattern.Ore),
            new BuildingMaterial(80, "织物", "绯红织纹", 0xaa575d, Pattern.Fabric),
            new BuildingMaterial(81, "织物", "鹅黄织纹", 0xc4a769, Pattern.Fabric),
            new BuildingMaterial(82, "织物", "亚麻织纹", 0xb1a38b, Pattern.Fabric),
            new BuildingMaterial(83, "织物", "苔绿织纹", 0x759466, Pattern.Fabric),
            new BuildingMaterial(84, "织物", "靛青织纹", 0x60749b, Pattern.Fabric),
            new BuildingMaterial(85, "织物", "洋紫织纹", 0x886d95, Pattern.Fabric),
            new BuildingMaterial(86, "织物", "海青织纹", 0x5a9291, Pattern.Fabric),
            new BuildingMaterial(87, "织物", "墨灰织纹", 0x67616b, Pattern.Fabric),
            new BuildingMaterial(VoxelLighting.Torch, "照明", "火把", 0xffbc4d, Pattern.Torch),
            new BuildingMaterial(VoxelLighting.Lantern, "照明", "琥珀灯", 0xffba57, Pattern.Lantern),
        });

        private static readonly Dictionary<string, BuildingMaterial> byTexture =
            Catalog.ToDictionary(material => material.TextureName, StringComparer.Ordinal);
        internal static bool TryFind(string name, out BuildingMaterial material) => byTexture.TryGetValue(name, out material);

        internal int Id { get; }
        internal string Category { get; }
        internal string Name { get; }
        internal string TextureName => "build_" + Id;
        private readonly Color color;
        private readonly Pattern pattern;

        private BuildingMaterial(int id, string category, string name, int rgb, Pattern pattern)
        {
            Id = id;
            Category = category;
            Name = name;
            color = Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            this.pattern = pattern;
        }

        internal Bitmap CreateTexture()
        {
            const int size = 32;
            var bitmap = new Bitmap(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int noise = Grain(x, y);
                int tone;
                switch (pattern)
                {
                    case Pattern.Torch:
                        if (y < 5 || y > 27 || x < 12 || x > 19 ||
                            (y > 14 && (x < 14 || x > 17))) continue;
                        if (y > 14)
                        {
                            bitmap.SetPixel(x, y, Color.FromArgb(115 + noise, 70 + noise, 32));
                            continue;
                        }
                        tone = x >= 14 && x <= 17 && y >= 9 ? 30 : -18 + noise;
                        break;
                    case Pattern.Lantern:
                        if (x < 4 || x >= 28 || y < 4 || y >= 28 || x % 8 < 2)
                        {
                            bitmap.SetPixel(x, y, Color.FromArgb(62 + noise, 48 + noise, 38 + noise));
                            continue;
                        }
                        tone = 20 - Math.Abs(y - 16) * 3 + noise;
                        break;
                    case Pattern.Brick:
                        int joint = (x + (y / 8 % 2) * 8) % 16;
                        tone = joint == 0 || y % 8 == 0 ? -44 : joint == 1 || y % 8 == 1 ? 16 : noise;
                        break;
                    case Pattern.Wood:
                        tone = y % 8 == 0 ? -41 : y % 8 == 1 ? 16 :
                            Grain(x / 8, y) * 2 + noise / 2 - (x + (y / 8) * 8 == 16 ? 18 : 0);
                        break;
                    case Pattern.Metal:
                        bool rivet = (x == 3 || x == 28) && (y == 3 || y == 28);
                        tone = rivet ? 58 : x == 0 || y == 0 ? -34 : x == 1 || y == 1 ? 24 : noise / 3 + y / 3;
                        break;
                    case Pattern.Ceramic:
                        int edge = Math.Min(Math.Min(x % 16, 15 - x % 16), Math.Min(y % 16, 15 - y % 16));
                        tone = edge == 0 ? -42 : edge == 1 ? 22 : 13 - (x % 16 + y % 16) + noise / 3;
                        break;
                    case Pattern.Ore:
                        bool crystal = Math.Abs(x % 8 - 3) + Math.Abs(y % 8 - 3) < 3 && Grain(x / 8, y / 8) >= 0;
                        tone = crystal ? 17 + noise : -64 + noise;
                        break;
                    case Pattern.Fabric:
                        tone = ((x / 2 + y / 2) % 2 == 0 ? 9 : -11) + (x % 2 == 0 ? 6 : -3) + noise / 3;
                        break;
                    default:
                        tone = Grain(x / 4, y / 4) + noise + ((x + y * 2 + Id) % 17 == 0 ? -22 : 0);
                        break;
                }
                bitmap.SetPixel(x, y, Color.FromArgb(Channel(color.R + tone), Channel(color.G + tone), Channel(color.B + tone)));
            }
            return bitmap;
        }

        private int Grain(int x, int y)
        {
            uint hash = unchecked((uint)(x * 374761393 + y * 668265263 + Id * 69069));
            hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
            return (int)((hash ^ (hash >> 16)) % 23) - 11;
        }

        private static int Channel(int value) => Math.Max(0, Math.Min(255, value));

        public override string ToString() => Category + "  /  " + Name;
    }
}
