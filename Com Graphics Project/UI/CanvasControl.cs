using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Engine;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Models;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.UI
{
    public class CanvasControl : Control
    {
        private Size _canvasSize = new Size(1920, 1080);
        private float _zoom = 1f;
        private PointF _panOffset = PointF.Empty;
        private bool _isPanning;
        private Point _lastMousePos;
        private bool _showGrid = false;
        private bool _showRulers = false;
        private int _gridSize = 20;
        private bool _isSpaceDown = false;

        private ShapeManager _shapeManager;
        private ToolManager _toolManager;
        private MouseController _mouseController;
        private CanvasRenderer _canvasRenderer;
        private FillManager _fillManager;
        private SnapManager _snapManager;
        private AlgorithmVisualizer _viz;
        private List<GuideLine> _activeGuides = new List<GuideLine>();

        private ContextMenuStrip _contextMenu;
        private PointF _rightClickCanvasPoint;

        public static readonly float[] ZoomPresets = { 0.25f, 0.33f, 0.5f, 0.67f, 0.75f, 1.0f, 1.5f, 2.0f, 3.0f, 4.0f };

        public float Zoom
        {
            get => _zoom;
            set { _zoom = Math.Max(0.05f, Math.Min(10f, value)); ZoomChanged?.Invoke(this, _zoom); Invalidate(); }
        }

        public bool ShowGrid
        {
            get => _showGrid;
            set { _showGrid = value; Invalidate(); }
        }

        public bool ShowRulers
        {
            get => _showRulers;
            set { _showRulers = value; Invalidate(); }
        }

        public int GridSize
        {
            get => _gridSize;
            set { _gridSize = Math.Max(2, value); if (_snapManager != null) _snapManager.GridSize = value; Invalidate(); }
        }

        public ShapeManager ShapeManager => _shapeManager;
        public MouseController MouseController => _mouseController;
        public FillManager FillManager => _fillManager;
        public SnapManager SnapManager => _snapManager;
        public Size CanvasSize => _canvasSize;
        public AlgorithmVisualizer Visualizer { get => _viz; set => _viz = value; }

        public event EventHandler<PointF> MousePositionChanged;
        public event EventHandler<float> ZoomChanged;
        public event EventHandler<string> ContextAction;
        public event EventHandler<Shape> ShapeSelected;
        public event EventHandler<Shape> ShapeDoubleClicked;
        public event EventHandler<string> FillContextAction;
        public event EventHandler<Color> ColorPicked;
        public event EventHandler<PointF> TextInsertRequested;

        public CanvasControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.DoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable |
                     ControlStyles.StandardClick, true);
            BackColor = ThemeManager.CanvasBackground;
            Cursor = Cursors.Cross;
            _canvasRenderer = new CanvasRenderer();
            _snapManager = new SnapManager();
            InitializeContextMenu();
        }

        private void InitializeContextMenu()
        {
            _contextMenu = new ContextMenuStrip();
            _contextMenu.Renderer = new DarkMenuRenderer();
            _contextMenu.BackColor = ThemeManager.Panel;
            _contextMenu.ForeColor = ThemeManager.Text;
            _contextMenu.Font = ThemeManager.FontRegular;
            _contextMenu.ShowImageMargin = false;

            var copyItem = new ToolStripMenuItem("Copy") { ShortcutKeys = Keys.Control | Keys.C };
            copyItem.Click += (s, e) => ContextAction?.Invoke(this, "Copy");

            var cutItem = new ToolStripMenuItem("Cut") { ShortcutKeys = Keys.Control | Keys.X };
            cutItem.Click += (s, e) => ContextAction?.Invoke(this, "Cut");

            var pasteItem = new ToolStripMenuItem("Paste") { ShortcutKeys = Keys.Control | Keys.V };
            pasteItem.Click += (s, e) => ContextAction?.Invoke(this, "Paste");

            var duplicateItem = new ToolStripMenuItem("Duplicate") { ShortcutKeys = Keys.Control | Keys.D };
            duplicateItem.Click += (s, e) => ContextAction?.Invoke(this, "Duplicate");

            _contextMenu.Items.AddRange(new ToolStripItem[] {
                copyItem, cutItem, pasteItem, duplicateItem,
                new ToolStripSeparator(),
            });

            var bringFront = new ToolStripMenuItem("Bring to Front");
            bringFront.Click += (s, e) => ContextAction?.Invoke(this, "BringToFront");

            var sendBack = new ToolStripMenuItem("Send to Back");
            sendBack.Click += (s, e) => ContextAction?.Invoke(this, "SendToBack");

            _contextMenu.Items.AddRange(new ToolStripItem[] { bringFront, sendBack, new ToolStripSeparator() });

            var deleteItem = new ToolStripMenuItem("Delete") { ShortcutKeys = Keys.Delete };
            deleteItem.Click += (s, e) => ContextAction?.Invoke(this, "Delete");

            var propertiesItem = new ToolStripMenuItem("Properties");
            propertiesItem.Click += (s, e) => ContextAction?.Invoke(this, "Properties");

            var boundaryFillItem = new ToolStripMenuItem("Boundary Fill");
            boundaryFillItem.Click += (s, e) => FillContextAction?.Invoke(this, "BoundaryFill");

            var floodFillItem = new ToolStripMenuItem("Flood Fill");
            floodFillItem.Click += (s, e) => FillContextAction?.Invoke(this, "FloodFill");

            _contextMenu.Items.AddRange(new ToolStripItem[] { deleteItem, propertiesItem, new ToolStripSeparator(), boundaryFillItem, floodFillItem });
        }

        public void Initialize(ShapeManager shapeManager, ToolManager toolManager)
        {
            _shapeManager = shapeManager;
            _toolManager = toolManager;
            _fillManager = new FillManager();
            _fillManager.InitializeLayer(_canvasSize.Width, _canvasSize.Height);
            _mouseController = new MouseController(shapeManager);
            _mouseController.ShapeCreated += OnShapeCreated;
            _mouseController.CursorChanged += OnCursorChanged;
            _mouseController.ColorPicked += (s, color) => ColorPicked?.Invoke(this, color);
            _mouseController.TextInsertRequested += (s, point) => TextInsertRequested?.Invoke(this, point);
            _mouseController.SelectionManager.ShapeSelected += (s, shape) => ShapeSelected?.Invoke(this, shape);
            _mouseController.SelectionManager.ShapeDeselected += (s, e) => ShapeSelected?.Invoke(this, null);
            _mouseController.TransformManager.TransformChanged += (s, e) => Invalidate();
        }

        public void CenterCanvas()
        {
            int rulerW = _showRulers ? ThemeManager.RulerSize : 0;
            int rulerH = _showRulers ? ThemeManager.RulerSize : 0;
            _panOffset = new PointF(
                (ClientSize.Width - _canvasSize.Width * _zoom) / 2f - rulerW,
                (ClientSize.Height - _canvasSize.Height * _zoom) / 2f - rulerH);
            Invalidate();
        }

        public void ZoomToFit()
        {
            if (ClientSize.Width == 0 || ClientSize.Height == 0) return;
            int rulerW = _showRulers ? ThemeManager.RulerSize : 0;
            int rulerH = _showRulers ? ThemeManager.RulerSize : 0;
            float scaleX = (float)(ClientSize.Width - rulerW * 2) / _canvasSize.Width;
            float scaleY = (float)(ClientSize.Height - rulerH * 2) / _canvasSize.Height;
            _zoom = Math.Min(scaleX, scaleY);
            _panOffset = new PointF(
                (ClientSize.Width - _canvasSize.Width * _zoom) / 2f - rulerW,
                (ClientSize.Height - _canvasSize.Height * _zoom) / 2f - rulerH);
            ZoomChanged?.Invoke(this, _zoom);
            Invalidate();
        }

        public void ZoomToPreset(float preset)
        {
            if (ClientSize.Width == 0 || ClientSize.Height == 0) return;
            int rulerW = _showRulers ? ThemeManager.RulerSize : 0;
            int rulerH = _showRulers ? ThemeManager.RulerSize : 0;
            Rectangle oldCanvasRect = CanvasRect;
            float mouseRatioX = 0.5f;
            float mouseRatioY = 0.5f;
            float oldZoom = _zoom;
            _zoom = Math.Max(0.05f, Math.Min(10f, preset));
            _panOffset.X -= mouseRatioX * _canvasSize.Width * (_zoom - oldZoom);
            _panOffset.Y -= mouseRatioY * _canvasSize.Height * (_zoom - oldZoom);
            ZoomChanged?.Invoke(this, _zoom);
            Invalidate();
        }

        public void ZoomIn()
        {
            float newZoom = _zoom * 1.25f;
            for (int i = 0; i < ZoomPresets.Length; i++)
            {
                if (ZoomPresets[i] > _zoom + 0.01f)
                {
                    newZoom = ZoomPresets[i];
                    break;
                }
            }
            Zoom = Math.Min(newZoom, 10f);
        }

        public void ZoomOut()
        {
            float newZoom = _zoom / 1.25f;
            for (int i = ZoomPresets.Length - 1; i >= 0; i--)
            {
                if (ZoomPresets[i] < _zoom - 0.01f)
                {
                    newZoom = ZoomPresets[i];
                    break;
                }
            }
            Zoom = Math.Max(newZoom, 0.05f);
        }

        public void ClearGuides()
        {
            _activeGuides.Clear();
            Invalidate();
        }

        private Rectangle CanvasRect
        {
            get
            {
                int rulerW = _showRulers ? ThemeManager.RulerSize : 0;
                int rulerH = _showRulers ? ThemeManager.RulerSize : 0;
                int x = rulerW + (int)_panOffset.X;
                int y = rulerH + (int)_panOffset.Y;
                int w = (int)(_canvasSize.Width * _zoom);
                int h = (int)(_canvasSize.Height * _zoom);
                return new Rectangle(x, y, w, h);
            }
        }

        public PointF ScreenToCanvas(Point screenPoint)
        {
            var cr = CanvasRect;
            float cx = (screenPoint.X - cr.X) / _zoom;
            float cy = (screenPoint.Y - cr.Y) / _zoom;
            return new PointF(cx, cy);
        }

        public Point CanvasToScreen(PointF canvasPoint)
        {
            var cr = CanvasRect;
            int sx = (int)(canvasPoint.X * _zoom + cr.X);
            int sy = (int)(canvasPoint.Y * _zoom + cr.Y);
            return new Point(sx, sy);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            if (e.Button == MouseButtons.Right)
            {
                _rightClickCanvasPoint = ScreenToCanvas(e.Location);
                var hit = _shapeManager?.GetShapeAt(_rightClickCanvasPoint);
                if (hit != null && _mouseController != null)
                    _mouseController.SelectionManager.Select(hit);
                _contextMenu.Show(this, e.Location);
                return;
            }

            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && _isSpaceDown))
            {
                _isPanning = true;
                _lastMousePos = e.Location;
                Cursor = Cursors.SizeAll;
                return;
            }

            if (e.Button == MouseButtons.Left && _toolManager != null && _mouseController != null)
            {
                var canvasPoint = ScreenToCanvas(e.Location);
                _mouseController.OnMouseDown(canvasPoint, ModifierKeys, _toolManager.CurrentTool);
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var canvasPoint = ScreenToCanvas(e.Location);
            MousePositionChanged?.Invoke(this, canvasPoint);

            if (_isPanning)
            {
                _panOffset.X += e.Location.X - _lastMousePos.X;
                _panOffset.Y += e.Location.Y - _lastMousePos.Y;
                _lastMousePos = e.Location;
                Invalidate();
                return;
            }

            if (_mouseController != null)
            {
                bool shouldUpdate = _mouseController.IsDrawing || _mouseController.IsInteracting ||
                                    (_toolManager != null && (_toolManager.CurrentTool == ToolType.Select ||
                                     _toolManager.CurrentTool == ToolType.Eraser ||
                                     _toolManager.CurrentTool == ToolType.ColorPicker));
                if (shouldUpdate)
                {
                    _mouseController.OnMouseMove(canvasPoint, ModifierKeys);
                    Invalidate();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isPanning)
            {
                _isPanning = false;
                Cursor = Cursors.Cross;
                return;
            }

            if (e.Button == MouseButtons.Left && _mouseController != null)
            {
                var canvasPoint = ScreenToCanvas(e.Location);
                _mouseController.OnMouseUp(canvasPoint, ModifierKeys);
                Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && _mouseController != null)
            {
                var canvasPoint = ScreenToCanvas(e.Location);
                bool handled = _mouseController.OnDoubleClick(canvasPoint);
                if (!handled && _toolManager != null && _toolManager.CurrentTool == ToolType.Select)
                {
                    var sel = _mouseController.SelectionManager.SelectedShape;
                    if (sel != null)
                    {
                        ShapeDoubleClicked?.Invoke(this, sel);
                    }
                }
                Invalidate();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Space && !_isSpaceDown)
            {
                _isSpaceDown = true;
                Cursor = Cursors.SizeAll;
                e.Handled = true;
                return;
            }

            if (_mouseController == null || _shapeManager == null) return;

            var sel = _mouseController.SelectionManager.SelectedShape;
            float nudge = e.Shift ? 10f : 1f;

            switch (e.KeyCode)
            {
                case Keys.Left:
                    if (sel != null) { sel.Bounds = new RectangleF(sel.Bounds.X - nudge, sel.Bounds.Y, sel.Bounds.Width, sel.Bounds.Height); Invalidate(); }
                    break;
                case Keys.Right:
                    if (sel != null) { sel.Bounds = new RectangleF(sel.Bounds.X + nudge, sel.Bounds.Y, sel.Bounds.Width, sel.Bounds.Height); Invalidate(); }
                    break;
                case Keys.Up:
                    if (sel != null) { sel.Bounds = new RectangleF(sel.Bounds.X, sel.Bounds.Y - nudge, sel.Bounds.Width, sel.Bounds.Height); Invalidate(); }
                    break;
                case Keys.Down:
                    if (sel != null) { sel.Bounds = new RectangleF(sel.Bounds.X, sel.Bounds.Y + nudge, sel.Bounds.Width, sel.Bounds.Height); Invalidate(); }
                    break;
                case Keys.Escape:
                    _mouseController.SelectionManager.ClearAll();
                    ClearGuides();
                    Invalidate();
                    break;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Space)
            {
                _isSpaceDown = false;
                if (!_isPanning)
                    Cursor = Cursors.Cross;
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            try
            {
                Graphics g = e.Graphics;
                if (g == null) return;
                g.Clear(ThemeManager.CanvasBackground);

                var canvasRect = CanvasRect;
                if (canvasRect.Width <= 0 || canvasRect.Height <= 0) return;

                ThemeManager.DrawShadow(g, canvasRect, 10);

                g.SetClip(canvasRect);

                using (var whiteBrush = new SolidBrush(Color.White))
                    g.FillRectangle(whiteBrush, canvasRect);

                if (_showGrid)
                    DrawGrid(g, canvasRect);

                if (_mouseController != null && _canvasRenderer != null && _shapeManager != null)
                {
                    g.TranslateTransform(canvasRect.X, canvasRect.Y);
                    g.ScaleTransform(_zoom, _zoom);
                    g.SetClip(new RectangleF(0, 0, _canvasSize.Width, _canvasSize.Height));

                    if (_fillManager != null && _fillManager.HasFillLayer)
                        _fillManager.RenderFillLayer(g, new Rectangle(0, 0, _canvasSize.Width, _canvasSize.Height), _zoom);

                    _canvasRenderer.Render(g, _shapeManager, _mouseController.PreviewShape,
                        _mouseController.PolygonVertices, _mouseController.SelectionManager,
                        _mouseController.HoveredHandle);

                    if (_viz != null && _viz.ShowSteps && _viz.Mode != VisualizationMode.None)
                    {
                        var canvasBounds = new Rectangle(0, 0, _canvasSize.Width, _canvasSize.Height);
                        _viz.RenderCanvasOverlay(g, _zoom, canvasBounds);
                    }

                    g.ResetTransform();
                }

                g.ResetClip();

                DrawSnapGuides(g, canvasRect);

                using (var borderPen = new Pen(ThemeManager.Border))
                    g.DrawRectangle(borderPen, canvasRect.X - 1, canvasRect.Y - 1, canvasRect.Width + 1, canvasRect.Height + 1);

                if (_showRulers)
                    DrawRulers(g, canvasRect);

                DrawScrollBars(g, canvasRect);

                if (_viz != null && _viz.ShowSteps && _viz.InstructorMode && _viz.Mode != VisualizationMode.None)
                {
                    string text = _viz.GetInstructorText();
                    if (text != null)
                    {
                        using var font = new Font("Segoe UI", 9f, FontStyle.Bold);
                        using var bg = new SolidBrush(Color.FromArgb(200, 30, 34, 42));
                        using var fg = new SolidBrush(Color.FromArgb(230, 200, 200, 200));
                        SizeF sz = g.MeasureString(text, font, Width - 40);
                        int bx = 12;
                        int by = Height - (int)sz.Height - 20;
                        var bgRect = new Rectangle(bx - 6, by - 4, (int)sz.Width + 12, (int)sz.Height + 8);
                        g.FillRectangle(bg, bgRect);
                        g.DrawRectangle(Pens.DimGray, bgRect);
                        g.DrawString(text, font, fg, bx, by);
                    }
                }
            }
            catch
            {
            }
        }

        private void DrawSnapGuides(Graphics g, Rectangle canvasRect)
        {
            if (_activeGuides == null || _activeGuides.Count == 0) return;

            using (Pen guidePen = new Pen(Color.DodgerBlue, 1))
            {
                guidePen.DashStyle = DashStyle.Dash;
                guidePen.DashPattern = new float[] { 4, 4 };

                foreach (var guide in _activeGuides)
                {
                    float sx = canvasRect.X + guide.Start.X * _zoom;
                    float sy = canvasRect.Y + guide.Start.Y * _zoom;
                    float ex = canvasRect.X + guide.End.X * _zoom;
                    float ey = canvasRect.Y + guide.End.Y * _zoom;
                    g.DrawLine(guidePen, sx, sy, ex, ey);
                }
            }
        }

        private void DrawGrid(Graphics g, Rectangle canvasRect)
        {
            if (_zoom < 0.15f) return;
            using var gridPen = new Pen(Color.FromArgb(15, Color.Black));
            float step = _gridSize * _zoom;
            if (step < 4) return;
            float startX = canvasRect.X + (_panOffset.X % step);
            float startY = canvasRect.Y + (_panOffset.Y % step);
            for (float x = startX; x < canvasRect.Right; x += step)
                g.DrawLine(gridPen, x, canvasRect.Top, x, canvasRect.Bottom);
            for (float y = startY; y < canvasRect.Bottom; y += step)
                g.DrawLine(gridPen, canvasRect.Left, y, canvasRect.Right, y);
        }

        private void DrawRulers(Graphics g, Rectangle canvasRect)
        {
            if (g == null || canvasRect.Width <= 0 || canvasRect.Height <= 0) return;

            int size = ThemeManager.RulerSize;
            if (size <= 0) return;

            using var bgBrush = new SolidBrush(ThemeManager.RulerBackground);
            using var textBrush = new SolidBrush(ThemeManager.RulerTextColor);
            using var tickPen = new Pen(ThemeManager.RulerTextColor);
            Font font = ThemeManager.RulerFont;
            if (font == null) return;

            g.FillRectangle(bgBrush, 0, 0, Width, size);
            g.FillRectangle(bgBrush, 0, 0, size, Height);

            float step = 50 * _zoom;
            if (step < 20) step = 100 * _zoom;
            if (step < 10) step = 200 * _zoom;
            if (step <= 0) step = 1;

            for (float x = canvasRect.X; x < canvasRect.Right; x += step)
            {
                int canvasX = (int)((x - canvasRect.X) / _zoom);
                if (canvasX >= 0 && canvasX <= _canvasSize.Width)
                {
                    g.DrawLine(tickPen, x, size - 8, x, size);
                    string label = canvasX.ToString();
                    SizeF sz = g.MeasureString(label, font);
                    if (sz.Width > 0 && sz.Height > 0)
                        g.DrawString(label, font, textBrush, x - sz.Width / 2, size - sz.Height);
                }
            }

            for (float y = canvasRect.Y; y < canvasRect.Bottom; y += step)
            {
                int canvasY = (int)((y - canvasRect.Y) / _zoom);
                if (canvasY >= 0 && canvasY <= _canvasSize.Height)
                {
                    g.DrawLine(tickPen, size - 8, y, size, y);
                    string label = canvasY.ToString();
                    SizeF sz = g.MeasureString(label, font);
                    if (sz.Width > 0 && sz.Height > 0)
                        g.DrawString(label, font, textBrush, 2, y - sz.Height / 2);
                }
            }

            using var borderPen = new Pen(ThemeManager.RulerTickPen, 1);
            g.DrawLine(borderPen, size, 0, size, Height);
            g.DrawLine(borderPen, 0, size, Width, size);
        }

        private void DrawScrollBars(Graphics g, Rectangle canvasRect)
        {
            int rulerSize = _showRulers ? ThemeManager.RulerSize : 0;
            int barSize = 6;

            int canvasScreenW = (int)(_canvasSize.Width * _zoom);
            int canvasScreenH = (int)(_canvasSize.Height * _zoom);
            int viewW = Width - rulerSize;
            int viewH = Height - rulerSize;

            bool needHBar = canvasScreenW > viewW;
            bool needVBar = canvasScreenH > viewH;

            using var hBarBrush = new SolidBrush(ThemeManager.ScrollBarThumb);

            if (needHBar)
            {
                float hRatio = (float)viewW / canvasScreenW;
                int hBarW = Math.Max(20, (int)(viewW * hRatio));
                float panRatio = -_panOffset.X / Math.Max(1, canvasScreenW - viewW);
                int maxOffset = canvasScreenW - viewW;
                int hBarX = rulerSize;
                if (maxOffset > 0)
                    hBarX = rulerSize + (int)(-_panOffset.X / maxOffset * (viewW - hBarW));
                hBarX = Math.Max(rulerSize, Math.Min(rulerSize + viewW - hBarW, hBarX));

                using var hBarPath = ThemeManager.GetRoundedPath(new Rectangle(hBarX, Height - barSize - 1, hBarW, barSize), 3);
                g.FillPath(hBarBrush, hBarPath);
            }

            if (needVBar)
            {
                float vRatio = (float)viewH / canvasScreenH;
                int vBarH = Math.Max(20, (int)(viewH * vRatio));
                float panRatio = -_panOffset.Y / Math.Max(1, canvasScreenH - viewH);
                int maxOffset = canvasScreenH - viewH;
                int vBarY = rulerSize;
                if (maxOffset > 0)
                    vBarY = rulerSize + (int)(-_panOffset.Y / maxOffset * (viewH - vBarH));
                vBarY = Math.Max(rulerSize, Math.Min(rulerSize + viewH - vBarH, vBarY));

                using var vBarPath = ThemeManager.GetRoundedPath(new Rectangle(Width - barSize - 1, vBarY, barSize, vBarH), 3);
                g.FillPath(hBarBrush, vBarPath);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float oldZoom = _zoom;
            if (e.Delta > 0)
                _zoom = Math.Min(_zoom * 1.2f, 10f);
            else
                _zoom = Math.Max(_zoom / 1.2f, 0.05f);

            var cr = CanvasRect;
            float mouseXRatio = (float)(e.X - cr.X) / (cr.Width);
            float mouseYRatio = (float)(e.Y - cr.Y) / (cr.Height);
            _panOffset.X -= mouseXRatio * _canvasSize.Width * (_zoom - oldZoom);
            _panOffset.Y -= mouseYRatio * _canvasSize.Height * (_zoom - oldZoom);

            ZoomChanged?.Invoke(this, _zoom);
            Invalidate();
        }

        private void OnShapeCreated(object sender, Shape shape)
        {
            Invalidate();
        }

        private void OnCursorChanged(object sender, Cursor cursor)
        {
            Cursor = cursor;
        }

        private class DarkMenuRenderer : ToolStripProfessionalRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using var brush = new SolidBrush(ThemeManager.Panel);
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                Rectangle rc = new Rectangle(Point.Empty, e.Item.Size);
                if (e.Item.Selected)
                {
                    using var brush = new SolidBrush(ThemeManager.Hover);
                    e.Graphics.FillRectangle(brush, rc);
                }
                else
                {
                    using var brush = new SolidBrush(ThemeManager.Panel);
                    e.Graphics.FillRectangle(brush, rc);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Selected ? Color.White : ThemeManager.Text;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using var pen = new Pen(ThemeManager.Separator);
                int y = e.Item.Height / 2;
                e.Graphics.DrawLine(pen, 0, y, e.Item.Width, y);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using var pen = new Pen(ThemeManager.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            }
        }
    }
}
