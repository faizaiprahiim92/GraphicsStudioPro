using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class ArrowShape : Shape
    {
        public PointF Start { get; set; }
        public PointF End { get; set; }

        public ArrowShape(PointF start, PointF end)
        {
            Type = ShapeType.Arrow;
            Start = start;
            End = end;
            RecalculateBounds();
        }

        public override void Draw(Graphics g)
        {
            var pts = GetVertices();
            using var fillBrush = new SolidBrush(FillColor);
            using var strokePen = new Pen(StrokeColor, StrokeWidth) { DashStyle = StrokeStyle };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ApplyTransform(g);
            if (IsFilled)
            {
                g.FillPolygon(fillBrush, pts);
            }
            g.DrawPolygon(strokePen, pts);
            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            var pts = GetVertices();
            using var strokePen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            g.DrawPolygon(strokePen, pts);
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            point = TransformPointToLocal(point);
            var pts = GetVertices();
            using var path = new GraphicsPath();
            path.AddPolygon(pts);
            using var pen = new Pen(Color.Black, StrokeWidth + 4);
            return path.IsVisible(point) || path.IsOutlineVisible(point, pen);
        }

        private PointF[] GetVertices()
        {
            float dx = End.X - Start.X;
            float dy = End.Y - Start.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return new PointF[] { Start, End };

            float ux = dx / len;
            float uy = dy / len;
            float headLen = Math.Min(len * 0.35f, 30f);
            float headWidth = headLen * 0.6f;

            float mx = End.X - ux * headLen;
            float my = End.Y - uy * headLen;

            PointF p1 = new PointF(mx - uy * headWidth, my + ux * headWidth);
            PointF p2 = new PointF(mx + uy * headWidth, my - ux * headWidth);

            return new PointF[] { Start, p1, End, p2 };
        }

        protected override void RecalculateBounds()
        {
            float x = Math.Min(Start.X, End.X);
            float y = Math.Min(Start.Y, End.Y);
            float w = Math.Abs(End.X - Start.X);
            float h = Math.Abs(End.Y - Start.Y);
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            Bounds = new RectangleF(x - 20, y - 20, w + 40, h + 40);
        }

        public override Shape Clone()
        {
            var clone = new ArrowShape(Start, End);
            clone.Bounds = Bounds;
            clone.FillColor = FillColor;
            clone.StrokeColor = StrokeColor;
            clone.StrokeWidth = StrokeWidth;
            clone.Rotation = Rotation;
            clone.Opacity = Opacity;
            clone.IsFilled = IsFilled;
            clone.Scale = Scale;
            clone.ShearX = ShearX;
            clone.ShearY = ShearY;
            clone.ReflectedH = ReflectedH;
            clone.ReflectedV = ReflectedV;
            clone.StrokeStyle = StrokeStyle;
            clone.IsVisible = IsVisible;
            clone.Type = Type;
            return clone;
        }
    }
}
