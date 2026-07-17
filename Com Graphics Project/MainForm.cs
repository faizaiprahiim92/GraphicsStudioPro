using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Engine;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Models;
using Com_Graphics_Project.Shapes;
using Com_Graphics_Project.UI;

namespace Com_Graphics_Project
{
    public class MainForm : Form
    {
        private CustomTitleBar _titleBar;
        private RibbonMenu _ribbonMenu;
        private ToolBox _toolBox;
        private CanvasControl _canvas;
        private RightPanel _rightPanel;
        private StatusBarController _statusBar;

        private ShapeManager _shapeManager;
        private LayerManager _layerManager;
        private Managers.PropertyManager _propertyManager;
        private ToolManager _toolManager;
        private HistoryManager _historyManager;
        private StatusManager _statusManager;
        private ColorManager _colorManager;
        private ColorHistory _colorHistory;
        private TransparencyManager _transparencyManager;
        private FillManager _fillManager;
        private ExportManager _exportManager;
        private AutoSaveManager _autoSaveManager;
        private RecentFilesManager _recentFilesManager;

        private Shape _clipboardShape;
        private RectangleF _preTransformBounds;
        private float _preTransformRotation;
        private string _currentFilePath;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        private const int RESIZE_BORDER = 5;

        public MainForm()
        {
            InitializeManagers();
            InitializeForm();
            InitializeUI();
            WireEvents();
            UpdateStatusBar();
        }

        private void InitializeManagers()
        {
            _shapeManager = new ShapeManager();
            _layerManager = new LayerManager();
            _propertyManager = new Managers.PropertyManager();
            _toolManager = new ToolManager();
            _historyManager = new HistoryManager();
            _statusManager = new StatusManager();
            _colorManager = new ColorManager();
            _colorHistory = new ColorHistory();
            _transparencyManager = new TransparencyManager();
            _fillManager = new FillManager();
            _exportManager = new ExportManager();
            _autoSaveManager = new AutoSaveManager();
            _recentFilesManager = new RecentFilesManager();
            _recentFilesManager.Load();
        }

