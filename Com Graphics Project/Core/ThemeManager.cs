using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Com_Graphics_Project.Core
{
    public static class ThemeManager
    {
        private static bool _isDarkTheme = true;

        public static bool IsDarkTheme => _isDarkTheme;

        public static event EventHandler ThemeChanged;

        public static Color Background => _isDarkTheme ? ColorTranslator.FromHtml("#1E1E1E") : ColorTranslator.FromHtml("#F5F5F5");
        public static Color Panel => _isDarkTheme ? ColorTranslator.FromHtml("#252526") : ColorTranslator.FromHtml("#FFFFFF");
        public static Color Canvas => _isDarkTheme ? ColorTranslator.FromHtml("#2D2D30") : ColorTranslator.FromHtml("#E8E8E8");
        public static Color Accent => _isDarkTheme ? ColorTranslator.FromHtml("#007ACC") : ColorTranslator.FromHtml("#0078D4");
        public static Color AccentDark => _isDarkTheme ? ColorTranslator.FromHtml("#005A9E") : ColorTranslator.FromHtml("#005A9E");
        public static Color AccentLight => _isDarkTheme ? ColorTranslator.FromHtml("#1A8FE0") : ColorTranslator.FromHtml("#1A8FE0");
        public static Color Text => _isDarkTheme ? Color.White : Color.FromArgb(30, 30, 30);
        public static Color TextSecondary => _isDarkTheme ? ColorTranslator.FromHtml("#CCCCCC") : ColorTranslator.FromHtml("#444444");
        public static Color TextDim => _isDarkTheme ? ColorTranslator.FromHtml("#808080") : ColorTranslator.FromHtml("#888888");
        public static Color TextMuted => _isDarkTheme ? ColorTranslator.FromHtml("#606060") : ColorTranslator.FromHtml("#AAAAAA");
        public static Color Hover => _isDarkTheme ? ColorTranslator.FromHtml("#3E3E42") : ColorTranslator.FromHtml("#E0E0E0");
        public static Color HoverLight => _isDarkTheme ? ColorTranslator.FromHtml("#4A4A4E") : ColorTranslator.FromHtml("#D0D0D0");
        public static Color HoverSubtle => _isDarkTheme ? ColorTranslator.FromHtml("#333337") : ColorTranslator.FromHtml("#EBEBEB");
        public static Color Border => _isDarkTheme ? ColorTranslator.FromHtml("#3C3C3C") : ColorTranslator.FromHtml("#D0D0D0");
        public static Color BorderLight => _isDarkTheme ? ColorTranslator.FromHtml("#444444") : ColorTranslator.FromHtml("#C0C0C0");
        public static Color Separator => _isDarkTheme ? ColorTranslator.FromHtml("#2A2A2E") : ColorTranslator.FromHtml("#E0E0E0");
        public static Color TitleBar => _isDarkTheme ? ColorTranslator.FromHtml("#1A1A1E") : ColorTranslator.FromHtml("#F0F0F0");
        public static Color MenuActive => _isDarkTheme ? ColorTranslator.FromHtml("#3E3E42") : ColorTranslator.FromHtml("#D5D5D5");
        public static Color ButtonActive => _isDarkTheme ? ColorTranslator.FromHtml("#094771") : ColorTranslator.FromHtml("#CCE4F7");
        public static Color InputBg => _isDarkTheme ? ColorTranslator.FromHtml("#333337") : ColorTranslator.FromHtml("#FFFFFF");
        public static Color InputBorder => _isDarkTheme ? ColorTranslator.FromHtml("#3C3C3C") : ColorTranslator.FromHtml("#CCCCCC");
        public static Color ScrollBar => _isDarkTheme ? ColorTranslator.FromHtml("#424242") : ColorTranslator.FromHtml("#C1C1C1");
        public static Color ScrollBarThumb => _isDarkTheme ? ColorTranslator.FromHtml("#686868") : ColorTranslator.FromHtml("#A0A0A0");
        public static Color Success => _isDarkTheme ? ColorTranslator.FromHtml("#4EC9B0") : ColorTranslator.FromHtml("#0E7A0D");
        public static Color Warning => _isDarkTheme ? ColorTranslator.FromHtml("#CCA700") : ColorTranslator.FromHtml("#BF8803");
        public static Color Error => _isDarkTheme ? ColorTranslator.FromHtml("#F14C4C") : ColorTranslator.FromHtml("#CD3131");
        public static Color CanvasShadow => _isDarkTheme ? ColorTranslator.FromHtml("#181818") : ColorTranslator.FromHtml("#B0B0B0");
        public static Color PanelBackground => Panel;
        public static Color CanvasBackground => Background;
        public static Color AccentColor => Accent;
        public static Color RulerBackground => Panel;
        public static Color RulerTextColor => TextDim;
        public static Color RulerTickPen => Hover;
        public static Color ScrollBarBackground => Background;

        public static Font RulerFont { get; } = new Font("Segoe UI", 7f, FontStyle.Regular);
        public static Font FontRegular { get; } = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static Font FontBold { get; } = new Font("Segoe UI", 9f, FontStyle.Bold);
        public static Font FontSmall { get; } = new Font("Segoe UI", 8f, FontStyle.Regular);
        public static Font FontTitle { get; } = new Font("Segoe UI", 11f, FontStyle.Bold);
        public static Font FontMenu { get; } = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static Font FontRibbon { get; } = new Font("Segoe UI", 8f, FontStyle.Regular);
        public static Font FontStatus { get; } = new Font("Segoe UI", 8f, FontStyle.Regular);
        public static Font FontTool { get; } = new Font("Segoe UI", 7.5f, FontStyle.Regular);
        public static Font FontTab { get; } = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        public const int TitleBarHeight = 34;
        public const int MenuHeight = 28;
        public const int RibbonHeight = 80;
        public const int ToolBoxWidth = 64;
        public const int RightPanelWidth = 420;
        public const int StatusBarHeight = 24;
        public const int RulerSize = 20;
        public const int CornerRadius = 4;
        public const int TabHeight = 28;

        public static void SwitchTheme(bool dark)
        {
            if (_isDarkTheme == dark) return;
            _isDarkTheme = dark;
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void ToggleTheme()
        {
            SwitchTheme(!_isDarkTheme);
        }

        public static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath GetRoundedPath(RectangleF rect, int radius)
        {
            return GetRoundedPath(new Rectangle((int)rect.X, (int)rect.Y, (int)rect.Width, (int)rect.Height), radius);
        }

        public static void DrawRoundedRectangle(Graphics g, Rectangle rect, int radius, Color fillColor, Color borderColor, int borderWidth = 1)
        {
            using (GraphicsPath path = GetRoundedPath(rect, radius))
            {
                if (fillColor != Color.Transparent)
                {
                    using (SolidBrush brush = new SolidBrush(fillColor))
                        g.FillPath(brush, path);
                }
                if (borderColor != Color.Transparent && borderWidth > 0)
                {
                    using (Pen pen = new Pen(borderColor, borderWidth))
                        g.DrawPath(pen, path);
                }
            }
        }

        public static void DrawRoundedRectangle(Graphics g, Rectangle rect, int radius, Brush fillBrush, Pen borderPen)
        {
            using (GraphicsPath path = GetRoundedPath(rect, radius))
            {
                if (fillBrush != null)
                    g.FillPath(fillBrush, path);
                if (borderPen != null)
                    g.DrawPath(borderPen, path);
            }
        }

        public static void DrawShadow(Graphics g, Rectangle bounds, int shadowSize = 8)
        {
            for (int i = 1; i <= shadowSize; i++)
            {
                int alpha = (int)(30 * (1.0 - (double)i / shadowSize));
                using (Pen pen = new Pen(Color.FromArgb(alpha, 0, 0, 0), 1))
                {
                    g.DrawRectangle(pen, bounds.X - i, bounds.Y - i, bounds.Width + i * 2 - 1, bounds.Height + i * 2 - 1);
                }
            }
        }

        public static void ApplyTheme(Control control)
        {
            control.BackColor = Background;
            control.ForeColor = Text;
            control.Font = FontRegular;
        }

        public static void DrawDownTriangle(Graphics g, Rectangle rect, Color color)
        {
            int size = 4;
            Point center = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
            Point[] points = new Point[]
            {
                new Point(center.X - size, center.Y - size / 2),
                new Point(center.X + size, center.Y - size / 2),
                new Point(center.X, center.Y + size / 2)
            };
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPolygon(brush, points);
        }

        public static void DrawCloseX(Graphics g, Rectangle rect, Color color, int thickness = 2)
        {
            using (Pen pen = new Pen(color, thickness))
            {
                int pad = 5;
                g.DrawLine(pen, rect.X + pad, rect.Y + pad, rect.Right - pad, rect.Bottom - pad);
                g.DrawLine(pen, rect.Right - pad, rect.Y + pad, rect.X + pad, rect.Bottom - pad);
            }
        }

        public static void DrawMaximizeSquare(Graphics g, Rectangle rect, Color color, int thickness = 1)
        {
            int pad = 5;
            Rectangle r = new Rectangle(rect.X + pad, rect.Y + pad, rect.Width - pad * 2, rect.Height - pad * 2);
            using (Pen pen = new Pen(color, thickness))
                g.DrawRectangle(pen, r);
        }

        public static void DrawMinimizeLine(Graphics g, Rectangle rect, Color color, int thickness = 2)
        {
            int pad = 5;
            int y = rect.Bottom - pad - 2;
            using (Pen pen = new Pen(color, thickness))
                g.DrawLine(pen, rect.X + pad, y, rect.Right - pad, y);
        }

        public static void DrawRestore(Graphics g, Rectangle rect, Color color, int thickness = 1)
        {
            int pad = 6;
            Rectangle r1 = new Rectangle(rect.X + pad + 2, rect.Y + pad, rect.Width - pad * 2 - 2, rect.Height - pad * 2 - 2);
            Rectangle r2 = new Rectangle(rect.X + pad, rect.Y + pad + 2, rect.Width - pad * 2 - 2, rect.Height - pad * 2 - 2);
            using (Pen pen = new Pen(color, thickness))
            {
                g.DrawRectangle(pen, r1);
                g.DrawLine(pen, r1.Left, r1.Top + 3, r1.Left, r1.Top);
                g.DrawLine(pen, r1.Left, r1.Top, r1.Right, r1.Top);
                g.DrawLine(pen, r2.Left, r2.Top, r2.Left, r2.Bottom);
                g.DrawLine(pen, r2.Left, r2.Bottom, r2.Right, r2.Bottom);
                g.DrawLine(pen, r2.Right, r2.Top, r2.Right, r2.Bottom);
            }
        }
    }
}
