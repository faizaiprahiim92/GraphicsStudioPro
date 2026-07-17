using System;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public class PropertyManager
    {
        private Shape _selectedShape;

        public float X { get; private set; }
        public float Y { get; private set; }
        public float Width { get; private set; }
        public float Height { get; private set; }
        public float Rotation { get; private set; }
        public float Scale { get; private set; }
        public float Opacity { get; private set; }
        public Color FillColor { get; private set; }
        public Color StrokeColor { get; private set; }
        public float StrokeWidth { get; private set; }

        public event EventHandler PropertiesChanged;

        public PropertyManager()
        {
            Scale = 1.0f;
            Opacity = 1.0f;
        }

        public void SelectShape(Shape shape)
        {
            _selectedShape = shape;
            if (shape != null)
            {
                X = shape.Bounds.X;
                Y = shape.Bounds.Y;
                Width = shape.Bounds.Width;
                Height = shape.Bounds.Height;
                Rotation = shape.Rotation;
                Opacity = shape.Opacity;
                FillColor = shape.FillColor;
                StrokeColor = shape.StrokeColor;
                StrokeWidth = shape.StrokeWidth;
            }
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetX(float x)
        {
            X = x;
            if (_selectedShape != null)
            {
                var b = _selectedShape.Bounds;
                _selectedShape.Bounds = new RectangleF(x, b.Y, b.Width, b.Height);
            }
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetY(float y)
        {
            Y = y;
            if (_selectedShape != null)
            {
                var b = _selectedShape.Bounds;
                _selectedShape.Bounds = new RectangleF(b.X, y, b.Width, b.Height);
            }
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetWidth(float w)
        {
            Width = Math.Max(1, w);
            if (_selectedShape != null)
            {
                var b = _selectedShape.Bounds;
                _selectedShape.Bounds = new RectangleF(b.X, b.Y, Width, b.Height);
            }
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetHeight(float h)
        {
            Height = Math.Max(1, h);
            if (_selectedShape != null)
            {
                var b = _selectedShape.Bounds;
                _selectedShape.Bounds = new RectangleF(b.X, b.Y, b.Width, Height);
            }
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetRotation(float rotation)
        {
            Rotation = rotation;
            if (_selectedShape != null)
                _selectedShape.Rotation = rotation;
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetScale(float scale)
        {
            Scale = Math.Max(0.1f, scale);
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetOpacity(float opacity)
        {
            Opacity = Math.Max(0, Math.Min(1, opacity));
            if (_selectedShape != null)
                _selectedShape.Opacity = Opacity;
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetFillColor(Color color)
        {
            FillColor = color;
            if (_selectedShape != null)
                _selectedShape.FillColor = color;
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetStrokeColor(Color color)
        {
            StrokeColor = color;
            if (_selectedShape != null)
                _selectedShape.StrokeColor = color;
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetStrokeWidth(float width)
        {
            StrokeWidth = Math.Max(0, width);
            if (_selectedShape != null)
                _selectedShape.StrokeWidth = StrokeWidth;
            PropertiesChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
