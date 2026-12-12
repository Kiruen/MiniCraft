using CSharpGL;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MiniCraft.Core.Game
{
    public class ItemContainer
    {
        private const int HotbarSize = 10;
        private readonly List<Item> items = new List<Item>(16);
        public IReadOnlyList<Item> Items => items;

        private int selectedIndex;
        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                selectedIndex = ((value % items.Count) + items.Count) % items.Count;
            }
        }
        public Item SelectedItem => items[SelectedIndex];
        private int FirstVisibleSlot => Math.Max(0, SelectedIndex - HotbarSize + 1);

        public ItemContainer()
        {
            foreach (var id in AssetManager.IDToType.Keys.OrderBy(id => id))
                if (id != 0 && id != 4 && id != 5)
                    items.Add(new Item { BindingObjId = id });
        }

        public bool Select(int typeId)
        {
            int slot = items.FindIndex(item => item.BindingObjId == typeId);
            if (slot < 0)
                return false;
            SelectedIndex = slot;
            return true;
        }

        internal void SelectVisibleSlot(int slot)
        {
            if (FirstVisibleSlot + slot < items.Count)
                SelectedIndex = FirstVisibleSlot + slot;
        }

        public Item Find(int typeId) => items.Find(item => item.BindingObjId == typeId);

        internal void TakeBuildingStack(BuildingMaterial material)
        {
            if (!Select(material.Id)) return;
            var item = SelectedItem;
            item.Count = (int)Math.Min(int.MaxValue, (long)item.Count + 32);
        }

        internal void Collect(int typeId)
        {
            var item = Find(typeId == 5 ? 6 : typeId);
            if (item != null && item.Count < int.MaxValue)
                item.Count++;
        }

        public bool CraftSelected()
        {
            var log = SelectedItem;
            var planks = Find(15);
            if (log.BindingObjId != 10 || log.Count == 0 || planks == null ||
                planks.Count > int.MaxValue - 3)
                return false;
            log.Count--;
            planks.Count += 3;
            Select(planks.BindingObjId);
            return true;
        }

        private static readonly Pen selection = new Pen(Color.Gold, 2);
        private static readonly Brush emptySlot = new SolidBrush(Color.FromArgb(140, 0, 0, 0));

        public void Render(Graphics e, Rectangle clip)
        {
            int slots = Math.Min(HotbarSize, items.Count);
            int size = Math.Min(clip.Height, clip.Width / slots);
            if (size < 6)
                return;
            int first = FirstVisibleSlot;
            int left = (clip.Width - slots * size) / 2;
            for (int slot = 0; slot < slots; slot++)
            {
                var item = items[first + slot];
                int x = left + slot * size;
                e.FillRectangle(Brushes.DimGray, x, 0, size, size);
                e.DrawImage(AssetManager.GetImage(AssetManager.GetObjName(item.BindingObjId)), x + 2, 2, size - 4, size - 4);
                if (item.Count == 0)
                    e.FillRectangle(emptySlot, x + 2, 2, size - 4, size - 4);
                TextRenderer.DrawText(e, item.Count.ToString(), SystemFonts.DefaultFont,
                    new Rectangle(x + 2, 2, size - 4, size - 4), Color.White, Color.Black,
                    TextFormatFlags.Right | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                if (first + slot == SelectedIndex)
                    e.DrawRectangle(selection, x + 1, 1, size - 2, size - 2);
            }
        }
    }
}
