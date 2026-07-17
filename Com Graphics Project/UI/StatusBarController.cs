using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.UI
{
    public class StatusBarController : Control
    {
        private string _mousePosition = "X: 0  Y: 0";
        private string _canvasSize = "1920 x 1080";
        private string _zoomLevel = "100%";
        private string _currentTool = "Select";
        private string _selectedObject = "None";
        private string _statusText = "Ready";
        private string _shapeCount = "0 shapes";
        private string _objWidth = "";
        private string _objHeight = "";
        private string _objRotation = "";
        private string _objScale = "";
        private string _fillColor = "";
        private string _borderColor = "";

        public new string MousePosition
        {
            get => _mousePosition;
            set { _mousePosition = value; Invalidate(); }
        }

        public string CanvasSizeText
        {
            get => _canvasSize;
            set { _canvasSize = value; Invalidate(); }
        }

        public string ZoomLevel
        {
            get => _zoomLevel;
            set { _zoomLevel = value; Invalidate(); }
        }

        public string CurrentToolName
        {
            get => _currentTool;
            set { _currentTool = value; Invalidate(); }
        }

        public string SelectedObject
        {
            get => _selectedObject;
            set { _selectedObject = value; Invalidate(); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; Invalidate(); }
        }

        public string ShapeCount
        {
            get => _shapeCount;
            set { _shapeCount = value; Invalidate(); }
        }

        public string ObjectWidth
        {
            get => _objWidth;
            set { _objWidth = value; Invalidate(); }
        }

        public string ObjectHeight
        {
            get => _objHeight;
            set { _objHeight = value; Invalidate(); }
        }

        public string ObjectRotation
        {
            get => _objRotation;
            set { _objRotation = value; Invalidate(); }
        }

        public string ObjectScale
        {
            get => _objScale;
            set { _objScale = value; Invalidate(); }
        }

        public string FillColorText
        {
            get => _fillColor;
            set { _fillColor = value; Invalidate(); }
        }

        public string BorderColorText
        {
            get => _borderColor;
            set { _borderColor = value; Invalidate(); }
        }

        public StatusBarController()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Height = ThemeManager.StatusBarHeight;
            BackColor = ThemeManager.Background;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bg = new SolidBrush(ThemeManager.Background))
                g.FillRectangle(bg, ClientRectangle);

            int x = 10;
            int h = Height;

            x = DrawSection(g, x, _mousePosition, 110);
            x = DrawSeparator(g, x);
            x = DrawSection(g, x, _canvasSize, 100);
            x = DrawSeparator(g, x);
            x = DrawSection(g, x, _zoomLevel, 60);
            x = DrawSeparator(g, x);
            x = DrawSection(g, x, _currentTool, 70);
            x = DrawSeparator(g, x);
            x = DrawSection(g, x, _selectedObject, 80);
            x = DrawSeparator(g, x);
            x = DrawSection(g, x, _shapeCount, 70);

            if (!string.IsNullOrEmpty(_objWidth))
            {
                x = DrawSeparator(g, x);
                x = DrawSection(g, x, _objWidth, 55);
                x = DrawSeparator(g, x);
                x = DrawSection(g, x, _objHeight, 55);
            }
            if (!string.IsNullOrEmpty(_objRotation))
            {
                x = DrawSeparator(g, x);
                x = DrawSection(g, x, _objRotation, 55);
            }
            if (!string.IsNullOrEmpty(_objScale))
            {
                x = DrawSeparator(g, x);
                x = DrawSection(g, x, _objScale, 55);
            }
            if (!string.IsNullOrEmpty(_fillColor))
            {
                x = DrawSeparator(g, x);
                x = DrawColorSection(g, x, _fillColor, 80);
            }
            if (!string.IsNullOrEmpty(_borderColor))
            {
                x = DrawSeparator(g, x);
                x = DrawColorSection(g, x, _borderColor, 80);
            }

            int statusX = Width - 200;
            using (SolidBrush accentBrush = new SolidBrush(ThemeManager.Accent))
            {
                Rectangle statusDot = new Rectangle(statusX - 14, h / 2 - 2, 5, 5);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(statusDot);
                    g.FillPath(accentBrush, path);
                }
            }

            Rectangle statusRect = new Rectangle(statusX - 4, 0, Width - statusX, h);
            TextRenderer.DrawText(g, _statusText, ThemeManager.FontStatus, statusRect,
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            using (Pen topPen = new Pen(ThemeManager.Separator))
                g.DrawLine(topPen, 0, 0, Width, 0);
        }

        private int DrawSection(Graphics g, int x, string text, int minWidth)
        {
            Rectangle rect = new Rectangle(x, 0, minWidth, Height);

            if (rect.Contains(PointToClient(Cursor.Position)))
            {
                using (SolidBrush hoverBrush = new SolidBrush(ThemeManager.HoverSubtle))
                    g.FillRectangle(hoverBrush, rect);
            }

            TextRenderer.DrawText(g, text, ThemeManager.FontStatus, rect,
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            return x + minWidth;
        }

        private int DrawSeparator(Graphics g, int x)
        {
            using (Pen sepPen = new Pen(ThemeManager.Separator))
                g.DrawLine(sepPen, x, 5, x, Height - 5);
            return x + 1;
        }

        private int DrawColorSection(Graphics g, int x, string text, int minWidth)
        {
            Rectangle rect = new Rectangle(x, 0, minWidth, Height);

            if (rect.Contains(PointToClient(Cursor.Position)))
            {
                using (SolidBrush hoverBrush = new SolidBrush(ThemeManager.HoverSubtle))
                    g.FillRectangle(hoverBrush, rect);
            }

            TextRenderer.DrawText(g, text, ThemeManager.FontStatus, new Rectangle(x + 4, 0, minWidth - 8, Height),
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            return x + minWidth;
        }
    }
}
