using System;
using System.Collections.Generic;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public class SelectionManager
    {
        private Shape _selectedShape;
        private List<Shape> _selectedShapes = new List<Shape>();

        public Shape SelectedShape => _selectedShape;
        public IReadOnlyList<Shape> SelectedShapes => _selectedShapes.AsReadOnly();
        public bool HasSelection => _selectedShape != null;
        public int SelectionCount => _selectedShapes.Count;

        public event EventHandler SelectionChanged;
        public event EventHandler<Shape> ShapeSelected;
        public event EventHandler ShapeDeselected;

        public void Select(Shape shape)
        {
            if (_selectedShape == shape) return;

            ClearAll();
            if (shape != null && !shape.IsLocked)
            {
                shape.IsSelected = true;
                _selectedShape = shape;
                _selectedShapes.Add(shape);
                ShapeSelected?.Invoke(this, shape);
            }
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SelectMultiple(IList<Shape> shapes)
        {
            ClearAll();
            foreach (var shape in shapes)
            {
                if (shape != null && !shape.IsLocked)
                {
                    shape.IsSelected = true;
                    _selectedShapes.Add(shape);
                }
            }
            _selectedShape = _selectedShapes.Count > 0 ? _selectedShapes[0] : null;
            if (_selectedShape != null)
                ShapeSelected?.Invoke(this, _selectedShape);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Deselect(Shape shape)
        {
            if (shape == null) return;
            shape.IsSelected = false;
            _selectedShapes.Remove(shape);
            if (_selectedShape == shape)
            {
                _selectedShape = _selectedShapes.Count > 0 ? _selectedShapes[0] : null;
                ShapeDeselected?.Invoke(this, EventArgs.Empty);
            }
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearAll()
        {
            foreach (var s in _selectedShapes)
                s.IsSelected = false;
            bool had = _selectedShapes.Count > 0;
            _selectedShapes.Clear();
            _selectedShape = null;
            if (had)
            {
                ShapeDeselected?.Invoke(this, EventArgs.Empty);
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void RefreshSelection(List<Shape> allShapes)
        {
            var toRemove = new List<Shape>();
            foreach (var s in _selectedShapes)
            {
                if (!allShapes.Contains(s))
                    toRemove.Add(s);
            }
            foreach (var s in toRemove)
            {
                s.IsSelected = false;
                _selectedShapes.Remove(s);
            }
            _selectedShape = _selectedShapes.Count > 0 ? _selectedShapes[0] : null;
        }
    }
}
