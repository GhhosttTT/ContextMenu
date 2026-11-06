using BluePointLilac.Methods;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BluePointLilac.Controls
{
    public class MyListBox : Panel
    {
        public MyListBox()
        {
            this.AutoScroll = true;
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.AccessibleRole = AccessibleRole.List;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            //使滚动幅度与MyListItem的高度相配合，防止滚动过快导致来不及重绘界面变花
            base.OnMouseWheel(new MouseEventArgs(e.Button, e.Clicks, e.X, e.Y, Math.Sign(e.Delta) * 50.DpiZoom()));
        }
    }

    public class MyList : FlowLayoutPanel
    {
        public MyListBox Owner
        {
            get => (MyListBox)this.Parent;
            set => this.Parent = value;
        }

        public MyList(MyListBox owner) : this()
        {
            this.Owner = owner;
        }

        public MyList()
        {
            this.AutoSize = true;
            this.WrapContents = true;
            this.Dock = DockStyle.Top;
            this.DoubleBuffered = true;
            this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            this.AccessibleRole = AccessibleRole.List;
        }

        private MyListItem hoveredItem;
        public MyListItem HoveredItem
        {
            get => hoveredItem;
            set
            {
                if(hoveredItem == value) return;
                if(hoveredItem != null)
                {
                    hoveredItem.ForeColor = Color.FromArgb(90, 90, 90);
                    //hoveredItem.BackColor = Color.FromArgb(250, 250, 250);
                    //hoveredItem.Font = new Font(hoveredItem.Font, FontStyle.Regular);
                }
                hoveredItem = value;
                if(hoveredItem != null)
                {
                    value.ForeColor = Color.FromArgb(0, 138, 217);
                    //value.BackColor = Color.FromArgb(200, 230, 250);
                    //value.Font = new Font(hoveredItem.Font, FontStyle.Bold);
                    value.Focus();
                }
                HoveredItemChanged?.Invoke(this, null);
            }
        }

        public event EventHandler HoveredItemChanged;

        private readonly Dictionary<MyListItem, EventHandler> itemMouseEnterHandlers
            = new Dictionary<MyListItem, EventHandler>();
        private readonly Dictionary<MyListItem, MouseEventHandler> itemMouseWheelHandlers
            = new Dictionary<MyListItem, MouseEventHandler>();
        private readonly Dictionary<MyListItem, EventHandler> itemResizeHandlers
            = new Dictionary<MyListItem, EventHandler>();
        private readonly Dictionary<MyListItem, MyListBox> itemResizeOwners
            = new Dictionary<MyListItem, MyListBox>();
        private readonly Dictionary<MyListItem, EventHandler> itemDisposedHandlers
            = new Dictionary<MyListItem, EventHandler>();

        public void AddItem(MyListItem item)
        {
            if(item == null) return;
            DetachItemHandlers(item);
            this.SuspendLayout();
            item.Parent = this;
            item.TabIndex = this.Controls.Count - 1;
            EventHandler mouseEnterHandler = (sender, e) => HoveredItem = item;
            MouseEventHandler mouseWheelHandler = (sender, e) => item.ContextMenuStrip?.Close();
            EventHandler resizeHandler = (sender, e) => ResizeItem(item);
            EventHandler disposedHandler = (sender, e) => DetachItemHandlers(item);
            MyListBox owner = this.Owner;
            item.MouseEnter += mouseEnterHandler;
            this.MouseWheel += mouseWheelHandler;
            if(owner != null) owner.Resize += resizeHandler;
            item.Disposed += disposedHandler;
            itemMouseEnterHandlers[item] = mouseEnterHandler;
            itemMouseWheelHandlers[item] = mouseWheelHandler;
            itemResizeHandlers[item] = resizeHandler;
            itemResizeOwners[item] = owner;
            itemDisposedHandlers[item] = disposedHandler;
            ResizeItem(item);
            this.ResumeLayout();
        }

        private void DetachItemHandlers(MyListItem item)
        {
            if(item == null) return;
            if(itemMouseEnterHandlers.TryGetValue(item, out EventHandler mouseEnterHandler))
            {
                item.MouseEnter -= mouseEnterHandler;
                itemMouseEnterHandlers.Remove(item);
            }
            if(itemMouseWheelHandlers.TryGetValue(item, out MouseEventHandler mouseWheelHandler))
            {
                this.MouseWheel -= mouseWheelHandler;
                itemMouseWheelHandlers.Remove(item);
            }
            if(itemResizeHandlers.TryGetValue(item, out EventHandler resizeHandler))
            {
                itemResizeOwners.TryGetValue(item, out MyListBox owner);
                if(owner != null) owner.Resize -= resizeHandler;
                itemResizeHandlers.Remove(item);
                itemResizeOwners.Remove(item);
            }
            if(itemDisposedHandlers.TryGetValue(item, out EventHandler disposedHandler))
            {
                item.Disposed -= disposedHandler;
                itemDisposedHandlers.Remove(item);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                foreach(MyListItem item in new List<MyListItem>(itemMouseEnterHandlers.Keys))
                    DetachItemHandlers(item);
                itemMouseEnterHandlers.Clear();
                itemMouseWheelHandlers.Clear();
                itemResizeHandlers.Clear();
                itemResizeOwners.Clear();
                itemDisposedHandlers.Clear();
            }
            base.Dispose(disposing);
        }

        private void ResizeItem(MyListItem item)
        {
            if(item == null || item.IsDisposed || Owner == null) return;
            item.Width = Math.Max(0, Owner.ClientSize.Width - item.Margin.Horizontal);
        }

        public void AddItems(MyListItem[] items)
        {
            Array.ForEach(items, item => AddItem(item));
        }

        public void AddItems(List<MyListItem> items)
        {
            items.ForEach(item => AddItem(item));
        }

        public void SetItemIndex(MyListItem item, int newIndex)
        {
            this.Controls.SetChildIndex(item, newIndex);
        }

        public int GetItemIndex(MyListItem item)
        {
            return Controls.GetChildIndex(item);
        }

        public void InsertItem(MyListItem item, int index)
        {
            if(item == null) return;
            this.AddItem(item);
            this.SetItemIndex(item, index);
        }

        public virtual void ClearItems()
        {
            if(this.Controls.Count == 0) return;
            this.SuspendLayout();
            for(int i = this.Controls.Count - 1; i >= 0; i--)
            {
                Control ctr = this.Controls[i];
                this.Controls.Remove(ctr);
                ctr.Dispose();
            }
            this.ResumeLayout();
        }

        public void SortItemByText()
        {
            List<MyListItem> items = new List<MyListItem>();
            foreach(MyListItem item in this.Controls) items.Add(item);
            this.Controls.Clear();
            items.Sort(new TextComparer());
            items.ForEach(item => this.AddItem(item));
        }

        public class TextComparer : IComparer<MyListItem>
        {
            public int Compare(MyListItem x, MyListItem y)
            {
                if(x.Equals(y)) return 0;
                string[] strs = { x.Text, y.Text };
                Array.Sort(strs);
                if(strs[0] == x.Text) return -1;
                else return 1;
            }
        }
    }

    public class MyListItem : Panel
    {
        public MyListItem()
        {
            this.SuspendLayout();
            this.HasImage = true;
            this.DoubleBuffered = true;
            this.TabStop = true;
            this.AccessibleRole = AccessibleRole.ListItem;
            this.Height = 50.DpiZoom();
            this.Margin = new Padding(0);
            this.Font = SystemFonts.IconTitleFont;
            this.ForeColor = Color.FromArgb(55, 65, 81);
            this.BackColor = Color.White;
            this.Controls.AddRange(new Control[] { lblSeparator, flpControls, lblText, picImage });
            this.Resize += (Sender, e) => pnlScrollbar.Height = this.ClientSize.Height;
            flpControls.MouseClick += (sender, e) => this.OnMouseClick(e);
            flpControls.MouseEnter += (sender, e) => this.OnMouseEnter(e);
            flpControls.MouseDown += (sender, e) => this.OnMouseDown(e);
            lblSeparator.SetEnabled(false);
            lblText.SetEnabled(false);
            CenterControl(lblText);
            CenterControl(picImage);
            AddCtr(pnlScrollbar, 0);
            this.ResumeLayout();
        }

        public Image Image
        {
            get => picImage.Image;
            set => picImage.Image = value;
        }
        public new string Text
        {
            get => lblText.Text;
            set
            {
                lblText.Text = value;
                this.AccessibleName = value;
            }
        }
        public new Font Font
        {
            get => lblText.Font;
            set => lblText.Font = value;
        }
        public new Color ForeColor
        {
            get => lblText.ForeColor;
            set => lblText.ForeColor = value;
        }

        private bool hasImage;
        public bool HasImage
        {
            get => hasImage;
            set
            {
                hasImage = value;
                picImage.Visible = value;
                lblText.Left = (value ? 60 : 20).DpiZoom();
            }
        }

        private readonly Label lblText = new Label
        {
            AutoSize = true,
            Name = "Text"
        };
        private readonly PictureBox picImage = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.AutoSize,
            Left = 20.DpiZoom(),
            Enabled = false,
            Name = "Image"
        };
        private readonly FlowLayoutPanel flpControls = new FlowLayoutPanel
        {
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            Anchor = AnchorStyles.Right,
            AutoSize = true,
            Name = "Controls"
        };
        private readonly Label lblSeparator = new Label
        {
            BackColor = Color.FromArgb(229, 233, 239),
            Dock = DockStyle.Bottom,
            Name = "Separator",
            Height = 1
        };//分割线
        private readonly Panel pnlScrollbar = new Panel
        {
            Width = SystemInformation.VerticalScrollBarWidth,
            Enabled = false
        };//预留滚动条宽度

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); OnMouseEnter(null);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(this.Focused)
            {
                Rectangle focusBounds = new Rectangle(1, 1, this.Width - 3, this.Height - 3);
                using(Pen pen = new Pen(Color.FromArgb(0, 138, 217))) e.Graphics.DrawRectangle(pen, focusBounds);
            }
        }

        private void CenterControl(Control ctr)
        {
            void reSize()
            {
                if(ctr.Parent == null) return;
                int top = (this.ClientSize.Height - ctr.Height) / 2;
                ctr.Top = top;
                if(ctr.Parent == flpControls)
                {
                    ctr.Margin = new Padding(0, top, ctr.Margin.Right, top);
                }
            }
            ctr.Parent.Resize += (sender, e) => reSize();
            ctr.Resize += (sender, e) => reSize();
            reSize();
        }

        public void AddCtr(Control ctr)
        {
            AddCtr(ctr, 20.DpiZoom());
        }

        public void AddCtr(Control ctr, int space)
        {
            this.SuspendLayout();
            ctr.Parent = flpControls;
            if(ctr is MyCheckBox) ctr.AccessibleName = this.Text;
            ctr.Margin = new Padding(0, 0, space, 0);
            ctr.MouseEnter += (sender, e) => this.OnMouseEnter(e);
            ctr.MouseDown += (sender, e) => this.OnMouseEnter(e);
            CenterControl(ctr);
            this.ResumeLayout();
        }

        public void AddCtrs(Control[] ctrs)
        {
            Array.ForEach(ctrs, ctr => AddCtr(ctr));
        }

        public void RemoveCtrAt(int index)
        {
            int controlIndex = index + 1;
            if(index >= 0 && controlIndex < flpControls.Controls.Count)
                flpControls.Controls.RemoveAt(controlIndex);
        }

        public int GetCtrIndex(Control ctr)
        {
            return flpControls.Controls.GetChildIndex(ctr, true) - 1;
        }

        public void SetCtrIndex(Control ctr, int newIndex)
        {
            flpControls.Controls.SetChildIndex(ctr, newIndex + 1);
        }
    }
}