        private void InitializeForm()
        {
            Text = "Graphics Studio Pro";
            Size = new Size(1400, 900);
            MinimumSize = new Size(1000, 700);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = ThemeManager.Background;
            ForeColor = ThemeManager.Text;
            Font = ThemeManager.FontRegular;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        private void InitializeUI()
        {
            SuspendLayout();

            _titleBar = new CustomTitleBar
            {
                Dock = DockStyle.Top,
                Height = ThemeManager.TitleBarHeight
            };
            _titleBar.SetParentForm(this);

            _ribbonMenu = new RibbonMenu
            {
                Dock = DockStyle.Top,
                Height = ThemeManager.MenuHeight
            };
            MainMenuStrip = _ribbonMenu;

            _statusBar = new StatusBarController
            {
                Dock = DockStyle.Bottom,
                Height = ThemeManager.StatusBarHeight
            };

            _toolBox = new ToolBox
            {
                Dock = DockStyle.Left,
                Width = ThemeManager.ToolBoxWidth
            };

            _rightPanel = new RightPanel
            {
                Dock = DockStyle.Right,
                Width = ThemeManager.RightPanelWidth
            };

            _canvas = new CanvasControl
            {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Canvas
            };

            Controls.Add(_titleBar);
            Controls.Add(_ribbonMenu);
            Controls.Add(_rightPanel);
            Controls.Add(_toolBox);
            Controls.Add(_statusBar);
            Controls.Add(_canvas);

            ResumeLayout(true);

            Load += (s, e) =>
            {
                _canvas.CenterCanvas();
                UpdateTitle();
            };
        }

        private void WireEvents()
        {
            _canvas.Initialize(_shapeManager, _toolManager);
            _ribbonMenu.SetFillManager(_canvas.FillManager);

            var viz = new AlgorithmVisualizer();
            _canvas.Visualizer = viz;
            _canvas.FillManager.Visualizer = viz;

            viz.VisualizationChanged += (s, e) => _canvas?.Invalidate();
            viz.StateChanged += (s, e) => _canvas?.Invalidate();

            _canvas.MouseController.ShapeCreated += (s, shape) =>
            {
                if (shape is Com_Graphics_Project.Shapes.PolygonShape polygon)
                {
                    viz.RecordPolygonVertices(polygon.Vertices);
                }
            };

            _canvas.MouseController.InteractionEnded += (s, e) =>
            {
                var selected = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                if (selected == null) return;
                var mode = _canvas.MouseController.TransformManager.Mode;
                if (mode == Engine.InteractionMode.Moving)
                {
                    var newBounds = selected.Bounds;
                    viz.RecordTranslation(
                        new PointF(_preTransformBounds.X, _preTransformBounds.Y),
                        new PointF(newBounds.X, newBounds.Y));
                }
                else if (mode == Engine.InteractionMode.Rotating)
                {
                    var center = new PointF(
                        _preTransformBounds.X + _preTransformBounds.Width / 2f,
                        _preTransformBounds.Y + _preTransformBounds.Height / 2f);
                    viz.RecordRotation(center, selected.Rotation);
                }
                else if (mode == Engine.InteractionMode.Resizing)
                {
                    var newBounds = selected.Bounds;
                    float factorW = _preTransformBounds.Width > 0 ? newBounds.Width / _preTransformBounds.Width : 1f;
                    float factorH = _preTransformBounds.Height > 0 ? newBounds.Height / _preTransformBounds.Height : 1f;
                    viz.RecordScaling(
                        new SizeF(_preTransformBounds.Width, _preTransformBounds.Height),
                        (factorW + factorH) / 2f,
                        new SizeF(newBounds.Width, newBounds.Height));
                }
            };

            _autoSaveManager.StartAutoSave(() => _shapeManager.GetAllShapes());

            _canvas.MouseController.InteractionEnded += (s, e) =>
            {
                var selected = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                if (selected != null)
                {
                    _rightPanel?.SelectShape(selected);
                    _statusManager.UpdateSelectedShapeInfo(selected);
                }
            };

            _canvas.MouseController.InteractionStarted += (s, preState) =>
            {
                _historyManager.PushState("Transform", _shapeManager,
                    _canvas?.MouseController?.SelectionManager?.SelectedShape);
                var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                if (sel != null)
                {
                    _preTransformBounds = sel.Bounds;
                    _preTransformRotation = sel.Rotation;
                }
            };

            _canvas.MouseController.DrawingStarted += (s, e) =>
            {
                _historyManager.PushState("Draw", _shapeManager);
            };

            _titleBar.MouseDoubleClick += (s, e) =>
            {
                if (e.Y < ThemeManager.TitleBarHeight)
                    ToggleMaximize();
            };

            _ribbonMenu.MenuClicked += RibbonMenu_MenuClicked;

            _toolBox.ToolSelected += (s, type) =>
            {
                _toolManager.SetTool(type);
                _statusManager.CurrentToolName = _toolManager.CurrentToolName;
                UpdateStatusBar();
            };

            _canvas.MousePositionChanged += (s, point) =>
            {
                _statusManager.UpdateMousePosition(point.X, point.Y);
                UpdateStatusBar();
            };

            _canvas.ZoomChanged += (s, zoom) =>
            {
                _statusManager.UpdateZoom(zoom);
                UpdateStatusBar();
            };

            _canvas.ShapeSelected += Canvas_ShapeSelected;

            _canvas.ShapeDoubleClicked += Canvas_ShapeDoubleClicked;

            _canvas.ContextAction += Canvas_ContextAction;

            _canvas.FillContextAction += Canvas_FillContextAction;

            _canvas.ColorPicked += (s, color) =>
            {
                _colorManager.PrimaryColor = color;
                _colorHistory.AddColor(color);
                _rightPanel.SetPrimaryColor(color);
                _statusManager.SetMessage($"Color picked: {color.Name}");
                UpdateStatusBar();
            };

            _canvas.TextInsertRequested += Canvas_TextInsertRequested;

            _canvas.MouseController.FillApplied += MouseController_FillApplied;

            _rightPanel.PrimaryColorChanged += (s, color) =>
            {
                _colorManager.PrimaryColor = color;
                _colorHistory.AddColor(color);
                ApplyColorToSelectedShape(color, true);
            };

            _rightPanel.BorderColorChanged += (s, color) =>
            {
                _colorManager.BorderColor = color;
                _colorHistory.AddColor(color);
                ApplyColorToSelectedShape(color, false);
            };

            _rightPanel.OpenFillColorPicker += (s, e) =>
            {
                using (var picker = new ColorPickerDialog(_colorManager.PrimaryColor))
                {
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        _colorManager.PrimaryColor = picker.SelectedColor;
                        _colorHistory.AddColor(picker.SelectedColor);
                        _rightPanel.SetPrimaryColor(picker.SelectedColor);
                        ApplyColorToSelectedShape(picker.SelectedColor, true);
                    }
                }
            };

            _rightPanel.OpenStrokeColorPicker += (s, e) =>
            {
                using (var picker = new ColorPickerDialog(_colorManager.BorderColor))
                {
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        _colorManager.BorderColor = picker.SelectedColor;
                        _colorHistory.AddColor(picker.SelectedColor);
                        _rightPanel.SetBorderColor(picker.SelectedColor);
                        ApplyColorToSelectedShape(picker.SelectedColor, false);
                    }
                }
            };

            _rightPanel.OpenTextColorPicker += (s, e) =>
            {
                var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                if (sel is TextShape ts)
                {
                    using (var picker = new ColorPickerDialog(ts.TextColor))
                    {
                        if (picker.ShowDialog(this) == DialogResult.OK)
                        {
                            _historyManager.PushState("Text Color", _shapeManager, ts);
                            ts.TextColor = picker.SelectedColor;
                            _canvas?.Invalidate();
                            _rightPanel?.SelectShape(ts);
                            UpdateStatusBar();
                        }
                    }
                }
            };

