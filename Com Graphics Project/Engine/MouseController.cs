using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Models;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public class FillEventArgs : EventArgs
    {
        public PointF CanvasPoint { get; set; }
        public ToolType FillType { get; set; }
    }

    public class MouseController
    {
        private readonly ShapeManager _shapeManager;
        private readonly SelectionManager _selectionManager;
        private readonly TransformManager _transformManager;
        private readonly HitTestManager _hitTestManager;
        private readonly ResizeHelper _resizeHelper;
        private readonly RotationHelper _rotationHelper;

        private bool _isDrawing;
        private PointF _startPoint;
        private PointF _currentPoint;
        private Shape _previewShape;
        private List<PointF> _polygonVertices = new List<PointF>();
        private List<PointF> _pencilPoints = new List<PointF>();
        private ToolType _currentTool;
        private ResizeHandle _hoveredHandle = ResizeHandle.None;
        private bool _isDragging;

        private HistoryState _preInteractionState;

        public event EventHandler DrawingStarted;
        public event EventHandler DrawingProgress;
        public event EventHandler DrawingCompleted;
        public event EventHandler<Shape> ShapeCreated;
        public event EventHandler<string> StatusUpdate;
        public event EventHandler<Cursor> CursorChanged;
        public event EventHandler<HistoryState> InteractionStarted;
        public event EventHandler InteractionEnded;
        public event EventHandler<FillEventArgs> FillApplied;
        public event EventHandler<Color> ColorPicked;
        public event EventHandler<PointF> TextInsertRequested;

        public Shape PreviewShape => _previewShape;
        public bool IsDrawing => _isDrawing;
        public bool IsInteracting => _transformManager.IsBusy;
        public List<PointF> PolygonVertices => _polygonVertices;
        public SelectionManager SelectionManager => _selectionManager;
        public TransformManager TransformManager => _transformManager;
        public HitTestManager HitTestManager => _hitTestManager;
        public ResizeHelper ResizeHelper => _resizeHelper;
        public RotationHelper RotationHelper => _rotationHelper;
        public ResizeHandle HoveredHandle => _hoveredHandle;

        public MouseController(ShapeManager shapeManager)
        {
            _shapeManager = shapeManager;
            _selectionManager = new SelectionManager();
            _transformManager = new TransformManager();
            _hitTestManager = new HitTestManager();
            _resizeHelper = new ResizeHelper();
            _rotationHelper = new RotationHelper();
        }

        public void OnMouseDown(PointF canvasPoint, Keys modifiers, ToolType tool)
        {
            _currentTool = tool;

            if (tool == ToolType.Select)
            {
                HandleSelectMouseDown(canvasPoint, modifiers);
                return;
            }

            if (tool == ToolType.BoundaryFill || tool == ToolType.FloodFill)
            {
                FillApplied?.Invoke(this, new FillEventArgs { CanvasPoint = canvasPoint, FillType = tool });
                StatusUpdate?.Invoke(this, $"Applying {tool}...");
                return;
            }

            if (tool == ToolType.Eraser)
            {
                var hit = _hitTestManager.GetShapeAt(_shapeManager, canvasPoint);
                if (hit != null)
                {
                    _shapeManager.RemoveShape(hit);
                    _selectionManager.ClearAll();
                    StatusUpdate?.Invoke(this, $"Erased {hit.Type}");
                }
                else
                {
                    StatusUpdate?.Invoke(this, "Nothing to erase at this point");
                }
                return;
            }

            if (tool == ToolType.ColorPicker)
            {
                var hit = _hitTestManager.GetShapeAt(_shapeManager, canvasPoint);
                if (hit != null)
                {
                    ColorPicked?.Invoke(this, hit.FillColor);
                    StatusUpdate?.Invoke(this, $"Picked color from {hit.Type}: Fill={hit.FillColor.Name}, Stroke={hit.StrokeColor.Name}");
                }
                return;
            }

            if (tool == ToolType.Text)
            {
                TextInsertRequested?.Invoke(this, canvasPoint);
                StatusUpdate?.Invoke(this, "Click to place text");
                return;
            }

            if (tool == ToolType.Polygon)
            {
                _polygonVertices.Add(canvasPoint);
                _previewShape = ShapeFactory.CreatePolygon(_polygonVertices, false);
                StatusUpdate?.Invoke(this, $"Polygon: {_polygonVertices.Count} vertices (double-click to close)");
                return;
            }

            if (tool == ToolType.Pencil)
            {
                _pencilPoints.Clear();
                _pencilPoints.Add(canvasPoint);
                _previewShape = ShapeFactory.CreatePencil(_pencilPoints);
                _isDrawing = true;
                _startPoint = canvasPoint;
                _transformManager.BeginDraw(canvasPoint);
                DrawingStarted?.Invoke(this, EventArgs.Empty);
                StatusUpdate?.Invoke(this, "Drawing with pencil...");
                return;
            }

            _isDrawing = true;
            _startPoint = canvasPoint;
            _currentPoint = canvasPoint;
            _previewShape = ShapeFactory.Create(tool, canvasPoint, canvasPoint);
            _transformManager.BeginDraw(canvasPoint);
            DrawingStarted?.Invoke(this, EventArgs.Empty);
            StatusUpdate?.Invoke(this, $"Drawing {tool}...");
        }

        private void HandleSelectMouseDown(PointF canvasPoint, Keys modifiers)
        {
            var selected = _selectionManager.SelectedShape;

            if (selected != null)
            {
                var handle = _hitTestManager.GetHandleAt(selected, canvasPoint);

                if (handle == ResizeHandle.Rotation)
                {
                    _preInteractionState = HistoryManager.CaptureState(_shapeManager, selected);
                    _rotationHelper.BeginRotate(selected, canvasPoint);
                    _transformManager.BeginRotate(selected, canvasPoint);
                    InteractionStarted?.Invoke(this, _preInteractionState);
                    StatusUpdate?.Invoke(this, "Rotating...");
                    CursorChanged?.Invoke(this, Cursors.Cross);
                    return;
                }

                if (handle != ResizeHandle.None)
                {
                    _preInteractionState = HistoryManager.CaptureState(_shapeManager, selected);
                    _resizeHelper.BeginResize(selected, handle, canvasPoint, modifiers.HasFlag(Keys.Shift), modifiers.HasFlag(Keys.Control));
                    _transformManager.BeginResize(selected, handle, canvasPoint);
                    InteractionStarted?.Invoke(this, _preInteractionState);
                    StatusUpdate?.Invoke(this, "Resizing...");
                    CursorChanged?.Invoke(this, _resizeHelper.GetCursorForHandle(handle, selected.Rotation));
                    return;
                }
            }

            var hit = _hitTestManager.GetShapeAt(_shapeManager, canvasPoint);
            if (hit != null)
            {
                if (hit.IsLocked)
                {
                    StatusUpdate?.Invoke(this, "Shape is locked");
                    return;
                }

                _preInteractionState = HistoryManager.CaptureState(_shapeManager, hit);
                _selectionManager.Select(hit);
                _transformManager.BeginMove(hit, canvasPoint);
                _isDragging = true;
                InteractionStarted?.Invoke(this, _preInteractionState);
                StatusUpdate?.Invoke(this, $"Selected: {hit.Type} — Drag to move");
                CursorChanged?.Invoke(this, Cursors.SizeAll);
            }
            else
            {
                _selectionManager.ClearAll();
                StatusUpdate?.Invoke(this, "Selection cleared");
                CursorChanged?.Invoke(this, Cursors.Cross);
            }
        }

        public void OnMouseMove(PointF canvasPoint, Keys modifiers)
        {
            _currentPoint = canvasPoint;

            if (_rotationHelper.IsRotating && _selectionManager.SelectedShape != null)
            {
                float rotation = _rotationHelper.CalculateRotation(canvasPoint, modifiers.HasFlag(Keys.Shift));
                _rotationHelper.ApplyRotation(_selectionManager.SelectedShape, rotation);
                _shapeManager.NotifySelectionChanged();
                DrawingProgress?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (_transformManager.Mode == InteractionMode.Resizing && _selectionManager.SelectedShape != null)
            {
                var newBounds = _resizeHelper.CalculateResize(canvasPoint, modifiers);
                _resizeHelper.ApplyResize(_selectionManager.SelectedShape, newBounds);
                _shapeManager.NotifySelectionChanged();
                DrawingProgress?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (_isDragging && _transformManager.Mode == InteractionMode.Moving && _selectionManager.SelectedShape != null)
            {
                _transformManager.ApplyMove(_selectionManager.SelectedShape, canvasPoint);
                _shapeManager.NotifySelectionChanged();
                DrawingProgress?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (_isDrawing && _currentTool != ToolType.Polygon)
            {
                if (_currentTool == ToolType.Pencil)
                {
                    _pencilPoints.Add(canvasPoint);
                    _previewShape = ShapeFactory.CreatePencil(_pencilPoints);
                }
                else if (_previewShape != null)
                {
                    if (_currentTool == ToolType.Circle && modifiers.HasFlag(Keys.Shift))
                    {
                        float dx = canvasPoint.X - _startPoint.X;
                        float dy = canvasPoint.Y - _startPoint.Y;
                        float d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        float ex = _startPoint.X + d * Math.Sign(dx);
                        float ey = _startPoint.Y + d * Math.Sign(dy);
                        _previewShape = ShapeFactory.Create(_currentTool, _startPoint, new PointF(ex, ey));
                    }
                    else
                    {
                        _previewShape = ShapeFactory.Create(_currentTool, _startPoint, canvasPoint);
                    }
                }
                DrawingProgress?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (_currentTool == ToolType.Select && !_isDragging && !_rotationHelper.IsRotating && _transformManager.Mode == InteractionMode.None)
            {
                UpdateHoveredHandle(canvasPoint);
            }
        }

        public void OnMouseUp(PointF canvasPoint, Keys modifiers)
        {
            if (_rotationHelper.IsRotating)
            {
                _rotationHelper.EndRotate();
                _transformManager.EndInteraction();
                InteractionEnded?.Invoke(this, EventArgs.Empty);
                _preInteractionState = null;
                StatusUpdate?.Invoke(this, "Rotation applied");
                CursorChanged?.Invoke(this, Cursors.Cross);
                return;
            }

            if (_transformManager.Mode == InteractionMode.Resizing)
            {
                _transformManager.EndInteraction();
                InteractionEnded?.Invoke(this, EventArgs.Empty);
                _preInteractionState = null;
                StatusUpdate?.Invoke(this, "Resize applied");
                CursorChanged?.Invoke(this, Cursors.Cross);
                return;
            }

            if (_isDragging && _transformManager.Mode == InteractionMode.Moving)
            {
                _isDragging = false;
                _transformManager.EndInteraction();
                InteractionEnded?.Invoke(this, EventArgs.Empty);
                _preInteractionState = null;
                StatusUpdate?.Invoke(this, "Shape moved");
                CursorChanged?.Invoke(this, Cursors.Cross);
                return;
            }

            if (!_isDrawing) return;
            _isDrawing = false;
            _currentPoint = canvasPoint;

            if (_currentTool == ToolType.Pencil)
            {
                if (_pencilPoints.Count >= 2)
                {
                    var shape = ShapeFactory.CreatePencil(_pencilPoints);
                    _shapeManager.AddShape(shape);
                    _selectionManager.Select(shape);
                    ShapeCreated?.Invoke(this, shape);
                    StatusUpdate?.Invoke(this, "Pencil shape created");
                }
            }
            else
            {
                var shape = ShapeFactory.Create(_currentTool, _startPoint, canvasPoint);
                _shapeManager.AddShape(shape);
                _selectionManager.Select(shape);
                ShapeCreated?.Invoke(this, shape);
                StatusUpdate?.Invoke(this, $"{_currentTool} created");
            }

            _previewShape = null;
            _transformManager.EndInteraction();
            DrawingCompleted?.Invoke(this, EventArgs.Empty);
        }

        public bool OnDoubleClick(PointF canvasPoint)
        {
            if (_currentTool == ToolType.Polygon && _polygonVertices.Count >= 3)
            {
                var shape = ShapeFactory.CreatePolygon(_polygonVertices, true);
                _shapeManager.AddShape(shape);
                _selectionManager.Select(shape);
                ShapeCreated?.Invoke(this, shape);
                _polygonVertices.Clear();
                _previewShape = null;
                StatusUpdate?.Invoke(this, "Polygon created");
                DrawingCompleted?.Invoke(this, EventArgs.Empty);
                return true;
            }
            return false;
        }

        private void UpdateHoveredHandle(PointF canvasPoint)
        {
            var oldHover = _hoveredHandle;
            _hoveredHandle = ResizeHandle.None;

            var selected = _selectionManager.SelectedShape;
            if (selected != null)
            {
                _hoveredHandle = _hitTestManager.GetHandleAt(selected, canvasPoint);
                if (_hoveredHandle != ResizeHandle.None)
                {
                    Cursor newCursor;
                    if (_hoveredHandle == ResizeHandle.Rotation)
                        newCursor = Cursors.Cross;
                    else
                        newCursor = _resizeHelper.GetCursorForHandle(_hoveredHandle, selected.Rotation);
                    CursorChanged?.Invoke(this, newCursor);
                }
                else if (selected.Contains(canvasPoint))
                {
                    CursorChanged?.Invoke(this, Cursors.SizeAll);
                }
                else
                {
                    CursorChanged?.Invoke(this, Cursors.Cross);
                }
            }
            else
            {
                CursorChanged?.Invoke(this, Cursors.Cross);
            }

            if (_hoveredHandle != oldHover)
                DrawingProgress?.Invoke(this, EventArgs.Empty);
        }

        public void SetCursorForCurrentState(PointF canvasPoint)
        {
            if (_currentTool == ToolType.Eraser || _currentTool == ToolType.ColorPicker)
            {
                var hit = _hitTestManager.GetShapeAt(_shapeManager, canvasPoint);
                CursorChanged?.Invoke(this, hit != null ? Cursors.Hand : Cursors.Cross);
                return;
            }

            if (_currentTool != ToolType.Select)
            {
                CursorChanged?.Invoke(this, Cursors.Cross);
                return;
            }

            UpdateHoveredHandle(canvasPoint);
        }
    }
}
