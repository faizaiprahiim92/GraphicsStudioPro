using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Com_Graphics_Project.Shapes
{
    public enum ShapeType
    {
        Rectangle,
        Circle,
        Ellipse,
        Triangle,
        Polygon,
        Pentagon,
        Star,
        Arrow,
        Line,
        BezierCurve,
        Pencil,
        RoundedRect,
        Text
    }

    public class Shape
    {
        public Guid Id { get; set; }
        public ShapeType Type { get; set; }
        public RectangleF Bounds { get; set; }
        public Color FillColor { get; set; }
        public Color StrokeColor { get; set; }
        public float StrokeWidth { get; set; }
        public float Rotation { get; set; }
        public float Opacity { get; set; }
        public bool IsSelected { get; set; }
        public bool IsFilled { get; set; }
        public int Sides { get; set; }
        public string Text { get; set; }
        public Font TextFont { get; set; }
        public DashStyle StrokeStyle { get; set; }
        public bool IsVisible { get; set; } = true;
        public bool IsLocked { get; set; }
        public float Scale { get; set; } = 1.0f;
        public float ShearX { get; set; }
        public float ShearY { get; set; }
        public bool ReflectedH { get; set; }
        public bool ReflectedV { get; set; }

        public bool HasTransform =>
            Math.Abs(Rotation) > 0.001f ||
            Math.Abs(ShearX) > 0.001f ||
            Math.Abs(ShearY) > 0.001f ||
            ReflectedH || ReflectedV;

        public Matrix GetTransformMatrix()
        {
            if (!HasTransform) return null;

            float cx = Bounds.X + Bounds.Width / 2f;
            float cy = Bounds.Y + Bounds.Height / 2f;

            var matrix = new Matrix();
            matrix.Translate(cx, cy);
            if (ReflectedV) matrix.Scale(-1, 1);
            if (ReflectedH) matrix.Scale(1, -1);
            if (Math.Abs(ShearX) > 0.001f || Math.Abs(ShearY) > 0.001f) matrix.Shear(ShearX, ShearY);
            if (Math.Abs(Rotation) > 0.001f) matrix.Rotate(Rotation);
            matrix.Translate(-cx, -cy);
            return matrix;
        }

        public RectangleF GetTransformedBounds()
        {
            using var matrix = GetTransformMatrix();
            if (matrix == null) return Bounds;

            PointF[] corners = new PointF[]
            {
                new PointF(Bounds.X, Bounds.Y),
                new PointF(Bounds.X + Bounds.Width, Bounds.Y),
                new PointF(Bounds.X + Bounds.Width, Bounds.Y + Bounds.Height),
                new PointF(Bounds.X, Bounds.Y + Bounds.Height)
            };
            matrix.TransformPoints(corners);

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in corners)
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.X > maxX) maxX = p.X;
                if (p.Y > maxY) maxY = p.Y;
            }
            return new RectangleF(minX, minY, maxX - minX, maxY - minY);
        }

        public Shape()
        {
            Id = Guid.NewGuid();
            FillColor = Color.Transparent;
            StrokeColor = Color.Black;
            StrokeWidth = 1f;
            Opacity = 1.0f;
            IsFilled = false;
            StrokeStyle = DashStyle.Solid;
            Scale = 1.0f;
        }

        public virtual Shape Clone()
        {
            var clone = (Shape)MemberwiseClone();
            clone.Id = Guid.NewGuid();
            if (TextFont != null) clone.TextFont = new Font(TextFont.FontFamily, TextFont.Size, TextFont.Style);
            return clone;
        }

        public virtual void Draw(Graphics g)
        {
        }

        public virtual void DrawOutline(Graphics g)
        {
        }

        public virtual bool Contains(PointF point)
        {
            using var matrix = GetTransformMatrix();
            if (matrix != null)
            {
                matrix.Invert();
                PointF[] pts = new PointF[] { point };
                matrix.TransformPoints(pts);
                point = pts[0];
            }
            return Bounds.Contains(point);
        }

        protected PointF TransformPointToLocal(PointF point)
        {
            using var matrix = GetTransformMatrix();
            if (matrix != null)
            {
                matrix.Invert();
                PointF[] pts = new PointF[] { point };
                matrix.TransformPoints(pts);
                return pts[0];
            }
            return point;
        }

        protected void ApplyTransform(Graphics g)
        {
            using var matrix = GetTransformMatrix();
            if (matrix != null)
                g.MultiplyTransform(matrix);
        }

        protected void ResetTransform(Graphics g)
        {
            if (HasTransform)
                g.ResetTransform();
        }

        protected virtual void RecalculateBounds()
        {
        }
    }
}
