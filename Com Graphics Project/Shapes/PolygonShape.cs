using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class PolygonShape : Shape
    {
        public List<PointF> Vertices { get; set; } = new List<PointF>();
        public bool IsClosed { get; set; }

        public PolygonShape() { }

        public PolygonShape(List<PointF> vertices, bool closed)
        {
            Type = ShapeType.Polygon;
            Vertices = new List<PointF>(vertices);
            IsClosed = closed;
            RecalculateBounds();
        }

        public void AddVertex(PointF point)
        {
            Vertices.Add(point);
            RecalculateBounds();
        }

        public override void Draw(Graphics g)
        {
            if (Vertices.Count < 2) return;
            using var fillBrush = new SolidBrush(FillColor);
            using var strokePen = new Pen(StrokeColor, StrokeWidth) { DashStyle = StrokeStyle };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ApplyTransform(g);

            if (IsClosed && Vertices.Count >= 3)
            {
                using var path = new GraphicsPath();
                path.AddPolygon(Vertices.ToArray());
                if (IsFilled)
                {
                    g.FillPath(fillBrush, path);
                }
                g.DrawPath(strokePen, path);
            }
            else
            {
                g.DrawLines(strokePen, Vertices.ToArray());
            }
            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            if (Vertices.Count < 2) return;
            using var strokePen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            if (IsClosed && Vertices.Count >= 3)
            {
                g.DrawPolygon(strokePen, Vertices.ToArray());
            }
            else
            {
                g.DrawLines(strokePen, Vertices.ToArray());
            }
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            if (Vertices.Count < 2) return false;
            point = TransformPointToLocal(point);
            using var pen = new Pen(Color.Black, StrokeWidth + 6);
            using var path = new GraphicsPath();
            if (IsClosed && Vertices.Count >= 3)
                path.AddPolygon(Vertices.ToArray());
            else
                path.AddLines(Vertices.ToArray());
            return path.IsVisible(point) || path.IsOutlineVisible(point, pen);
        }

        protected override void RecalculateBounds()
        {
            if (Vertices.Count == 0) { Bounds = RectangleF.Empty; return; }
            float minX = Vertices.Min(v => v.X);
            float minY = Vertices.Min(v => v.Y);
            float maxX = Vertices.Max(v => v.X);
            float maxY = Vertices.Max(v => v.Y);
            Bounds = new RectangleF(minX, minY, maxX - minX, maxY - minY);
        }

        public override Shape Clone()
        {
            var clone = new PolygonShape(new List<PointF>(Vertices), IsClosed);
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
