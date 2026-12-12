using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using MiniCraft.Core.Game;

namespace MiniCraft.Core
{
    internal sealed class BuildingCatalogForm : Form
    {
        internal BuildingCatalogForm(ItemContainer bag)
        {
            Text = "建造材料";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(480, 450);
            MinimumSize = new Size(360, 320);
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var group = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "材料分类" };
            group.Items.Add("全部材料");
            group.Items.AddRange(BuildingMaterial.Catalog.Select(item => item.Category).Distinct().ToArray());

            var list = new ListBox { Dock = DockStyle.Fill, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 36, AccessibleName = "材料" };
            var take = new Button { Text = "领取 32 块", AutoSize = true, Dock = DockStyle.Right };
            var cancel = new Button { Text = "返回", DialogResult = DialogResult.Cancel, AutoSize = true, Dock = DockStyle.Left };
            var buttons = new Panel { Height = 36, Dock = DockStyle.Fill };
            buttons.Controls.Add(take);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(group, 0, 0);
            layout.Controls.Add(list, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);

            group.SelectedIndexChanged += (sender, args) =>
            {
                list.BeginUpdate();
                list.Items.Clear();
                list.Items.AddRange(BuildingMaterial.Catalog.Where(item => group.SelectedIndex == 0 ||
                    item.Category == (string)group.SelectedItem).ToArray());
                list.SelectedIndex = 0;
                list.EndUpdate();
            };
            list.DrawItem += (sender, args) =>
            {
                if (args.Index < 0) return;
                args.DrawBackground();
                var item = (BuildingMaterial)list.Items[args.Index];
                var previous = args.Graphics.InterpolationMode;
                args.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                args.Graphics.DrawImage(AssetManager.GetImage(item.TextureName), args.Bounds.X + 5, args.Bounds.Y + 3, 30, 30);
                args.Graphics.InterpolationMode = previous;
                var label = Rectangle.FromLTRB(args.Bounds.Left + 45, args.Bounds.Top, args.Bounds.Right - 6, args.Bounds.Bottom);
                TextRenderer.DrawText(args.Graphics, item.ToString(), args.Font, label, args.ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                args.DrawFocusRectangle();
            };
            take.Click += (sender, args) =>
            {
                if (!(list.SelectedItem is BuildingMaterial material)) return;
                bag.TakeBuildingStack(material);
                DialogResult = DialogResult.OK;
            };
            list.DoubleClick += (sender, args) =>
            {
                if (list.IndexFromPoint(list.PointToClient(Cursor.Position)) >= 0)
                    take.PerformClick();
            };
            group.SelectedIndex = 0;
            AcceptButton = take;
            CancelButton = cancel;
            ActiveControl = list;
        }
    }
}
