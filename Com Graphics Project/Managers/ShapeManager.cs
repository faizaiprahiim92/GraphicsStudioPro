using System;
using System.Collections.Generic;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public class ShapeManager
    {
        private List<Shape> _shapes = new List<Shape>();
        private List<Shape> _selectedShapes = new List<Shape>();

        public IReadOnlyList<Shape> Shapes => _shapes.AsReadOnly();
        public IReadOnlyList<Shape> SelectedShapes => _selectedShapes.AsReadOnly();
        public int Count => _shapes.Count;

        public event EventHandler ShapeAdded;
        public event EventHandler ShapeRemoved;
        public event EventHandler SelectionChanged;

        public void AddShape(Shape shape)
        {
            _shapes.Add(shape);
            ShapeAdded?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveShape(Shape shape)
        {
            _shapes.Remove(shape);
            _selectedShapes.Remove(shape);
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveSelectedShapes()
        {
            if (_selectedShapes.Count == 0) return;
            foreach (var shape in _selectedShapes)
                _shapes.Remove(shape);
            _selectedShapes.Clear();
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
        }

        public void SelectShape(Shape shape)
        {
            foreach (var s in _shapes) s.IsSelected = false;
            _selectedShapes.Clear();
            if (shape != null)
            {
                shape.IsSelected = true;
                _selectedShapes.Add(shape);
            }
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SelectShapesInRect(RectangleF rect)
        {
            foreach (var s in _shapes) s.IsSelected = false;
            _selectedShapes.Clear();
            foreach (var shape in _shapes)
            {
                if (rect.IntersectsWith(shape.Bounds))
                {
                    shape.IsSelected = true;
                    _selectedShapes.Add(shape);
                }
            }
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DeselectAll()
        {
            foreach (var s in _shapes) s.IsSelected = false;
            _selectedShapes.Clear();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public Shape GetShapeAt(PointF point)
        {
            for (int i = _shapes.Count - 1; i >= 0; i--)
            {
                if (_shapes[i].Contains(point))
                    return _shapes[i];
            }
            return null;
        }

        public int GetShapeIndex(Shape shape)
        {
            return _shapes.IndexOf(shape);
        }

        public void BringToFront(Shape shape)
        {
            if (shape == null) return;
            _shapes.Remove(shape);
            _shapes.Add(shape);
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
            ShapeAdded?.Invoke(this, EventArgs.Empty);
        }

        public void SendToBack(Shape shape)
        {
            if (shape == null) return;
            _shapes.Remove(shape);
            _shapes.Insert(0, shape);
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
            ShapeAdded?.Invoke(this, EventArgs.Empty);
        }

        public void MoveShapeUp(Shape shape)
        {
            int idx = _shapes.IndexOf(shape);
            if (idx < 0 || idx >= _shapes.Count - 1) return;
            _shapes.RemoveAt(idx);
            _shapes.Insert(idx + 1, shape);
        }

        public void MoveShapeDown(Shape shape)
        {
            int idx = _shapes.IndexOf(shape);
            if (idx <= 0) return;
            _shapes.RemoveAt(idx);
            _shapes.Insert(idx - 1, shape);
        }

        public Shape FindShapeById(Guid id)
        {
            foreach (var s in _shapes)
            {
                if (s.Id == id) return s;
            }
            return null;
        }

        public void Clear()
        {
            _shapes.Clear();
            _selectedShapes.Clear();
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
        }

        public void NotifySelectionChanged()
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DrawAll(Graphics g)
        {
            foreach (var shape in _shapes)
                shape.Draw(g);
        }

        public List<Shape> GetAllShapes()
        {
            return new List<Shape>(_shapes);
        }

        public void SetShapes(List<Shape> shapes)
        {
            _shapes = shapes;
            _selectedShapes.Clear();
            ShapeRemoved?.Invoke(this, EventArgs.Empty);
        }
    }
}
