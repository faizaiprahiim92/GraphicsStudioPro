using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Models;

namespace Com_Graphics_Project.UI
{
    public class ToolBox : Control
    {
        private List<ToolInfo> _tools;
        private int _selectedIndex = 0;
        private int _hoverIndex = -1;
        private ToolTip _tooltip;

        public event EventHandler<ToolType> ToolSelected;

        public ToolType CurrentTool => _tools[_selectedIndex].Type;

        public ToolBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = ThemeManager.ToolBoxWidth;
            BackColor = ThemeManager.Panel;

            _tooltip = new ToolTip { InitialDelay = 400, ReshowDelay = 50 };

            InitializeTools();
        }

        private void InitializeTools()
        {
            _tools = new List<ToolInfo>
            {
                new ToolInfo(ToolType.Select, "Select", "Select (V)", Keys.V),
                new ToolInfo(ToolType.Rectangle, "Rect", "Rectangle (R)", Keys.R),
                new ToolInfo(ToolType.RoundedRect, "Rnd Rect", "Rounded Rectangle", Keys.None),
                new ToolInfo(ToolType.Triangle, "Triangle", "Triangle (T)", Keys.T),
                new ToolInfo(ToolType.Circle, "Circle", "Circle (C)", Keys.C),
                new ToolInfo(ToolType.Polygon, "Polygon", "Polygon (P)", Keys.P),
                new ToolInfo(ToolType.Line, "Line", "Line (L)", Keys.L),
                new ToolInfo(ToolType.BoundaryFill, "B.Fill", "Boundary Fill", Keys.None),
                new ToolInfo(ToolType.FloodFill, "F.Fill", "Flood Fill", Keys.None),
                new ToolInfo(ToolType.ColorPicker, "Picker", "Color Picker (I)", Keys.I),
                new ToolInfo(ToolType.Eraser, "Eraser", "Eraser (X)", Keys.X),
                new ToolInfo(ToolType.Text, "Text", "Text Tool", Keys.None),
            };
        }

        private int GetItemHeight()
        {
            return 54;
        }

        private string GetToolIcon(ToolType type)
        {
            switch (type)
            {
                case ToolType.Select: return "\u25C6";
                case ToolType.Rectangle: return "\u25A1";
                case ToolType.RoundedRect: return "\u25A2";
                case ToolType.Triangle: return "\u25B3";
                case ToolType.Circle: return "\u25CB";
                case ToolType.Polygon: return "\u2B1F";
                case ToolType.Line: return "\u2571";
                case ToolType.BoundaryFill: return "\u25A3";
                case ToolType.FloodFill: return "\u25A3";
                case ToolType.ColorPicker: return "\u25C9";
                case ToolType.Eraser: return "\u2718";
                case ToolType.Text: return "T";
                default: return "?";
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bg = new SolidBrush(ThemeManager.Panel))
                g.FillRectangle(bg, ClientRectangle);

            int itemH = GetItemHeight();

            for (int i = 0; i < _tools.Count; i++)
            {
                int y = i * itemH;
                bool isSelected = i == _selectedIndex;
                bool isHover = i == _hoverIndex;

                if (isSelected)
                {
                    Rectangle hlRect = new Rectangle(4, y + 4, Width - 8, itemH - 8);
                    using (GraphicsPath path = ThemeManager.GetRoundedPath(hlRect, 4))
                    using (SolidBrush brush = new SolidBrush(ThemeManager.Accent))
                        g.FillPath(brush, path);
                }
                else if (isHover)
                {
                    Rectangle hlRect = new Rectangle(4, y + 4, Width - 8, itemH - 8);
                    using (GraphicsPath path = ThemeManager.GetRoundedPath(hlRect, 4))
                    using (SolidBrush brush = new SolidBrush(ThemeManager.HoverSubtle))
                        g.FillPath(brush, path);
                }

                Rectangle iconRect = new Rectangle(0, y + 4, Width, 28);
                string icon = GetToolIcon(_tools[i].Type);

                Color iconColor = isSelected ? Color.White : ThemeManager.TextSecondary;

                using (Font iconFont = new Font("Segoe UI Symbol", 16f))
                {
                    TextRenderer.DrawText(g, icon, iconFont, iconRect, iconColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                Rectangle labelRect = new Rectangle(0, y + itemH - 18, Width, 16);
                Color labelColor = isSelected ? Color.White : ThemeManager.TextMuted;

                using (Font labelFont = new Font("Segoe UI", 8f))
                {
                    TextRenderer.DrawText(g, _tools[i].Name, labelFont, labelRect, labelColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);
                }
            }

            using (Pen sepPen = new Pen(ThemeManager.Separator))
                g.DrawLine(sepPen, Width - 1, 0, Width - 1, Height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int newHover = e.Y / GetItemHeight();
            if (newHover < 0 || newHover >= _tools.Count) newHover = -1;

            if (newHover != _hoverIndex)
            {
                _hoverIndex = newHover;
                if (_hoverIndex >= 0 && _hoverIndex < _tools.Count)
                {
                    _tooltip.SetToolTip(this, _tools[_hoverIndex].Tooltip);
                    Cursor = Cursors.Hand;
                }
                else
                {
                    _tooltip.SetToolTip(this, "");
                    Cursor = Cursors.Default;
                }
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                int index = e.Y / GetItemHeight();
                if (index >= 0 && index < _tools.Count)
                {
                    _selectedIndex = index;
                    ToolSelected?.Invoke(this, _tools[index].Type);
                    Invalidate();
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            _tooltip.SetToolTip(this, "");
            Cursor = Cursors.Default;
            Invalidate();
        }

        public void SelectTool(ToolType type)
        {
            for (int i = 0; i < _tools.Count; i++)
            {
                if (_tools[i].Type == type)
                {
                    _selectedIndex = i;
                    ToolSelected?.Invoke(this, type);
                    Invalidate();
                    return;
                }
            }
        }
    }
}
