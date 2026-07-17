using System;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public class RotationHelper
    {
        private float _startAngle;
        private float _originalRotation;
        private PointF _center;
        private bool _isRotating;

        public bool IsRotating => _isRotating;

        public void BeginRotate(Shape shape, PointF mousePosition)
        {
            _center = new PointF(
                shape.Bounds.Left + shape.Bounds.Width / 2f,
                shape.Bounds.Top + shape.Bounds.Height / 2f);
            _startAngle = GetAngle(mousePosition);
            _originalRotation = shape.Rotation;
            _isRotating = true;
        }

        public float CalculateRotation(PointF currentMouse, bool snapTo45 = false)
        {
            if (!_isRotating) return 0f;
            float currentAngle = GetAngle(currentMouse);
            float delta = currentAngle - _startAngle;
            float rotation = _originalRotation + delta;

            if (snapTo45)
            {
                rotation = (float)Math.Round(rotation / 45f) * 45f;
            }

            rotation = rotation % 360f;
            if (rotation < 0) rotation += 360f;
            return rotation;
        }

        public void ApplyRotation(Shape shape, float newRotation)
        {
            shape.Rotation = newRotation;
        }

        public void EndRotate()
        {
            _isRotating = false;
        }

        public float GetAngleToHandle(PointF handleCenter, PointF shapeCenter)
        {
            return (float)Math.Atan2(handleCenter.Y - shapeCenter.Y, handleCenter.X - shapeCenter.X) * 180f / (float)Math.PI;
        }

        private float GetAngle(PointF point)
        {
            return (float)Math.Atan2(point.Y - _center.Y, point.X - _center.X) * 180f / (float)Math.PI;
        }
    }
}
