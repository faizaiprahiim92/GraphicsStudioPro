using System;
using System.Collections.Generic;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public class HistoryState
    {
        public string ActionName { get; set; }
        public List<Shape> Shapes { get; set; }
        public int SelectedShapeIndex { get; set; }

        public HistoryState()
        {
            Shapes = new List<Shape>();
            SelectedShapeIndex = -1;
        }
    }

    public class HistoryManager
    {
        private List<HistoryState> _undoStack = new List<HistoryState>();
        private List<HistoryState> _redoStack = new List<HistoryState>();
        private int _maxHistory = 50;

        public int UndoCount => _undoStack.Count;
        public int RedoCount => _redoStack.Count;
        public bool CanUndo => _undoStack.Count > 0;
        public bool CanRedo => _redoStack.Count > 0;

        public event EventHandler HistoryChanged;

        public static HistoryState CaptureState(ShapeManager shapeManager, Shape selectedShape = null)
        {
            var state = new HistoryState
            {
                SelectedShapeIndex = selectedShape != null ? shapeManager.GetShapeIndex(selectedShape) : -1
            };

            foreach (var shape in shapeManager.Shapes)
                state.Shapes.Add(shape.Clone());

            return state;
        }

        public void PushState(string actionName, ShapeManager shapeManager, Shape selectedShape = null)
        {
            var state = CaptureState(shapeManager, selectedShape);
            state.ActionName = actionName;

            _undoStack.Add(state);

            if (_undoStack.Count > _maxHistory)
                _undoStack.RemoveAt(0);

            _redoStack.Clear();
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }

        public HistoryState Undo()
        {
            if (_undoStack.Count == 0) return null;

            var state = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);

            HistoryChanged?.Invoke(this, EventArgs.Empty);
            return state;
        }

        public void PushRedo(HistoryState state)
        {
            if (state == null) return;
            _redoStack.Add(state);
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }

        public HistoryState Redo()
        {
            if (_redoStack.Count == 0) return null;

            var state = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);

            HistoryChanged?.Invoke(this, EventArgs.Empty);
            return state;
        }

        public void PushUndo(HistoryState state)
        {
            if (state == null) return;
            _undoStack.Add(state);
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            HistoryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
