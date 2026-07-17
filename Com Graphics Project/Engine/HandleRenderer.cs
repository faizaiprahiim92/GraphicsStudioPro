using System.Drawing;
using System.Drawing.Drawing2D;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public class HandleRenderer
    {
        private const float HandleSize = 7f;
        private const float RotationHandleRadius = 6f;
        private const float RotationLineOffset = 26f;
        private const float SelectionBorderWidth = 1.2f;

        private static readonly Color SelectionColor = ThemeManager.Accent;
        private static readonly Color HandleFill = Color.White;
        private static readonly Color RotationLineColor = Color.FromArgb(160, ThemeManager.Accent);

        public void DrawSelection(Graphics g, Shape shape, ResizeHandle hoveredHandle)
        {
            if (shape == null) return;

            GraphicsState state = g.Save();

            using (var matrix = shape.GetTransformMatrix())
            {
                if (matrix != null)
                    g.MultiplyTransform(matrix);
            }

            RectangleF bounds = shape.Bounds;

            using (Pen pen = new Pen(SelectionColor, SelectionBorderWidth))
            {
                g.DrawRectangle(pen, bounds.X - 1, bounds.Y - 1, bounds.Width + 2, bounds.Height + 2);
            }

            DrawHandles(g, bounds, hoveredHandle);

            g.Restore(state);

            DrawRotationHandle(g, shape, hoveredHandle);
        }

        private void DrawHandles(Graphics g, RectangleF bounds, ResizeHandle hoveredHandle)
        {
            PointF[] handles = HitTestManager.GetHandlePositions(bounds);
            ResizeHandle[] ids = {
                ResizeHandle.TopLeft, ResizeHandle.TopRight,
                ResizeHandle.BottomLeft, ResizeHandle.BottomRight,
                ResizeHandle.TopMiddle, ResizeHandle.BottomMiddle,
                ResizeHandle.LeftMiddle, ResizeHandle.RightMiddle
            };

            for (int i = 0; i < handles.Length; i++)
            {
                bool isHovered = ids[i] == hoveredHandle;
                float size = isHovered ? HandleSize + 2f : HandleSize;
                Color fillColor = isHovered ? SelectionColor : HandleFill;
                Color borderColor = isHovered ? Color.White : SelectionColor;

                float hx = handles[i].X - size / 2f;
                float hy = handles[i].Y - size / 2f;

                using (SolidBrush fill = new SolidBrush(fillColor))
                    g.FillRectangle(fill, hx, hy, size, size);
                using (Pen pen = new Pen(borderColor, 1.2f))
                    g.DrawRectangle(pen, hx, hy, size, size);
            }
        }

        private void DrawRotationHandle(Graphics g, Shape shape, ResizeHandle hoveredHandle)
        {
            RectangleF bounds = shape.Bounds;
            float cx = bounds.Left + bounds.Width / 2f;

            PointF handleCenter = new PointF(cx, bounds.Top - RotationLineOffset);
            PointF topCenter = new PointF(cx, bounds.Top);

            using (var matrix = shape.GetTransformMatrix())
            {
                if (matrix != null)
                    matrix.TransformPoints(new PointF[] { topCenter, handleCenter });
            }

            using (Pen linePen = new Pen(RotationLineColor, 1f))
                g.DrawLine(linePen, topCenter.X, topCenter.Y, handleCenter.X, handleCenter.Y);

            bool isHovered = hoveredHandle == ResizeHandle.Rotation;
            float radius = isHovered ? RotationHandleRadius + 2f : RotationHandleRadius;
            Color borderColor = isHovered ? Color.White : SelectionColor;
            Color fillColor = isHovered ? SelectionColor : HandleFill;

            using (SolidBrush fill = new SolidBrush(fillColor))
                g.FillEllipse(fill, handleCenter.X - radius, handleCenter.Y - radius, radius * 2, radius * 2);
            using (Pen pen = new Pen(borderColor, 1.5f))
                g.DrawEllipse(pen, handleCenter.X - radius, handleCenter.Y - radius, radius * 2, radius * 2);
        }

        public Cursor GetCursorForHandle(Shape shape, ResizeHandle handle)
        {
            if (handle == ResizeHandle.Rotation)
                return Cursors.Cross;

            if (shape == null)
                return Cursors.Default;

            return GetCursorForHandleUnrotated(handle);
        }

        private Cursor GetCursorForHandleUnrotated(ResizeHandle handle)
        {
            return handle switch
            {
                ResizeHandle.TopLeft => Cursors.SizeNWSE,
                ResizeHandle.TopRight => Cursors.SizeNESW,
                ResizeHandle.BottomLeft => Cursors.SizeNESW,
                ResizeHandle.BottomRight => Cursors.SizeNWSE,
                ResizeHandle.TopMiddle => Cursors.SizeNS,
                ResizeHandle.BottomMiddle => Cursors.SizeNS,
                ResizeHandle.LeftMiddle => Cursors.SizeWE,
                ResizeHandle.RightMiddle => Cursors.SizeWE,
                _ => Cursors.Default
            };
        }
    }
}
