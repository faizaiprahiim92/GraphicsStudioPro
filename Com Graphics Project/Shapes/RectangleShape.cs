using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class RectangleShape : Shape
    {
        public PointF Start { get; set; }
        public PointF End { get; set; }

        public RectangleShape(PointF start, PointF end)
        {
            Type = ShapeType.Rectangle;
            Start = start;
            End = end;
            RecalculateBounds();
        }

        public override void Draw(Graphics g)
        {
            using var path = GetPath();
            using var strokePen = new Pen(StrokeColor, StrokeWidth) { DashStyle = StrokeStyle };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ApplyTransform(g);
            if (IsFilled)
            {
                using var fillBrush = new SolidBrush(FillColor);
                g.FillPath(fillBrush, path);
            }
            g.DrawPath(strokePen, path);
            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            using var path = GetPath();
            using var strokePen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            g.DrawPath(strokePen, path);
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            point = TransformPointToLocal(point);
            using var path = GetPath();
            using var pen = new Pen(Color.Black, StrokeWidth + 4);
            return path.IsVisible(point) || path.IsOutlineVisible(point, pen);
        }

        private GraphicsPath GetPath()
        {
            var rect = Bounds;
            var path = new GraphicsPath();
            path.AddRectangle(rect);
            return path;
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
            var clone = new RectangleShape(Start, End);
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
