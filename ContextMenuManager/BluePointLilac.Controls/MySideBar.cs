using BluePointLilac.Methods;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BluePointLilac.Controls
{
    public sealed class MySideBar : Panel
    {
        public MySideBar()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
            this.Dock = DockStyle.Left;
            this.ItemHeight = 30.DpiZoom();
            this.Font = SystemFonts.MenuFont;
            this.Font = new Font(this.Font.FontFamily, this.Font.Size + 1F);
            this.ForeColor = Color.FromArgb(55, 65, 81);
            this.BackColor = Color.FromArgb(247, 248, 250);
            this.TabStop = true;
            this.AccessibleRole = AccessibleRole.List;
            this.AccessibleName = "导航";
            this.BackgroundImageLayout = ImageLayout.None;
            this.SelectedIndex = -1;
        }

        private string[] itemNames;
        public string[] ItemNames
        {
            get => itemNames;
            set
            {
                itemNames = value;
                if(value != null && !IsFixedWidth)
                {
                    int maxWidth = 0;
                    Array.ForEach(value, str => maxWidth = Math.Max(maxWidth, GetItemWidth(str)));
                    this.Width = maxWidth + 2 * HorizontalSpace;
                }
                HoveredIndex = -1;
                PaintItems();
                SelectedIndex = -1;
            }
        }

        private int itemHeight;
        public int ItemHeight
        {
            get => itemHeight;
            set
            {
                itemHeight = value;
                PaintItems();
            }
        }//项上下边缘距离
        public int TopSpace { get; set; } = 2.DpiZoom();//第一项顶部与上边缘的距离
        public int HorizontalSpace { get; set; } = 20.DpiZoom();//项文字与项左右边缘距离
        private float VerticalSpace => (itemHeight - TextHeight) * 0.5F;//项文字与项上下边缘距离
        private int TextHeight => TextRenderer.MeasureText(" ", Font).Height;//项文字高度
        public bool IsFixedWidth { get; set; } = true;//是否固定宽度

        public Color SeparatorColor
        {
            get => separatorColor;
            set { separatorColor = value; Invalidate(); }
        }//分隔线颜色
        public Color SelectedBackColor
        {
            get => selectedBackColor;
            set { selectedBackColor = value; Invalidate(); }
        }
        public Color HoveredBackColor
        {
            get => hoveredBackColor;
            set { hoveredBackColor = value; Invalidate(); }
        }
        public Color SelectedForeColor
        {
            get => selectedForeColor;
            set { selectedForeColor = value; Invalidate(); }
        }
        public Color HoveredForeColor
        {
            get => hoveredForeColor;
            set { hoveredForeColor = value; Invalidate(); }
        }

        private Color separatorColor = Color.FromArgb(225, 229, 235);
        private Color selectedBackColor = Color.FromArgb(219, 234, 254);
        private Color hoveredBackColor = Color.FromArgb(235, 243, 255);
        private Color selectedForeColor = Color.FromArgb(29, 78, 137);
        private Color hoveredForeColor = Color.FromArgb(29, 78, 137);

        /// <summary>获取项目宽度</summary>
        public int GetItemWidth(string str)
        {
            if(string.IsNullOrEmpty(str)) return 0;
            return TextRenderer.MeasureText(str, Font).Width + 2 * HorizontalSpace;
        }

        /// <summary>绘制所有项目作为底图</summary>
        private void PaintItems()
        {
            Invalidate();
        }

        /// <summary>刷新选中的项目</summary>
        private void RefreshItem(int index)
        {
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using(Brush normalBrush = new SolidBrush(ForeColor))
            using(Brush selectedBrush = new SolidBrush(SelectedForeColor))
            using(Brush hoveredBrush = new SolidBrush(HoveredForeColor))
            using(Brush selectedBackBrush = new SolidBrush(SelectedBackColor))
            using(Brush hoveredBackBrush = new SolidBrush(HoveredBackColor))
            using(Pen separatorPen = new Pen(SeparatorColor))
            {
                if(itemNames != null)
                {
                    for(int i = 0; i < itemNames.Length; i++)
                    {
                        int top = TopSpace + i * ItemHeight;
                        string text = itemNames[i];
                        if(text == null)
                        {
                            e.Graphics.DrawLine(separatorPen,
                                new PointF(HorizontalSpace, top + ItemHeight * 0.5F),
                                new PointF(Width - HorizontalSpace, top + ItemHeight * 0.5F));
                            continue;
                        }

                        Brush textBrush = normalBrush;
                        if(i == SelectedIndex)
                        {
                            FillHighlight(e.Graphics, selectedBackBrush, top);
                            textBrush = selectedBrush;
                        }
                        else if(i == HoveredIndex)
                        {
                            FillHighlight(e.Graphics, hoveredBackBrush, top);
                            textBrush = hoveredBrush;
                        }
                        e.Graphics.DrawString(text, Font, textBrush,
                            new PointF(HorizontalSpace, top + VerticalSpace));
                    }
                }
                e.Graphics.DrawLine(separatorPen, Width - 1, 0, Width - 1, Height);
            }
        }

        private void FillHighlight(Graphics graphics, Brush brush, int top)
        {
            Rectangle bounds = new Rectangle(6, top + 2, Math.Max(1, Width - 12), Math.Max(1, ItemHeight - 4));
            int radius = Math.Min(10, bounds.Height / 2);
            using(GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(bounds.Left, bounds.Top, radius * 2, radius * 2, 180, 90);
                path.AddArc(bounds.Right - radius * 2, bounds.Top, radius * 2, radius * 2, 270, 90);
                path.AddArc(bounds.Right - radius * 2, bounds.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
                path.CloseFigure();
                graphics.FillPath(brush, path);
            }
        }

        /// <summary>显示选中的项目</summary>
        private void ShowItem(bool select, MouseEventArgs e)
        {
            if(itemNames == null) return;
            int index = (e.Y - TopSpace) / ItemHeight;
            if(index >= itemNames.Length || index < 0 || string.IsNullOrEmpty(itemNames[index]) || index == SelectedIndex)
            {
                this.Cursor = Cursors.Default;
                HoveredIndex = SelectedIndex;
            }
            else
            {
                this.Cursor = Cursors.Hand;
                if(select) SelectedIndex = index;
                else HoveredIndex = index;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ShowItem(false, e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.Focus();
            if(e.Button == MouseButtons.Left) ShowItem(true, e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if(itemNames == null || itemNames.Length == 0) return;
            int step = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            if(step != 0)
            {
                int index = FindSelectableIndex(SelectedIndex + step, step);
                if(index >= 0) SelectedIndex = index;
                e.Handled = true;
            }
            else if(e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if(SelectedIndex >= 0) SelectIndexChanged?.Invoke(this, null);
                e.Handled = true;
            }
        }

        private int FindSelectableIndex(int index, int step)
        {
            while(index >= 0 && index < itemNames.Length)
            {
                if(!string.IsNullOrEmpty(itemNames[index])) return index;
                index += step;
            }
            return -1;
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            HoveredIndex = SelectedIndex;
        }

        public event EventHandler SelectIndexChanged;

        public event EventHandler HoverIndexChanged;

        private int selectIndex;
        public int SelectedIndex
        {
            get => selectIndex;
            set
            {
                if(itemNames != null && (value < -1 || value >= itemNames.Length)) value = -1;
                if(selectIndex == value) return;
                HoveredIndex = value;
                RefreshItem(value);
                selectIndex = value;
                SelectIndexChanged?.Invoke(this, null);
            }
        }

        private int hoverIndex;
        public int HoveredIndex
        {
            get => hoverIndex;
            set
            {
                if(hoverIndex == value) return;
                RefreshItem(value);
                hoverIndex = value;
                HoverIndexChanged?.Invoke(this, null);
            }
        }
    }
}
