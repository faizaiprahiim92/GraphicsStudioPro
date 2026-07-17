using System.Drawing;
using System.Drawing.Drawing2D;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public enum ResizeHandle
    {
        None,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        TopMiddle,
        BottomMiddle,
        LeftMiddle,
        RightMiddle,
        Rotation
    }

    public class HitTestManager
    {
        private const float HandleTolerance = 7f;
        private const float RotationHandleRadius = 10f;
        private const float RotationHandleOffset = 26f;

        public ResizeHandle GetHandleAt(Shape shape, PointF canvasPoint)
        {
            if (shape == null) return ResizeHandle.None;

            PointF[] handles = GetHandlePositions(shape.Bounds);
            ResizeHandle[] ids = {
                ResizeHandle.TopLeft, ResizeHandle.TopRight,
                ResizeHandle.BottomLeft, ResizeHandle.BottomRight,
                ResizeHandle.TopMiddle, ResizeHandle.BottomMiddle,
                ResizeHandle.LeftMiddle, ResizeHandle.RightMiddle
            };

            PointF rotHandleCenter = new PointF(
                shape.Bounds.Left + shape.Bounds.Width / 2f,
                shape.Bounds.Top - RotationHandleOffset);

            using (var matrix = shape.GetTransformMatrix())
            {
                if (matrix != null)
                {
                    matrix.TransformPoints(handles);
                    matrix.TransformPoints(new PointF[] { rotHandleCenter });
                }
            }

            for (int i = 0; i < handles.Length; i++)
            {
                float dx = canvasPoint.X - handles[i].X;
                float dy = canvasPoint.Y - handles[i].Y;
                if (dx * dx + dy * dy < HandleTolerance * HandleTolerance)
                    return ids[i];
            }

            float rdx = canvasPoint.X - rotHandleCenter.X;
            float rdy = canvasPoint.Y - rotHandleCenter.Y;
            if (rdx * rdx + rdy * rdy < (HandleTolerance + 4f) * (HandleTolerance + 4f))
                return ResizeHandle.Rotation;

            return ResizeHandle.None;
        }

        public ResizeHandle GetHandleAtFromShape(Shape shape, PointF canvasPoint)
        {
            return GetHandleAt(shape, canvasPoint);
        }

        public Shape GetShapeAt(ShapeManager shapeManager, PointF canvasPoint)
        {
            for (int i = shapeManager.Shapes.Count - 1; i >= 0; i--)
            {
                var shape = shapeManager.Shapes[i];
                if (!shape.IsVisible) continue;
                if (shape.Contains(canvasPoint))
                    return shape;
            }
            return null;
        }

        public static PointF[] GetHandlePositions(RectangleF bounds)
        {
            return new PointF[]
            {
                new PointF(bounds.Left, bounds.Top),
                new PointF(bounds.Right, bounds.Top),
                new PointF(bounds.Left, bounds.Bottom),
                new PointF(bounds.Right, bounds.Bottom),
                new PointF(bounds.Left + bounds.Width / 2f, bounds.Top),
                new PointF(bounds.Left + bounds.Width / 2f, bounds.Bottom),
                new PointF(bounds.Left, bounds.Top + bounds.Height / 2f),
                new PointF(bounds.Right, bounds.Top + bounds.Height / 2f)
            };
        }

        public static PointF GetRotationHandleCenter(Shape shape)
        {
            PointF rotHandleCenter = new PointF(
                shape.Bounds.Left + shape.Bounds.Width / 2f,
                shape.Bounds.Top - RotationHandleOffset);

            using (var matrix = shape.GetTransformMatrix())
            {
                if (matrix != null)
                    matrix.TransformPoints(new PointF[] { rotHandleCenter });
            }

            return rotHandleCenter;
        }
    }
}
