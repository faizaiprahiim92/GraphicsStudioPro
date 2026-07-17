using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.Shapes
{
    public class TextShape : Shape
    {
        public string Content { get; set; }
        public string FontFamily { get; set; }
        public float FontSize { get; set; }
        public FontStyle FontStyle { get; set; }
        public Color TextColor { get; set; }
        public StringAlignment Alignment { get; set; }

        public TextShape(PointF position, string text)
        {
            Type = ShapeType.Text;
            Content = text ?? "Text";
            FontFamily = "Segoe UI";
            FontSize = 14f;
            FontStyle = FontStyle.Regular;
            TextColor = Color.Black;
            Alignment = StringAlignment.Near;

            var font = CreateFont();
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
            {
                var size = g.MeasureString(Content, font);
                Bounds = new RectangleF(position.X, position.Y, Math.Max(size.Width + 10, 50), Math.Max(size.Height + 4, 24));
            }
            font.Dispose();
        }

        public TextShape(PointF position, string text, string fontFamily, float fontSize, FontStyle fontStyle, Color textColor)
        {
            Type = ShapeType.Text;
            Content = text ?? "Text";
            FontFamily = fontFamily ?? "Segoe UI";
            FontSize = fontSize > 0 ? fontSize : 14f;
            FontStyle = fontStyle;
            TextColor = textColor;
            Alignment = StringAlignment.Near;

            var font = CreateFont();
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
            {
                var size = g.MeasureString(Content, font);
                Bounds = new RectangleF(position.X, position.Y, Math.Max(size.Width + 10, 50), Math.Max(size.Height + 4, 24));
            }
            font.Dispose();
        }

        private Font CreateFont()
        {
            return new Font(FontFamily, FontSize, FontStyle);
        }

        public override void Draw(Graphics g)
        {
            if (string.IsNullOrEmpty(Content) || Bounds.Width <= 0 || Bounds.Height <= 0) return;

            ApplyTransform(g);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using var font = CreateFont();
            using var brush = new SolidBrush(TextColor);

            var fmt = new StringFormat { Alignment = Alignment, LineAlignment = StringAlignment.Near };
            fmt.Trimming = StringTrimming.Word;

            var prevClip = g.Clip;
            g.SetClip(Bounds);
            g.DrawString(Content, font, brush, Bounds, fmt);
            g.Clip = prevClip;

            if (IsSelected)
            {
                using var selPen = new Pen(ThemeManager.Accent, 1f) { DashStyle = DashStyle.Dash };
                g.DrawRectangle(selPen, Bounds.X - 1, Bounds.Y - 1, Bounds.Width + 2, Bounds.Height + 2);
            }

            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
            using var pen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            g.DrawRectangle(pen, Bounds);
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            point = TransformPointToLocal(point);
            return Bounds.Contains(point);
        }

        public void RecalculateBoundsFromContent()
        {
            var font = CreateFont();
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
            {
                var size = g.MeasureString(Content, font);
                var pos = new PointF(Bounds.X, Bounds.Y);
                Bounds = new RectangleF(pos.X, pos.Y, Math.Max(size.Width + 10, 50), Math.Max(size.Height + 4, 24));
            }
            font.Dispose();
        }

        public override Shape Clone()
        {
            var clone = new TextShape(new PointF(Bounds.X, Bounds.Y), Content, FontFamily, FontSize, FontStyle, TextColor);
            clone.Bounds = new RectangleF(Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height);
            clone.Alignment = Alignment;
            clone.FillColor = FillColor;
            clone.StrokeColor = StrokeColor;
            clone.StrokeWidth = StrokeWidth;
            clone.Rotation = Rotation;
            clone.Opacity = Opacity;
            clone.Scale = Scale;
            clone.ShearX = ShearX;
            clone.ShearY = ShearY;
            clone.ReflectedH = ReflectedH;
            clone.ReflectedV = ReflectedV;
            clone.StrokeStyle = StrokeStyle;
            clone.IsVisible = IsVisible;
            clone.IsFilled = IsFilled;
            return clone;
        }
    }
}
