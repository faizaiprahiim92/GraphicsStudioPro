using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class StarShape : Shape
    {
        public PointF Start { get; set; }
        public PointF End { get; set; }

        public StarShape(PointF start, PointF end)
        {
            Type = ShapeType.Star;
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
            var r = Bounds;
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float outerRx = r.Width / 2f;
            float outerRy = r.Height / 2f;
            float innerRx = outerRx * 0.4f;
            float innerRy = outerRy * 0.4f;
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double angle = Math.PI / 2 + i * Math.PI / 5;
                float rx = i % 2 == 0 ? outerRx : innerRx;
                float ry = i % 2 == 0 ? outerRy : innerRy;
                pts[i] = new PointF(cx + rx * (float)Math.Cos(angle), cy - ry * (float)Math.Sin(angle));
            }
            return pts;
        }

        protected override void RecalculateBounds()
        {
            float x = Math.Min(Start.X, End.X);
            float y = Math.Min(Start.Y, End.Y);
            float w = Math.Abs(End.X - Start.X);
            float h = Math.Abs(End.Y - Start.Y);
            Bounds = new RectangleF(x, y, w, h);
        }

        public override Shape Clone()
        {
            var clone = new StarShape(Start, End);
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
