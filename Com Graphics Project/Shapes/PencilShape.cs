using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class PencilShape : Shape
    {
        public List<PointF> Points { get; set; } = new List<PointF>();

        public PencilShape() { }

        public PencilShape(List<PointF> points)
        {
            Type = ShapeType.Pencil;
            Points = new List<PointF>(points);
            RecalculateBounds();
        }

        public void AddPoint(PointF point)
        {
            Points.Add(point);
            RecalculateBounds();
        }

        public override void Draw(Graphics g)
        {
            if (Points.Count < 2) return;
            using var strokePen = new Pen(StrokeColor, StrokeWidth) { DashStyle = StrokeStyle, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ApplyTransform(g);
            g.DrawLines(strokePen, Points.ToArray());
            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            if (Points.Count < 2) return;
            using var strokePen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            g.DrawLines(strokePen, Points.ToArray());
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            if (Points.Count < 2) return false;
            point = TransformPointToLocal(point);
            using var pen = new Pen(Color.Black, StrokeWidth + 6);
            using var path = new GraphicsPath();
            path.AddLines(Points.ToArray());
            return path.IsVisible(point) || path.IsOutlineVisible(point, pen);
        }

        protected override void RecalculateBounds()
        {
            if (Points.Count == 0) { Bounds = RectangleF.Empty; return; }
            float minX = Points.Min(p => p.X);
            float minY = Points.Min(p => p.Y);
            float maxX = Points.Max(p => p.X);
            float maxY = Points.Max(p => p.Y);
            Bounds = new RectangleF(minX, minY, maxX - minX, maxY - minY);
        }

        public override Shape Clone()
        {
            var clone = new PencilShape(new List<PointF>(Points));
            clone.Bounds = Bounds;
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
            clone.Type = Type;
            return clone;
        }
    }
}