            _rightPanel.EditTextRequested += (s, e) =>
            {
                var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                if (sel is TextShape ts)
                {
                    using (var dlg = new UI.TextInputDialog(ts))
                    {
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            _historyManager.PushState("Edit Text", _shapeManager, ts);
                            ts.Content = dlg.TextContent;
                            ts.FontFamily = dlg.SelectedFontFamily;
                            ts.FontSize = dlg.SelectedFontSize;
                            ts.FontStyle = dlg.SelectedFontStyle;
                            ts.TextColor = dlg.SelectedTextColor;
                            ts.RecalculateBoundsFromContent();
                            _canvas?.Invalidate();
                            _rightPanel?.SelectShape(ts);
                            _statusManager.UpdateSelectedShapeInfo(ts);
                            UpdateStatusBar();
                        }
                    }
                }
            };

            _rightPanel.ShapeLayerSelected += RightPanel_ShapeLayerSelected;
            _rightPanel.ShapePropertyChanged += RightPanel_ShapePropertyChanged;

            _rightPanel.LayerSelected += (s, index) =>
            {
                _layerManager.SetActiveLayer(index);
                _statusManager.SetMessage($"Layer: {_layerManager.ActiveLayer?.Name}");
                UpdateStatusBar();
            };

            _rightPanel.LayerAdded += (s, e) =>
            {
                _layerManager.AddLayer();
                _statusManager.SetMessage($"Added: {_layerManager.ActiveLayer?.Name}");
                UpdateStatusBar();
            };

            _rightPanel.LayerDeleted += (s, e) =>
            {
                _layerManager.RemoveActiveLayer();
                _statusManager.SetMessage("Layer deleted");
                UpdateStatusBar();
            };

            _rightPanel.LayerDeletedWithShape += (s, shapeId) =>
            {
                if (shapeId.HasValue)
                {
                    var shape = _shapeManager.FindShapeById(shapeId.Value);
                    if (shape != null)
                    {
                        _historyManager.PushState("Delete Layer Object", _shapeManager, shape);
                        _shapeManager.RemoveShape(shape);
                        _canvas?.MouseController?.SelectionManager?.ClearAll();
                        _canvas?.Invalidate();
                    }
                }
            };

            _rightPanel.SetColorHistory(_colorHistory);

            _shapeManager.SelectionChanged += (s, e) =>
            {
                var selected = _shapeManager.SelectedShapes;
                if (selected.Count > 0)
                {
                    _propertyManager.SelectShape(selected[0]);
                    _statusManager.UpdateSelectedShapeInfo(selected[0]);
                    _rightPanel.SelectShape(selected[0]);
                    _rightPanel.SelectLayerByShape(selected[0]);
                }
                else
                {
                    _propertyManager.SelectShape(null);
                    _statusManager.UpdateSelectedShapeInfo(null);
                    _rightPanel.SelectShape(null);
                }
                UpdateStatusBar();
            };

            _shapeManager.ShapeAdded += (s, e) =>
            {
                var shapes = _shapeManager.GetAllShapes();
                if (shapes.Count > 0)
                {
                    var lastShape = shapes[shapes.Count - 1];
                    string shapeName = $"{lastShape.Type} {_shapeManager.Count}";
                    _rightPanel.AddShapeLayer(shapeName, lastShape.Id);
                }
                _statusManager.StatusText = $"Shape added (Total: {_shapeManager.Count})";
                UpdateStatusBar();
            };

            _shapeManager.ShapeRemoved += (s, e) =>
            {
                SyncLayersFromShapes();
                _rightPanel.SelectShape(null);
                _statusManager.StatusText = $"Shape removed (Total: {_shapeManager.Count})";
                UpdateStatusBar();
            };

            _autoSaveManager.AutoSaveCompleted += (s, args) =>
            {
                _statusManager.SetMessage($"Auto-saved at {args.Timestamp:HH:mm:ss}");
                UpdateStatusBar();
            };

