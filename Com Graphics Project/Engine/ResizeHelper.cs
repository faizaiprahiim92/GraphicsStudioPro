using System;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public class ResizeHelper
    {
        private RectangleF _originalBounds;
        private ResizeHandle _activeHandle;
        private float _originalRotation;
        private PointF _mouseStart;
        private bool _preserveAspectRatio;
        private bool _fromCenter;

        public void BeginResize(Shape shape, ResizeHandle handle, PointF mousePosition)
        {
            _originalBounds = shape.Bounds;
            _activeHandle = handle;
            _originalRotation = shape.Rotation;
            _mouseStart = mousePosition;
            _preserveAspectRatio = false;
            _fromCenter = false;
        }

        public void BeginResize(Shape shape, ResizeHandle handle, PointF mousePosition, bool preserveAspect, bool fromCenter)
        {
            _originalBounds = shape.Bounds;
            _activeHandle = handle;
            _originalRotation = shape.Rotation;
            _mouseStart = mousePosition;
            _preserveAspectRatio = preserveAspect;
            _fromCenter = fromCenter;
        }

        public RectangleF CalculateResize(PointF currentMouse, Keys modifiers)
        {
            bool shift = modifiers.HasFlag(Keys.Shift);
            bool ctrl = modifiers.HasFlag(Keys.Control);
            bool preserve = _preserveAspectRatio || shift;
            bool center = _fromCenter || ctrl;

            float dx = currentMouse.X - _mouseStart.X;
            float dy = currentMouse.Y - _mouseStart.Y;

            float x1 = _originalBounds.Left;
            float y1 = _originalBounds.Top;
            float x2 = _originalBounds.Right;
            float y2 = _originalBounds.Bottom;
            float ow = _originalBounds.Width;
            float oh = _originalBounds.Height;

            switch (_activeHandle)
            {
                case ResizeHandle.TopLeft:
                    x1 += dx; y1 += dy;
                    break;
                case ResizeHandle.TopRight:
                    x2 += dx; y1 += dy;
                    break;
                case ResizeHandle.BottomLeft:
                    x1 += dx; y2 += dy;
                    break;
                case ResizeHandle.BottomRight:
                    x2 += dx; y2 += dy;
                    break;
                case ResizeHandle.TopMiddle:
                    y1 += dy;
                    break;
                case ResizeHandle.BottomMiddle:
                    y2 += dy;
                    break;
                case ResizeHandle.LeftMiddle:
                    x1 += dx;
                    break;
                case ResizeHandle.RightMiddle:
                    x2 += dx;
                    break;
            }

            float newW = Math.Abs(x2 - x1);
            float newH = Math.Abs(y2 - y1);

            if (newW < 5) newW = 5;
            if (newH < 5) newH = 5;

            if (preserve && ow > 0 && oh > 0)
            {
                float aspect = ow / oh;
                if (IsVerticalHandle(_activeHandle))
                    newW = newH * aspect;
                else if (IsHorizontalHandle(_activeHandle))
                    newH = newW / aspect;
                else
                {
                    if (newW / newH > aspect)
                        newH = newW / aspect;
                    else
                        newW = newH * aspect;
                }
            }

            float newX, newY;
            if (center)
            {
                float cx = _originalBounds.Left + ow / 2f;
                float cy = _originalBounds.Top + oh / 2f;
                newX = cx - newW / 2f;
                newY = cy - newH / 2f;
            }
            else
            {
                newX = Math.Min(x1, x2);
                newY = Math.Min(y1, y2);

                if (IsLeftHandle(_activeHandle))
                    newX = x2 - newW;
                else if (IsRightHandle(_activeHandle))
                    newX = x1;

                if (IsTopHandle(_activeHandle))
                    newY = y2 - newH;
                else if (IsBottomHandle(_activeHandle))
                    newY = y1;
            }

            return new RectangleF(newX, newY, newW, newH);
        }

        public void ApplyResize(Shape shape, RectangleF newBounds)
        {
            shape.Bounds = newBounds;
        }

        public Cursor GetCursorForHandle(ResizeHandle handle, float shapeRotation)
        {
            float angle = shapeRotation % 360f;
            if (angle < 0) angle += 360f;

            if (Math.Abs(angle) < 1f || Math.Abs(angle - 180f) < 1f || Math.Abs(angle - 360f) < 1f)
                return GetStandardCursor(handle);

            if (Math.Abs(angle - 90f) < 1f || Math.Abs(angle - 270f) < 1f)
            {
                return handle switch
                {
                    ResizeHandle.TopLeft => Cursors.SizeNESW,
                    ResizeHandle.TopRight => Cursors.SizeNWSE,
                    ResizeHandle.BottomLeft => Cursors.SizeNWSE,
                    ResizeHandle.BottomRight => Cursors.SizeNESW,
                    ResizeHandle.TopMiddle => Cursors.SizeWE,
                    ResizeHandle.BottomMiddle => Cursors.SizeWE,
                    ResizeHandle.LeftMiddle => Cursors.SizeNS,
                    ResizeHandle.RightMiddle => Cursors.SizeNS,
                    _ => Cursors.Default
                };
            }

            return GetStandardCursor(handle);
        }

        private Cursor GetStandardCursor(ResizeHandle handle)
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

        private bool IsVerticalHandle(ResizeHandle h) =>
            h == ResizeHandle.TopMiddle || h == ResizeHandle.BottomMiddle;

        private bool IsHorizontalHandle(ResizeHandle h) =>
            h == ResizeHandle.LeftMiddle || h == ResizeHandle.RightMiddle;

        private bool IsLeftHandle(ResizeHandle h) =>
            h == ResizeHandle.TopLeft || h == ResizeHandle.BottomLeft || h == ResizeHandle.LeftMiddle;

        private bool IsRightHandle(ResizeHandle h) =>
            h == ResizeHandle.TopRight || h == ResizeHandle.BottomRight || h == ResizeHandle.RightMiddle;

        private bool IsTopHandle(ResizeHandle h) =>
            h == ResizeHandle.TopLeft || h == ResizeHandle.TopRight || h == ResizeHandle.TopMiddle;

        private bool IsBottomHandle(ResizeHandle h) =>
            h == ResizeHandle.BottomLeft || h == ResizeHandle.BottomRight || h == ResizeHandle.BottomMiddle;
    }
}
