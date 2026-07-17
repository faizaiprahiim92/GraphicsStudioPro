using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.Utilities
{
    public static class DrawingHelper
    {
        public static void DrawIcon(Graphics g, string icon, Rectangle rect, Color color, Font font = null)
        {
            if (font == null)
                font = new Font("Segoe UI", 13f, FontStyle.Regular);

            TextRenderer.DrawText(g, icon, font, rect, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        public static void DrawCheckerboard(Graphics g, Rectangle rect, int cellSize = 8)
        {
            using (SolidBrush light = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(20, 255, 255, 255)))
            {
                for (int x = rect.X; x < rect.Right; x += cellSize)
                {
                    for (int y = rect.Y; y < rect.Bottom; y += cellSize)
                    {
                        bool isLight = ((x - rect.X) / cellSize + (y - rect.Y) / cellSize) % 2 == 0;
                        g.FillRectangle(isLight ? light : dark, x, y, cellSize, cellSize);
                    }
                }
            }
        }

        public static void DrawShadow(Graphics g, Rectangle rect, int shadowSize = 6)
        {
            for (int i = 0; i < shadowSize; i++)
            {
                int alpha = 40 - (i * 40 / shadowSize);
                using (Pen pen = new Pen(Color.FromArgb(alpha, Color.Black), 1))
                {
                    Rectangle r = new Rectangle(rect.X - i, rect.Y - i, rect.Width + i * 2, rect.Height + i * 2);
                    g.DrawRectangle(pen, r);
                }
            }
        }

        public static void DrawSelectionHandles(Graphics g, RectangleF bounds, float handleSize = 6f)
        {
            Color handleColor = ThemeManager.Accent;

            using (Pen pen = new Pen(handleColor, 1.2f))
            {
                g.DrawRectangle(pen, bounds.X - 1, bounds.Y - 1, bounds.Width + 2, bounds.Height + 2);
            }

            PointF[] handles = new PointF[]
            {
                new PointF(bounds.Left, bounds.Top),
                new PointF(bounds.Right, bounds.Top),
                new PointF(bounds.Left, bounds.Bottom),
                new PointF(bounds.Right, bounds.Bottom),
                new PointF(bounds.Left + bounds.Width / 2, bounds.Top),
                new PointF(bounds.Left + bounds.Width / 2, bounds.Bottom),
                new PointF(bounds.Left, bounds.Top + bounds.Height / 2),
                new PointF(bounds.Right, bounds.Top + bounds.Height / 2)
            };

            foreach (PointF h in handles)
            {
                RectangleF hr = new RectangleF(h.X - handleSize / 2, h.Y - handleSize / 2, handleSize, handleSize);
                using (SolidBrush brush = new SolidBrush(Color.White))
                    g.FillRectangle(brush, hr);
                using (Pen pen = new Pen(handleColor, 1.2f))
                    g.DrawRectangle(pen, hr.X, hr.Y, hr.Width, hr.Height);
            }
        }

        public static void DrawRotationHandle(Graphics g, RectangleF bounds, float handleSize = 8f)
        {
            float centerX = bounds.Left + bounds.Width / 2f;
            float topY = bounds.Top - 1f;
            float handleY = topY - 24f;

            using (Pen linePen = new Pen(Color.FromArgb(160, ThemeManager.Accent), 1f))
            {
                g.DrawLine(linePen, centerX, topY, centerX, handleY);
            }

            RectangleF circleRect = new RectangleF(
                centerX - handleSize / 2f,
                handleY - handleSize / 2f,
                handleSize,
                handleSize);

            using (SolidBrush fill = new SolidBrush(Color.White))
                g.FillEllipse(fill, circleRect);
            using (Pen pen = new Pen(ThemeManager.Accent, 1.5f))
                g.DrawEllipse(pen, circleRect);
        }

        public static void DrawRulerHorizontal(Graphics g, Rectangle rect, float offsetX, float scale, int step = 50)
        {
            using (SolidBrush bgBrush = new SolidBrush(ThemeManager.Panel))
                g.FillRectangle(bgBrush, rect);

            using (Font font = new Font("Segoe UI", 7f))
            using (Pen tickPen = new Pen(ThemeManager.TextDim, 1))
            using (Pen majorPen = new Pen(ThemeManager.Text, 1))
            using (SolidBrush textBrush = new SolidBrush(ThemeManager.TextDim))
            {
                float startVal = -offsetX / scale;
                float endVal = startVal + rect.Width / scale;

                int startTick = (int)Math.Floor(startVal / step) * step;

                for (float v = startTick; v <= endVal; v += step)
                {
                    float screenX = rect.X + (v + offsetX / scale) * scale;
                    if (screenX < rect.X || screenX > rect.Right) continue;

                    bool isMajor = (int)v % (step * 2) == 0;
                    int tickH = isMajor ? 10 : 5;

                    g.DrawLine(isMajor ? majorPen : tickPen, screenX, rect.Bottom - tickH, screenX, rect.Bottom);

                    if (isMajor && v != 0)
                    {
                        string label = Math.Abs(v) >= 1000 ? (v / 1000).ToString("0.#") + "k" : ((int)v).ToString();
                        SizeF sz = g.MeasureString(label, font);
                        g.DrawString(label, font, textBrush, screenX - sz.Width / 2, rect.Bottom - 10 - sz.Height);
                    }
                }
            }

            using (Pen borderPen = new Pen(ThemeManager.Separator))
                g.DrawLine(borderPen, rect.X, rect.Bottom - 1, rect.Right, rect.Bottom - 1);
        }

        public static void DrawRulerVertical(Graphics g, Rectangle rect, float offsetY, float scale, int step = 50)
        {
            using (SolidBrush bgBrush = new SolidBrush(ThemeManager.Panel))
                g.FillRectangle(bgBrush, rect);

            using (Font font = new Font("Segoe UI", 7f))
            using (Pen tickPen = new Pen(ThemeManager.TextDim, 1))
            using (Pen majorPen = new Pen(ThemeManager.Text, 1))
            using (SolidBrush textBrush = new SolidBrush(ThemeManager.TextDim))
            {
                float startVal = -offsetY / scale;
                float endVal = startVal + rect.Height / scale;

                int startTick = (int)Math.Floor(startVal / step) * step;

                for (float v = startTick; v <= endVal; v += step)
                {
                    float screenY = rect.Y + (v + offsetY / scale) * scale;
                    if (screenY < rect.Y || screenY > rect.Bottom) continue;

                    bool isMajor = (int)v % (step * 2) == 0;
                    int tickW = isMajor ? 10 : 5;

                    g.DrawLine(isMajor ? majorPen : tickPen, rect.Right - tickW, screenY, rect.Right, screenY);

                    if (isMajor && v != 0)
                    {
                        string label = Math.Abs(v) >= 1000 ? (v / 1000).ToString("0.#") + "k" : ((int)v).ToString();
                        SizeF sz = g.MeasureString(label, font);
                        GraphicsState state = g.Save();
                        g.TranslateTransform(rect.Right - 10 - sz.Height, screenY + sz.Width / 2);
                        g.RotateTransform(-90);
                        g.DrawString(label, font, textBrush, 0, 0);
                        g.Restore(state);
                    }
                }
            }

            using (Pen borderPen = new Pen(ThemeManager.Separator))
                g.DrawLine(borderPen, rect.Right - 1, rect.Y, rect.Right - 1, rect.Bottom);
        }
    }
}