            KeyDown += MainForm_KeyDown;
            KeyPreview = true;
        }

        private void Canvas_ShapeSelected(object sender, Shape shape)
        {
            if (shape != null)
            {
                _propertyManager.SelectShape(shape);
                _statusManager.UpdateSelectedShapeInfo(shape);
                _rightPanel.SelectShape(shape);
                _rightPanel.SelectLayerByShape(shape);
            }
            else
            {
                _propertyManager.SelectShape(null);
                _statusManager.UpdateSelectedShapeInfo(null);
                _rightPanel.SelectShape(null);
            }
            UpdateStatusBar();
        }

        private void Canvas_ShapeDoubleClicked(object sender, Shape shape)
        {
            if (shape == null) return;

            if (shape is TextShape textShape)
            {
                using (var dlg = new UI.TextInputDialog(textShape))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _historyManager.PushState("Edit Text", _shapeManager, textShape);
                        textShape.Content = dlg.TextContent;
                        textShape.FontFamily = dlg.SelectedFontFamily;
                        textShape.FontSize = dlg.SelectedFontSize;
                        textShape.FontStyle = dlg.SelectedFontStyle;
                        textShape.TextColor = dlg.SelectedTextColor;
                        textShape.RecalculateBoundsFromContent();
                        _canvas?.Invalidate();
                        _rightPanel?.SelectShape(textShape);
                        _statusManager.UpdateSelectedShapeInfo(textShape);
                        UpdateStatusBar();
                    }
                }
                return;
            }

            using (var dlg = new Com_Graphics_Project.UI.PropertiesDialog(shape))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.WasModified)
                {
                    _canvas?.Invalidate();
                    _rightPanel?.SelectShape(shape);
                    _statusManager.UpdateSelectedShapeInfo(shape);
                    UpdateStatusBar();
                }
            }
        }

        private void Canvas_TextInsertRequested(object sender, PointF canvasPoint)
        {
            using (var dlg = new UI.TextInputDialog())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.TextContent))
                {
                    _historyManager.PushState("Insert Text", _shapeManager);
                    var textShape = new TextShape(canvasPoint, dlg.TextContent, dlg.SelectedFontFamily,
                        dlg.SelectedFontSize, dlg.SelectedFontStyle, dlg.SelectedTextColor);
                    _shapeManager.AddShape(textShape);
                    _canvas?.MouseController?.SelectionManager?.Select(textShape);
                    _canvas?.Invalidate();
                    _statusManager.SetMessage($"Text inserted: \"{dlg.TextContent}\"");
                    UpdateStatusBar();
                }
            }
        }

        private void RightPanel_ShapePropertyChanged(object sender, Shape shape)
        {
            _canvas?.Invalidate();
            _statusManager.UpdateSelectedShapeInfo(shape);
            UpdateStatusBar();
        }

        private void RightPanel_ShapeLayerSelected(object sender, Guid shapeId)
        {
            var shape = _shapeManager.FindShapeById(shapeId);
            if (shape != null)
            {
                _shapeManager.SelectShape(shape);
                _canvas?.MouseController?.SelectionManager?.Select(shape);
                _canvas?.Invalidate();
            }
        }

        private void SyncLayersFromShapes()
        {
            _rightPanel.SyncLayersFromShapes(_shapeManager.Shapes);
        }

        private void Canvas_ContextAction(object sender, string action)
        {
            var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
            switch (action)
            {
                case "Copy":
                    CopySelectedShape();
                    break;
                case "Cut":
                    CutSelectedShape();
                    break;
                case "Paste":
                    PasteClipboardShape();
                    break;
                case "Duplicate":
                    if (sel != null) DuplicateShape(sel);
                    break;
                case "BringToFront":
                    BringToFront(sel);
                    break;
                case "SendToBack":
                    SendToBack(sel);
                    break;
                case "Delete":
                    DeleteSelected();
                    break;
                case "Properties":
                    _rightPanel?.SelectShape(sel);
                    _rightPanel?.SwitchToTab(1);
                    _statusManager.SetMessage("Properties panel");
                    UpdateStatusBar();
                    break;
            }
        }

        private void Canvas_FillContextAction(object sender, string action)
        {
            if (action == "BoundaryFill")
            {
                _toolBox.SelectTool(ToolType.BoundaryFill);
                _toolManager.SetTool(ToolType.BoundaryFill);
                _statusManager.SetMessage("Boundary Fill tool active — click inside a shape to fill");
            }
            else if (action == "FloodFill")
            {
                _toolBox.SelectTool(ToolType.FloodFill);
                _toolManager.SetTool(ToolType.FloodFill);
                _statusManager.SetMessage("Flood Fill tool active — click inside a shape to fill");
            }
            UpdateStatusBar();
        }

        private void MouseController_FillApplied(object sender, FillEventArgs e)
        {
            if (_shapeManager == null || _canvas == null) return;

            var viz = _canvas.Visualizer;
            var hit = _shapeManager.GetShapeAt(e.CanvasPoint);
            if (hit != null)
            {
                _historyManager.PushState("Fill Change", _shapeManager, hit);
                Color fillColor = _colorManager.PrimaryColor;
                hit.FillColor = fillColor;
                hit.IsFilled = true;
                _canvas.FillManager.ClearFillLayer();
                _colorHistory.AddColor(fillColor);
                _canvas.Invalidate();
                _statusManager.SetMessage($"{e.FillType} applied to {hit.Type}");
            }
            else
            {
                int canvasX = (int)e.CanvasPoint.X;
                int canvasY = (int)e.CanvasPoint.Y;
                Color fillColor = _colorManager.PrimaryColor;
                var shapes = _shapeManager.GetAllShapes();

                _canvas.FillManager.RenderShapesForFill(shapes);

                if (viz != null)
                {
                    string conn = _canvas.FillManager.Connectivity == FillConnectivity.FourConnected ? "4 Connected" : "8 Connected";
                    viz.BeginRecording(e.FillType == ToolType.BoundaryFill ? VisualizationMode.BoundaryFill : VisualizationMode.FloodFill, conn);
                }

                if (e.FillType == ToolType.BoundaryFill)
                {
                    Color boundaryColor = Color.Black;
                    _canvas.FillManager.ApplyBoundaryFill(canvasX, canvasY, fillColor, boundaryColor);
                }
                else
                {
                    _canvas.FillManager.ApplyFloodFill(canvasX, canvasY, fillColor);
                }

                if (viz != null)
                {
                    viz.FinishRecording();
                }

                _colorHistory.AddColor(fillColor);
                _canvas.Invalidate();
                _statusManager.SetMessage($"{e.FillType} applied at ({canvasX}, {canvasY})");
            }
            UpdateStatusBar();
        }

        private void ApplyColorToSelectedShape(Color color, bool isFill)
        {
            var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
            if (sel == null) return;

            _historyManager.PushState("Color Change", _shapeManager, sel);

            if (isFill)
            {
                sel.FillColor = color;
                sel.IsFilled = true;
            }
            else
            {
                sel.StrokeColor = color;
            }

            _canvas?.Invalidate();
            _statusManager.UpdateSelectedShapeInfo(sel);
            UpdateStatusBar();
        }

        private void CopySelectedShape()
        {
            var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
            if (sel != null)
            {
                _clipboardShape = sel.Clone();
                _statusManager.SetMessage($"Copied {sel.Type}");
            }
            else
            {
                _statusManager.SetMessage("No shape selected to copy");
            }
            UpdateStatusBar();
        }

        private void PasteClipboardShape()
        {
            if (_clipboardShape == null)
            {
                _statusManager.SetMessage("Clipboard is empty");
                UpdateStatusBar();
                return;
            }

            _historyManager.PushState("Paste", _shapeManager);

            var clone = _clipboardShape.Clone();
            clone.Bounds = new RectangleF(
                _clipboardShape.Bounds.X + 20,
                _clipboardShape.Bounds.Y + 20,
                _clipboardShape.Bounds.Width,
                _clipboardShape.Bounds.Height);

            _shapeManager.AddShape(clone);
            _canvas?.MouseController?.SelectionManager?.Select(clone);
            _statusManager.SetMessage($"Pasted {clone.Type}");
            UpdateStatusBar();
        }

        private void DuplicateShape(Shape source)
        {
            if (source == null) return;

            _historyManager.PushState("Duplicate", _shapeManager, source);

            var clone = source.Clone();
            clone.Bounds = new RectangleF(
                source.Bounds.X + 20,
                source.Bounds.Y + 20,
                source.Bounds.Width,
                source.Bounds.Height);

            _shapeManager.AddShape(clone);
            _canvas?.MouseController?.SelectionManager?.Select(clone);
            _statusManager.SetMessage($"Duplicated {source.Type}");
            UpdateStatusBar();
        }

        private void BringToFront(Shape shape)
        {
            if (shape == null) return;

            _historyManager.PushState("BringToFront", _shapeManager, shape);
            _shapeManager.BringToFront(shape);
            _rightPanel.RebuildLayersFromShapes(_shapeManager.GetAllShapes());
            _canvas?.Invalidate();
            _statusManager.SetMessage("Brought to front");
            UpdateStatusBar();
        }

        private void SendToBack(Shape shape)
        {
            if (shape == null) return;

            _historyManager.PushState("SendToBack", _shapeManager, shape);
            _shapeManager.SendToBack(shape);
            _rightPanel.RebuildLayersFromShapes(_shapeManager.GetAllShapes());
            _canvas?.Invalidate();
            _statusManager.SetMessage("Sent to back");
            UpdateStatusBar();
        }

        private void DeleteSelected()
        {
            var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
            if (sel == null) return;

            _historyManager.PushState("Delete", _shapeManager, sel);
            _shapeManager.RemoveSelectedShapes();
            _canvas?.MouseController?.SelectionManager?.ClearAll();
            SyncLayersFromShapes();
            _canvas?.Invalidate();
            _statusManager.SetMessage("Deleted");
            UpdateStatusBar();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control)
            {
                switch (e.KeyCode)
                {
                    case Keys.N:
                        NewProject();
                        e.Handled = true;
                        return;
                    case Keys.O:
                        OpenProject();
                        e.Handled = true;
                        return;
                    case Keys.S:
                        if (e.Shift)
                            SaveProjectAs();
                        else
                            SaveProject();
                        e.Handled = true;
                        return;
                    case Keys.Z:
                        PerformUndo();
                        e.Handled = true;
                        return;
                    case Keys.Y:
                        PerformRedo();
                        e.Handled = true;
                        return;
                    case Keys.C:
                        CopySelectedShape();
                        e.Handled = true;
                        return;
                    case Keys.V:
                        PasteClipboardShape();
                        e.Handled = true;
                        return;
                    case Keys.X:
                        CutSelectedShape();
                        e.Handled = true;
                        return;
                    case Keys.D:
                        var selDup = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                        if (selDup != null)
                        {
                            DuplicateShape(selDup);
                            e.Handled = true;
                            return;
                        }
                        break;
                    case Keys.A:
                        _canvas?.MouseController?.SelectionManager?.SelectMultiple(
                            new List<Shape>(_shapeManager.Shapes));
                        _canvas?.Invalidate();
                        e.Handled = true;
                        return;
                    case Keys.Oemplus:
                    case Keys.Add:
                        _canvas.ZoomIn();
                        e.Handled = true;
                        return;
                    case Keys.OemMinus:
                    case Keys.Subtract:
                        _canvas.ZoomOut();
                        e.Handled = true;
                        return;
                    case Keys.D0:
                        _canvas.ZoomToFit();
                        e.Handled = true;
                        return;
                    case Keys.D1:
                        _canvas.ZoomToPreset(1.0f);
                        e.Handled = true;
                        return;
                }
                return;
            }

            if (e.KeyCode == Keys.F2)
            {
                ThemeManager.ToggleTheme();
                ApplyThemeToUI();
                _statusManager.SetMessage(ThemeManager.IsDarkTheme ? "Dark theme" : "Light theme");
                UpdateStatusBar();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Delete:
                    DeleteSelected();
                    e.Handled = true;
                    break;
                case Keys.V: _toolBox.SelectTool(ToolType.Select); break;
                case Keys.R: _toolBox.SelectTool(ToolType.Rectangle); break;
                case Keys.E: _toolBox.SelectTool(ToolType.Ellipse); break;
                case Keys.T: _toolBox.SelectTool(ToolType.Triangle); break;
                case Keys.P: _toolBox.SelectTool(ToolType.Polygon); break;
                case Keys.A: _toolBox.SelectTool(ToolType.Arrow); break;
                case Keys.L: _toolBox.SelectTool(ToolType.Line); break;
                case Keys.B: _toolBox.SelectTool(ToolType.BezierCurve); break;
                case Keys.N: _toolBox.SelectTool(ToolType.Pencil); break;
                case Keys.X: _toolBox.SelectTool(ToolType.Eraser); break;
                case Keys.G: _toolBox.SelectTool(ToolType.Fill); break;
                case Keys.I: _toolBox.SelectTool(ToolType.ColorPicker); break;
                case Keys.J: _toolBox.SelectTool(ToolType.Text); break;
                case Keys.Oemplus:
                case Keys.Add:
                    _canvas.Zoom = _canvas.Zoom * 1.2f;
                    break;
                case Keys.OemMinus:
                case Keys.Subtract:
                    _canvas.Zoom = _canvas.Zoom / 1.2f;
                    break;
                case Keys.D0:
                    _canvas.Zoom = 1.0f;
                    _canvas.CenterCanvas();
                    break;
            }
        }

        private void CutSelectedShape()
        {
            var sel = _canvas?.MouseController?.SelectionManager?.SelectedShape;
            if (sel != null)
            {
                _clipboardShape = sel.Clone();
                _historyManager.PushState("Cut", _shapeManager, sel);
                _shapeManager.RemoveSelectedShapes();
                _canvas?.MouseController?.SelectionManager?.ClearAll();
                SyncLayersFromShapes();
                _statusManager.SetMessage($"Cut {sel.Type}");
            }
            else
            {
                _statusManager.SetMessage("No shape selected to cut");
            }
            UpdateStatusBar();
        }

        private void PerformUndo()
        {
            var currentState = HistoryManager.CaptureState(_shapeManager,
                _canvas?.MouseController?.SelectionManager?.SelectedShape);

            var prevState = _historyManager.Undo();
            if (prevState == null)
            {
                _statusManager.SetMessage("Nothing to undo");
                UpdateStatusBar();
                return;
            }

            _historyManager.PushRedo(currentState);
            RestoreState(prevState);
            _statusManager.SetMessage($"Undo: {prevState.ActionName}");
            UpdateStatusBar();
        }

        private void PerformRedo()
        {
            var currentState = HistoryManager.CaptureState(_shapeManager,
                _canvas?.MouseController?.SelectionManager?.SelectedShape);

            var nextState = _historyManager.Redo();
            if (nextState == null)
            {
                _statusManager.SetMessage("Nothing to redo");
                UpdateStatusBar();
                return;
            }

            _historyManager.PushUndo(currentState);
            RestoreState(nextState);
            _statusManager.SetMessage($"Redo: {nextState.ActionName}");
            UpdateStatusBar();
        }

        private void RestoreState(HistoryState state)
        {
            _shapeManager.Clear();
            foreach (var shape in state.Shapes)
                _shapeManager.AddShape(shape);

            _rightPanel.RebuildLayersFromShapes(_shapeManager.GetAllShapes());

            if (state.SelectedShapeIndex >= 0 && state.SelectedShapeIndex < _shapeManager.Count)
            {
                _shapeManager.SelectShape(_shapeManager.Shapes[state.SelectedShapeIndex]);
            }
            else
            {
                _shapeManager.DeselectAll();
            }

            _canvas?.Invalidate();
        }

        private void RibbonMenu_MenuClicked(object sender, string menuText)
        {
            switch (menuText)
            {
                case "New":
                    NewProject();
                    break;
                case "Open...":
                    OpenProject();
                    break;
                case "Save":
                    SaveProject();
                    break;
                case "Save As...":
                    SaveProjectAs();
                    break;
                case "Export Image...":
                    ExportImage();
                    break;
                case "Exit":
                    Close();
                    break;
                case "Undo":
                    PerformUndo();
                    break;
                case "Redo":
                    PerformRedo();
                    break;
                case "Copy":
                    CopySelectedShape();
                    break;
                case "Cut":
                    CutSelectedShape();
                    break;
                case "Paste":
                    PasteClipboardShape();
                    break;
                case "Duplicate":
                    var selDup = _canvas?.MouseController?.SelectionManager?.SelectedShape;
                    if (selDup != null) DuplicateShape(selDup);
                    break;
                case "Delete":
                    DeleteSelected();
                    break;
                case "Select All":
                    _canvas?.MouseController?.SelectionManager?.SelectMultiple(
                        new List<Shape>(_shapeManager.Shapes));
                    _canvas?.Invalidate();
                    break;
                case "Deselect":
                    _canvas?.MouseController?.SelectionManager?.ClearAll();
                    _canvas?.Invalidate();
                    break;
                case "Rectangle": _toolBox.SelectTool(ToolType.Rectangle); _toolManager.SetTool(ToolType.Rectangle); break;
                case "Rounded Rect": _toolBox.SelectTool(ToolType.RoundedRect); _toolManager.SetTool(ToolType.RoundedRect); break;
                case "Triangle": _toolBox.SelectTool(ToolType.Triangle); _toolManager.SetTool(ToolType.Triangle); break;
                case "Circle": _toolBox.SelectTool(ToolType.Circle); _toolManager.SetTool(ToolType.Circle); break;
                case "Polygon": _toolBox.SelectTool(ToolType.Polygon); _toolManager.SetTool(ToolType.Polygon); break;
                case "Line": _toolBox.SelectTool(ToolType.Line); _toolManager.SetTool(ToolType.Line); break;
                case "Text": _toolBox.SelectTool(ToolType.Text); _toolManager.SetTool(ToolType.Text); break;
                case "Boundary Fill":
                case "Flood Fill":
                    _toolBox.SelectTool(menuText == "Boundary Fill" ? ToolType.BoundaryFill : ToolType.FloodFill);
                    _toolManager.SetTool(menuText == "Boundary Fill" ? ToolType.BoundaryFill : ToolType.FloodFill);
                    _statusManager.SetMessage($"Select {menuText} tool - click inside a shape");
                    UpdateStatusBar();
                    break;
                case "4 Connected":
                    _canvas.FillManager.Connectivity = Managers.FillConnectivity.FourConnected;
                    _statusManager.SetMessage("Fill connectivity: 4-Connected");
                    UpdateStatusBar();
                    break;
                case "8 Connected":
                    _canvas.FillManager.Connectivity = Managers.FillConnectivity.EightConnected;
                    _statusManager.SetMessage("Fill connectivity: 8-Connected");
                    UpdateStatusBar();
                    break;
                case "About":
                    using (var about = new UI.AboutDialog())
                        about.ShowDialog(this);
                    break;
                default:
                    _statusManager.SetMessage(menuText);
                    UpdateStatusBar();
                    break;
            }
        }

        private void NewProject()
        {
            _shapeManager.Clear();
            _canvas?.MouseController?.SelectionManager?.ClearAll();
            _canvas?.FillManager?.ClearFillLayer();
            _canvas?.ClearGuides();
            _historyManager.Clear();
            _clipboardShape = null;
            _toolManager.SetSelectTool();
            _rightPanel.RebuildLayersFromShapes(_shapeManager.GetAllShapes());
            _currentFilePath = null;
            _statusManager.SetMessage("New project created");
            UpdateTitle("Untitled");
            UpdateStatusBar();
        }

        private void OpenProject()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Open Project";
                dialog.Filter = "Graphics Studio Pro|*.gsp|All Files|*.*";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var shapes = _autoSaveManager.LoadFromFile(dialog.FileName);
                        _shapeManager.Clear();
                        foreach (var shape in shapes)
                            _shapeManager.AddShape(shape);
                        _rightPanel.RebuildLayersFromShapes(_shapeManager.GetAllShapes());
                        _currentFilePath = dialog.FileName;
                        _recentFilesManager.AddFile(dialog.FileName);
                        UpdateTitle(System.IO.Path.GetFileNameWithoutExtension(dialog.FileName));
                        _statusManager.SetMessage($"Opened: {System.IO.Path.GetFileName(dialog.FileName)}");
                        UpdateStatusBar();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to open file: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void SaveProject()
        {
            if (string.IsNullOrEmpty(_currentFilePath))
            {
                SaveProjectAs();
                return;
            }

            try
            {
                _autoSaveManager.SaveToFile(_currentFilePath, _shapeManager.GetAllShapes());
                _recentFilesManager.AddFile(_currentFilePath);
                _statusManager.SetMessage("Project saved");
                UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveProjectAs()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Save Project As";
                dialog.Filter = "Graphics Studio Pro|*.gsp|All Files|*.*";
                dialog.DefaultExt = "gsp";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _currentFilePath = dialog.FileName;
                    SaveProject();
                    UpdateTitle(System.IO.Path.GetFileNameWithoutExtension(dialog.FileName));
                }
            }
        }

        private void ExportImage()
        {
            var result = _exportManager.ShowExportDialog();
            if (result.HasValue)
            {
                try
                {
                    var (path, options) = result.Value;
                    bool success = _exportManager.ExportCanvas(_shapeManager, _canvas.FillManager,
                        _canvas.CanvasSize, path, options);
                    if (success)
                    {
                        _recentFilesManager.AddFile(path);
                        _statusManager.SetMessage($"Exported: {System.IO.Path.GetFileName(path)}");
                    }
                    else
                    {
                        _statusManager.SetMessage("Export failed");
                    }
                    UpdateStatusBar();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Export failed: {ex.Message}", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ApplyThemeToUI()
        {
            BackColor = ThemeManager.Background;
            ForeColor = ThemeManager.Text;
            _canvas.BackColor = ThemeManager.Canvas;
            _statusBar.BackColor = ThemeManager.Panel;
            _ribbonMenu.BackColor = ThemeManager.Panel;
            _ribbonMenu.ForeColor = ThemeManager.Text;
            Invalidate(true);
        }

        private void UpdateTitle(string projectName = null)
        {
            _titleBar.ProjectName = projectName ?? _titleBar.ProjectName;
        }

        private void UpdateStatusBar()
        {
            if (_statusBar == null || _statusManager == null) return;
            _statusBar.MousePosition = _statusManager.MousePosition;
            _statusBar.CanvasSizeText = _statusManager.CanvasSizeText;
            _statusBar.ZoomLevel = _statusManager.ZoomLevel;
            _statusBar.CurrentToolName = _statusManager.CurrentToolName;
            _statusBar.SelectedObject = _statusManager.SelectedObject;
            _statusBar.StatusText = _statusManager.StatusText;
            _statusBar.ShapeCount = $"{_shapeManager.Count} shapes";
            _statusBar.ObjectWidth = _statusManager.ObjectWidth;
            _statusBar.ObjectHeight = _statusManager.ObjectHeight;
            _statusBar.ObjectRotation = _statusManager.ObjectRotation;
            _statusBar.ObjectScale = _statusManager.ObjectScale;
            _statusBar.FillColorText = _statusManager.FillColorText;
            _statusBar.BorderColorText = _statusManager.BorderColorText;
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized)
                WindowState = FormWindowState.Normal;
            else
                WindowState = FormWindowState.Maximized;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_statusBar != null && _statusManager != null)
                UpdateStatusBar();
            Invalidate(true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x20000;
                cp.ClassStyle |= 0x00020000;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            using (SolidBrush bg = new SolidBrush(ThemeManager.Background))
                g.FillRectangle(bg, ClientRectangle);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && FormBorderStyle == FormBorderStyle.None)
            {
                if (e.Y < RESIZE_BORDER && e.X < RESIZE_BORDER)
                    ResizeForm(13);
                else if (e.Y < RESIZE_BORDER && e.X > Width - RESIZE_BORDER)
                    ResizeForm(14);
                else if (e.Y > Height - RESIZE_BORDER && e.X < RESIZE_BORDER)
                    ResizeForm(16);
                else if (e.Y > Height - RESIZE_BORDER && e.X > Width - RESIZE_BORDER)
                    ResizeForm(15);
                else if (e.Y < RESIZE_BORDER)
                    ResizeForm(12);
                else if (e.Y > Height - RESIZE_BORDER)
                    ResizeForm(10);
                else if (e.X < RESIZE_BORDER)
                    ResizeForm(11);
                else if (e.X > Width - RESIZE_BORDER)
                    ResizeForm(18);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (FormBorderStyle != FormBorderStyle.None) return;

            if (e.X < RESIZE_BORDER && e.Y < RESIZE_BORDER)
                Cursor = Cursors.SizeNWSE;
            else if (e.X > Width - RESIZE_BORDER && e.Y < RESIZE_BORDER)
                Cursor = Cursors.SizeNESW;
            else if (e.X < RESIZE_BORDER && e.Y > Height - RESIZE_BORDER)
                Cursor = Cursors.SizeNESW;
            else if (e.X > Width - RESIZE_BORDER && e.Y > Height - RESIZE_BORDER)
                Cursor = Cursors.SizeNWSE;
            else if (e.Y < RESIZE_BORDER)
                Cursor = Cursors.SizeNS;
            else if (e.Y > Height - RESIZE_BORDER)
                Cursor = Cursors.SizeNS;
            else if (e.X < RESIZE_BORDER)
                Cursor = Cursors.SizeWE;
            else if (e.X > Width - RESIZE_BORDER)
                Cursor = Cursors.SizeWE;
            else
                Cursor = Cursors.Default;
        }

        private void ResizeForm(int direction)
        {
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, direction, 0);
        }
    }
}
