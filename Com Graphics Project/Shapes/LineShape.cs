using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public class LineShape : Shape
    {
        public PointF Start { get; set; }
        public PointF End { get; set; }

        public LineShape(PointF start, PointF end)
        {
            Type = ShapeType.Line;
            Start = start;
            End = end;
            RecalculateBounds();
        }

        public override void Draw(Graphics g)
        {
            using var strokePen = new Pen(StrokeColor, StrokeWidth) { DashStyle = StrokeStyle };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            ApplyTransform(g);
            g.DrawLine(strokePen, Start, End);
            ResetTransform(g);
        }

        public override void DrawOutline(Graphics g)
        {
            using var strokePen = new Pen(StrokeColor, StrokeWidth);
            ApplyTransform(g);
            g.DrawLine(strokePen, Start, End);
            ResetTransform(g);
        }

        public override bool Contains(PointF point)
        {
            point = TransformPointToLocal(point);
            using var pen = new Pen(Color.Black, StrokeWidth + 6);
            using var path = new GraphicsPath();
            path.AddLine(Start, End);
            return path.IsOutlineVisible(point, pen);
        }

        protected override void RecalculateBounds()
        {
            float x = Math.Min(Start.X, End.X);
            float y = Math.Min(Start.Y, End.Y);
            float w = Math.Abs(End.X - Start.X);
            float h = Math.Abs(End.Y - Start.Y);
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            Bounds = new RectangleF(x, y, w, h);
        }

        public override Shape Clone()
        {
            var clone = new LineShape(Start, End);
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
