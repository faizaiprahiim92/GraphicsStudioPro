using System;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public enum InteractionMode
    {
        None,
        Moving,
        Resizing,
        Rotating,
        Drawing
    }

    public class TransformManager
    {
        private InteractionMode _mode = InteractionMode.None;
        private PointF _dragStart;
        private SizeF _mouseOffset;
        private ResizeHandle _activeHandle = ResizeHandle.None;

        public InteractionMode Mode => _mode;
        public bool IsBusy => _mode != InteractionMode.None;

        public event EventHandler ModeChanged;
        public event EventHandler TransformChanged;

        public void BeginMove(Shape shape, PointF mousePosition)
        {
            if (shape == null || shape.IsLocked) return;
            _mode = InteractionMode.Moving;
            _dragStart = mousePosition;
            _mouseOffset = new SizeF(
                mousePosition.X - shape.Bounds.X,
                mousePosition.Y - shape.Bounds.Y);
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void BeginResize(Shape shape, ResizeHandle handle, PointF mousePosition)
        {
            if (shape == null || shape.IsLocked) return;
            _mode = InteractionMode.Resizing;
            _activeHandle = handle;
            _dragStart = mousePosition;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void BeginRotate(Shape shape, PointF mousePosition)
        {
            if (shape == null || shape.IsLocked) return;
            _mode = InteractionMode.Rotating;
            _dragStart = mousePosition;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void BeginDraw(PointF mousePosition)
        {
            _mode = InteractionMode.Drawing;
            _dragStart = mousePosition;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyMove(Shape shape, PointF currentMouse)
        {
            if (shape == null || shape.IsLocked) return;
            float newX = currentMouse.X - _mouseOffset.Width;
            float newY = currentMouse.Y - _mouseOffset.Height;
            shape.Bounds = new RectangleF(newX, newY, shape.Bounds.Width, shape.Bounds.Height);
            TransformChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ReflectHorizontal(Shape shape)
        {
            if (shape == null || shape.IsLocked) return;
            shape.ReflectedH = !shape.ReflectedH;
            TransformChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ReflectVertical(Shape shape)
        {
            if (shape == null || shape.IsLocked) return;
            shape.ReflectedV = !shape.ReflectedV;
            TransformChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyShearX(Shape shape, float amount)
        {
            if (shape == null || shape.IsLocked) return;
            shape.ShearX += amount;
            TransformChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyShearY(Shape shape, float amount)
        {
            if (shape == null || shape.IsLocked) return;
            shape.ShearY += amount;
            TransformChanged?.Invoke(this, EventArgs.Empty);
        }

        public void EndInteraction()
        {
            _mode = InteractionMode.None;
            _activeHandle = ResizeHandle.None;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
