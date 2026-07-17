using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Models;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.UI
{
    public class RightPanel : Control
    {
        private int _selectedTab = 0;
        private string[] _tabs = { "Layers", "Properties", "Colors", "Transform", "Guide" };
        private int _hoverTab = -1;
        private List<Layer> _layers = new List<Layer>();
        private int _selectedLayerIndex = -1;
        private int _hoverLayerIndex = -1;
        private int _scrollOffset = 0;
        private int _guideScrollOffset = 0;
        private bool _guideExpanded = true;

        private TextBox _propX, _propY, _propW, _propH, _propRotation, _propScale, _propOpacity;
        private TextBox _propStrokeWidth, _propShearX, _propShearY;
        private TextBox _propTextContent;
        private Rectangle _propFillSwatch;
        private Rectangle _propStrokeSwatch;
        private Rectangle _propTextColorSwatch;
        private bool _initializedInputs = false;
        private Shape _selectedShape;
        private bool _suppressPropertyUpdate;

        private Color _primaryColor = Color.FromArgb(255, Color.DodgerBlue);
        private Color _borderColor = Color.Black;
        private RectangleF _originalBounds;
        private float _originalRotation;
        private float _originalScale;

        public event EventHandler<Color> PrimaryColorChanged;
        public event EventHandler<Color> BorderColorChanged;
        public event EventHandler OpenFillColorPicker;
        public event EventHandler OpenStrokeColorPicker;
        public event EventHandler OpenTextColorPicker;
        public event EventHandler EditTextRequested;

        private const int LAYER_ITEM_HEIGHT = 34;
        private const int PROPERTY_ROW_HEIGHT = 30;
        private const int PROPERTY_LABEL_WIDTH = 80;
        private const int PROPERTY_INPUT_HEIGHT = 22;
        private const int SECTION_PADDING = 10;

        public event EventHandler<int> LayerSelected;
        public event EventHandler LayerAdded;
        public event EventHandler LayerDeleted;
        public event EventHandler<Guid?> LayerDeletedWithShape;
        public event EventHandler<string> LayerVisibilityToggled;
        public event EventHandler<string> LayerLockToggled;
        public event EventHandler<string> LayerRenamed;
        public event EventHandler<Shape> ShapePropertyChanged;
        public event EventHandler<Guid> ShapeLayerSelected;

        private System.Windows.Forms.Timer _propDebounceTimer;

        private ColorHistory _colorHistory;

        public RightPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = ThemeManager.RightPanelWidth;
            BackColor = ThemeManager.Panel;
            _colorHistory = new ColorHistory();

            _layers.Add(new Layer("Background"));
            _layers.Add(new Layer("Layer 1"));
            _selectedLayerIndex = 1;
        }

        public void SetColorHistory(ColorHistory history) { _colorHistory = history; }

        public void AddShapeLayer(string name, Guid? shapeId = null)
        {
            var shapeLayer = new Layer(name);
            shapeLayer.ShapeId = shapeId;
            _layers.Add(shapeLayer);
            _selectedLayerIndex = _layers.Count - 1;
            Invalidate();
        }

        public void RemoveShapeLayer(int index)
        {
            if (index > 0 && index < _layers.Count)
            {
                _layers.RemoveAt(index);
                _selectedLayerIndex = Math.Min(_selectedLayerIndex, _layers.Count - 1);
                Invalidate();
            }
        }

        public void SelectShape(Shape shape)
        {
            _selectedShape = shape;
            if (shape != null)
            {
                _originalBounds = shape.Bounds;
                _originalRotation = shape.Rotation;
                _originalScale = shape.Scale;
                PopulateProperties(shape);
                if (_selectedShape != null)
                {
                    _primaryColor = _selectedShape.FillColor;
                    _borderColor = _selectedShape.StrokeColor;
                }
            }
            Invalidate();
        }

        public void SwitchToTab(int tabIndex)
        {
            if (tabIndex >= 0 && tabIndex < _tabs.Length)
            {
                _selectedTab = tabIndex;
                HidePropertyInputs();
                if (_selectedTab == 1 && _selectedShape != null) PopulateProperties(_selectedShape);
                Invalidate();
            }
        }

        public void SelectLayerByShape(Shape shape)
        {
            if (shape == null)
            {
                _selectedLayerIndex = -1;
                Invalidate();
                return;
            }
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                if (_layers[i].ShapeId.HasValue && _layers[i].ShapeId.Value == shape.Id)
                {
                    _selectedLayerIndex = i;
                    Invalidate();
                    return;
                }
            }
        }

        public void SyncLayersFromShapes(IReadOnlyList<Shape> shapes)
        {
            var shapeIds = new HashSet<Guid>();
            foreach (var s in shapes) shapeIds.Add(s.Id);

            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                if (_layers[i].ShapeId.HasValue)
                {
                    if (!shapeIds.Contains(_layers[i].ShapeId.Value))
                        _layers.RemoveAt(i);
                }
            }
            Invalidate();
        }

        public void RebuildLayersFromShapes(List<Shape> shapes)
        {
            _layers.Clear();
            _layers.Add(new Layer("Background"));
            foreach (var shape in shapes)
            {
                var layer = new Layer($"{shape.Type} {_layers.Count}");
                layer.ShapeId = shape.Id;
                _layers.Add(layer);
            }
            _selectedLayerIndex = _layers.Count - 1;
            Invalidate();
        }

        public void LinkShapeToLayer(Shape shape, int layerIndex)
        {
            if (layerIndex >= 0 && layerIndex < _layers.Count && shape != null)
                _layers[layerIndex].Shapes.Add(shape);
        }

        private void EnsureInputControls()
        {
            if (_initializedInputs || Parent == null) return;
            _initializedInputs = true;

            _propX = CreatePropertyInput();
            _propY = CreatePropertyInput();
            _propW = CreatePropertyInput();
            _propH = CreatePropertyInput();
            _propRotation = CreatePropertyInput();
            _propScale = CreatePropertyInput();
            _propOpacity = CreatePropertyInput();
            _propStrokeWidth = CreatePropertyInput();
            _propShearX = CreatePropertyInput();
            _propShearY = CreatePropertyInput();
            _propTextContent = CreatePropertyInput();

            _propX.Text = "0"; _propY.Text = "0"; _propW.Text = "100";
            _propH.Text = "100"; _propRotation.Text = "0"; _propScale.Text = "1.0";
            _propOpacity.Text = "100%"; _propStrokeWidth.Text = "1";
            _propShearX.Text = "0"; _propShearY.Text = "0"; _propTextContent.Text = "";

            foreach (var tb in new[] { _propX, _propY, _propW, _propH, _propRotation, _propScale, _propOpacity, _propStrokeWidth, _propShearX, _propShearY })
            {
                tb.Leave += PropertyInput_Leave;
                tb.TextChanged += PropertyInput_TextChanged;
                tb.KeyDown += PropertyInput_KeyDown;
            }

            _propTextContent.Leave += PropertyInput_Leave;
            _propTextContent.TextChanged += PropertyInput_TextChanged;
            _propTextContent.KeyDown += PropertyInput_KeyDown;
        }

        private TextBox CreatePropertyInput()
        {
            TextBox tb = new TextBox();
            tb.BackColor = ThemeManager.InputBg;
            tb.ForeColor = ThemeManager.Text;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = ThemeManager.FontSmall;
            tb.Size = new Size(80, PROPERTY_INPUT_HEIGHT);
            tb.Visible = false;
            tb.TextAlign = HorizontalAlignment.Left;
            Controls.Add(tb);
            return tb;
        }

        private void PopulateProperties(Shape shape)
        {
            if (shape == null || _suppressPropertyUpdate) return;
            _suppressPropertyUpdate = true;
            _propX.Text = ((int)shape.Bounds.X).ToString();
            _propY.Text = ((int)shape.Bounds.Y).ToString();
            _propW.Text = ((int)shape.Bounds.Width).ToString();
            _propH.Text = ((int)shape.Bounds.Height).ToString();
            _propRotation.Text = ((int)shape.Rotation).ToString();
            _propScale.Text = shape.Scale.ToString("F2");
            _propOpacity.Text = ((int)(shape.Opacity * 100)).ToString() + "%";
            _propStrokeWidth.Text = shape.StrokeWidth.ToString("F1");
            _propShearX.Text = shape.ShearX.ToString("F2");
            _propShearY.Text = shape.ShearY.ToString("F2");
            if (shape is TextShape ts) _propTextContent.Text = ts.Content;
            _primaryColor = shape.FillColor;
            _borderColor = shape.StrokeColor;
            _suppressPropertyUpdate = false;
        }

        private void PropertyInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { ApplyPropertyInput(sender); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { if (_selectedShape != null) PopulateProperties(_selectedShape); e.SuppressKeyPress = true; }
        }

        private void PropertyInput_Leave(object sender, EventArgs e) { ApplyPropertyInput(sender); }

        private void PropertyInput_TextChanged(object sender, EventArgs e)
        {
            if (_suppressPropertyUpdate) return;
            _propDebounceTimer?.Stop();
            _propDebounceTimer?.Dispose();
            _propDebounceTimer = new System.Windows.Forms.Timer { Interval = 300 };
            _propDebounceTimer.Tick += (s, args) => { _propDebounceTimer.Stop(); _propDebounceTimer.Dispose(); _propDebounceTimer = null; ApplyPropertyInput(sender); };
            _propDebounceTimer.Start();
        }

        private void ApplyPropertyInput(object sender)
        {
            if (_selectedShape == null || _suppressPropertyUpdate) return;
            _suppressPropertyUpdate = true;

            if (sender == _propX && float.TryParse(_propX.Text, out float nx))
                _selectedShape.Bounds = new RectangleF(nx, _selectedShape.Bounds.Y, _selectedShape.Bounds.Width, _selectedShape.Bounds.Height);
            else if (sender == _propY && float.TryParse(_propY.Text, out float ny))
                _selectedShape.Bounds = new RectangleF(_selectedShape.Bounds.X, ny, _selectedShape.Bounds.Width, _selectedShape.Bounds.Height);
            else if (sender == _propW && float.TryParse(_propW.Text, out float nw) && nw > 0)
                _selectedShape.Bounds = new RectangleF(_selectedShape.Bounds.X, _selectedShape.Bounds.Y, nw, _selectedShape.Bounds.Height);
            else if (sender == _propH && float.TryParse(_propH.Text, out float nh) && nh > 0)
                _selectedShape.Bounds = new RectangleF(_selectedShape.Bounds.X, _selectedShape.Bounds.Y, _selectedShape.Bounds.Width, nh);
            else if (sender == _propRotation && float.TryParse(_propRotation.Text, out float rot))
                _selectedShape.Rotation = rot;
            else if (sender == _propScale && float.TryParse(_propScale.Text, out float sc) && sc > 0)
            {
                float ratio = sc / (_selectedShape.Scale > 0 ? _selectedShape.Scale : 1.0f);
                _selectedShape.Bounds = new RectangleF(_selectedShape.Bounds.X, _selectedShape.Bounds.Y, _selectedShape.Bounds.Width * ratio, _selectedShape.Bounds.Height * ratio);
                _selectedShape.Scale = sc;
            }
            else if (sender == _propOpacity)
            {
                string val = _propOpacity.Text.Replace("%", "");
                if (float.TryParse(val, out float op)) _selectedShape.Opacity = Math.Max(0, Math.Min(1, op / 100f));
            }
            else if (sender == _propStrokeWidth && float.TryParse(_propStrokeWidth.Text, out float sw) && sw >= 0)
                _selectedShape.StrokeWidth = sw;
            else if (sender == _propShearX && float.TryParse(_propShearX.Text, out float shx))
                _selectedShape.ShearX = shx;
            else if (sender == _propShearY && float.TryParse(_propShearY.Text, out float shy))
                _selectedShape.ShearY = shy;
            else if (sender == _propTextContent && _selectedShape is TextShape textShape)
            {
                textShape.Content = _propTextContent.Text;
                textShape.RecalculateBoundsFromContent();
            }

            _suppressPropertyUpdate = false;
            ShapePropertyChanged?.Invoke(this, _selectedShape);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            EnsureInputControls();
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bg = new SolidBrush(ThemeManager.Panel))
                g.FillRectangle(bg, ClientRectangle);

            DrawTabs(g);
            HidePropertyInputs();

            switch (_selectedTab)
            {
                case 0: DrawLayersTab(g); break;
                case 1: DrawPropertiesTab(g); break;
                case 2: DrawColorsTab(g); break;
                case 3: DrawTransformTab(g); break;
                case 4: DrawGuideTab(g); break;
            }
        }

        private void DrawTabs(Graphics g)
        {
            int tabY = 0, tabH = ThemeManager.TabHeight;
            using (var bgBrush = new SolidBrush(ThemeManager.Background))
                g.FillRectangle(bgBrush, new Rectangle(0, tabY, Width, tabH));

            int padding = 8;
            int[] tabWidths = new int[_tabs.Length];
            int totalWidth = 0;
            using (Font tf = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                for (int i = 0; i < _tabs.Length; i++) { SizeF sz = g.MeasureString(_tabs[i], tf); tabWidths[i] = (int)sz.Width + padding * 2; totalWidth += tabWidths[i]; }
            if (totalWidth > Width) { float scale = (float)Width / totalWidth; for (int i = 0; i < _tabs.Length; i++) tabWidths[i] = (int)(tabWidths[i] * scale); }

            int x = 0;
            for (int i = 0; i < _tabs.Length; i++)
            {
                Rectangle tabRect = new Rectangle(x, tabY, tabWidths[i], tabH);
                if (i == _selectedTab)
                {
                    using (var brush = new SolidBrush(ThemeManager.Panel)) g.FillRectangle(brush, tabRect);
                    using (var pen = new Pen(ThemeManager.Accent, 2)) g.DrawLine(pen, tabRect.X + 4, tabRect.Bottom - 1, tabRect.Right - 4, tabRect.Bottom - 1);
                }
                else if (i == _hoverTab)
                {
                    using (var brush = new SolidBrush(ThemeManager.HoverSubtle)) g.FillRectangle(brush, tabRect);
                }
                Color tc = i == _selectedTab ? ThemeManager.Text : ThemeManager.TextDim;
                using (Font tf = new Font("Segoe UI", 8.5f, i == _selectedTab ? FontStyle.Bold : FontStyle.Regular))
                    TextRenderer.DrawText(g, _tabs[i], tf, tabRect, tc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += tabWidths[i];
            }
            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, 0, tabH, Width, tabH);
        }

        private int GetTabIndexAtX(int x)
        {
            int padding = 8;
            int[] tabWidths = new int[_tabs.Length];
            int totalWidth = 0;
            using (Font tf = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Graphics g = CreateGraphics())
            {
                for (int i = 0; i < _tabs.Length; i++)
                {
                    int tw = (int)g.MeasureString(_tabs[i], tf).Width + padding * 2;
                    tabWidths[i] = tw;
                    totalWidth += tw;
                }
                if (totalWidth > Width)
                {
                    float scale = (float)Width / totalWidth;
                    for (int i = 0; i < _tabs.Length; i++)
                        tabWidths[i] = (int)(tabWidths[i] * scale);
                }
            }
            int acc = 0;
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (x >= acc && x < acc + tabWidths[i]) return i;
                acc += tabWidths[i];
            }
            return -1;
        }

        private int GetContentStartY() { return ThemeManager.TabHeight + SECTION_PADDING; }
        private int GetContentWidth() { return Width - SECTION_PADDING * 2; }

        private void DrawLayersTab(Graphics g)
        {
            int startY = GetContentStartY();
            int cw = GetContentWidth();
            Rectangle addBtn = new Rectangle(SECTION_PADDING, startY, cw / 2 - 2, 26);
            Rectangle delBtn = new Rectangle(SECTION_PADDING + cw / 2 + 4, startY, cw / 2 - 2, 26);
            DrawPanelButton(g, addBtn, "+ Add");
            DrawPanelButton(g, delBtn, "- Delete");
            startY += 34;
            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 4;

            for (int i = 0; i < _layers.Count; i++)
            {
                int itemY = startY + i * LAYER_ITEM_HEIGHT - _scrollOffset;
                if (itemY + LAYER_ITEM_HEIGHT < startY - 10 || itemY > Height) continue;
                bool isSel = i == _selectedLayerIndex, isHov = i == _hoverLayerIndex;
                Rectangle ir = new Rectangle(SECTION_PADDING, itemY, cw, LAYER_ITEM_HEIGHT - 2);

                if (isSel) { using (var p = ThemeManager.GetRoundedPath(ir, 4)) using (var b = new SolidBrush(ThemeManager.Accent)) g.FillPath(b, p); }
                else if (isHov) { using (var p = ThemeManager.GetRoundedPath(ir, 3)) using (var b = new SolidBrush(ThemeManager.HoverSubtle)) g.FillPath(b, p); }

                Rectangle eyeR = new Rectangle(ir.X + 6, ir.Y + 4, 20, 20);
                string eye = _layers[i].IsVisible ? "\u25C9" : "\u25CC";
                Color ec = _layers[i].IsVisible ? (isSel ? Color.White : ThemeManager.TextSecondary) : ThemeManager.TextMuted;
                using (var ef = new Font("Segoe UI Symbol", 10f)) TextRenderer.DrawText(g, eye, ef, eyeR, ec, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                Rectangle lockR = new Rectangle(ir.X + 26, ir.Y + 4, 20, 20);
                string lk = _layers[i].IsLocked ? "\u2611" : "";
                using (var lf = new Font("Segoe UI Symbol", 8f)) TextRenderer.DrawText(g, lk, lf, lockR, ec, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                Rectangle nmR = new Rectangle(ir.X + 48, ir.Y, ir.Width - 54, ir.Height);
                TextRenderer.DrawText(g, _layers[i].Name, ThemeManager.FontRegular, nmR, isSel ? Color.White : ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }

        private void DrawPropertiesTab(Graphics g)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();
            int inputW = cw - PROPERTY_LABEL_WIDTH - 10;

            string header = _selectedShape != null ? _selectedShape.Type.ToString() : "No Selection";
            TextRenderer.DrawText(g, header, ThemeManager.FontBold, new Rectangle(SECTION_PADDING, startY, cw, 22),
                _selectedShape != null ? ThemeManager.Accent : ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            startY += 26;

            string[] labels = { "X", "Y", "Width", "Height", "Rotation", "Scale", "Opacity", "Stroke W.", "Shear X", "Shear Y" };
            TextBox[] inputs = { _propX, _propY, _propW, _propH, _propRotation, _propScale, _propOpacity, _propStrokeWidth, _propShearX, _propShearY };

            for (int i = 0; i < labels.Length; i++)
            {
                int ry = startY + i * PROPERTY_ROW_HEIGHT;
                TextRenderer.DrawText(g, labels[i], ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, ry, PROPERTY_LABEL_WIDTH, PROPERTY_ROW_HEIGHT),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                if (inputs[i] != null)
                {
                    inputs[i].Visible = true;
                    inputs[i].Location = new Point(SECTION_PADDING + PROPERTY_LABEL_WIDTH + 4, ry + (PROPERTY_ROW_HEIGHT - PROPERTY_INPUT_HEIGHT) / 2);
                    inputs[i].Size = new Size(inputW, PROPERTY_INPUT_HEIGHT);
                }
            }
            startY += labels.Length * PROPERTY_ROW_HEIGHT;

            if (_selectedShape is TextShape textSel)
            {
                int textLabelW = 80;
                int textInputW = cw - textLabelW - 10;

                TextRenderer.DrawText(g, "Content", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, textLabelW, PROPERTY_ROW_HEIGHT),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                _propTextContent.Visible = true;
                _propTextContent.Location = new Point(SECTION_PADDING + textLabelW + 4, startY + (PROPERTY_ROW_HEIGHT - PROPERTY_INPUT_HEIGHT) / 2);
                _propTextContent.Size = new Size(textInputW, PROPERTY_INPUT_HEIGHT);
                startY += PROPERTY_ROW_HEIGHT;

                string fontStyle = textSel.FontStyle == FontStyle.Regular ? "Regular" :
                    textSel.FontStyle.ToString().Replace(", ", " + ");
                TextRenderer.DrawText(g, "Font", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, textLabelW, PROPERTY_ROW_HEIGHT),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, $"{textSel.FontFamily}, {textSel.FontSize:F0}pt, {fontStyle}", ThemeManager.FontSmall,
                    new Rectangle(SECTION_PADDING + textLabelW + 4, startY, textInputW, PROPERTY_ROW_HEIGHT),
                    ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                startY += PROPERTY_ROW_HEIGHT;

                int textSwatchSize = 18;
                TextRenderer.DrawText(g, "Text Color", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, textLabelW, PROPERTY_ROW_HEIGHT),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                _propTextColorSwatch = new Rectangle(SECTION_PADDING + textLabelW + 4, startY + (PROPERTY_ROW_HEIGHT - textSwatchSize) / 2, textSwatchSize, textSwatchSize);
                using (var textClrBrush = new SolidBrush(textSel.TextColor))
                    g.FillRectangle(textClrBrush, _propTextColorSwatch);
                using (var textClrPen = new Pen(ThemeManager.Border))
                    g.DrawRectangle(textClrPen, _propTextColorSwatch);

                Rectangle editTextBtn = new Rectangle(SECTION_PADDING + textLabelW + textSwatchSize + 16, startY + 4, 60, 22);
                DrawPanelButton(g, editTextBtn, "Edit...");
                startY += PROPERTY_ROW_HEIGHT + 4;
            }
            else
            {
                _propTextContent.Visible = false;
            }

            int swatchSize = 18;
            int swatchGap = 4;

            int fillY = startY;
            TextRenderer.DrawText(g, "Fill Color", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, fillY, PROPERTY_LABEL_WIDTH, PROPERTY_ROW_HEIGHT),
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            _propFillSwatch = new Rectangle(SECTION_PADDING + PROPERTY_LABEL_WIDTH + 4, fillY + (PROPERTY_ROW_HEIGHT - swatchSize) / 2, swatchSize, swatchSize);
            using (var fillBrush = new SolidBrush(_selectedShape != null ? _selectedShape.FillColor : Color.Transparent))
                g.FillRectangle(fillBrush, _propFillSwatch);
            using (var fillPen = new Pen(ThemeManager.Border))
                g.DrawRectangle(fillPen, _propFillSwatch);
            startY += PROPERTY_ROW_HEIGHT + swatchGap;

            int strokeY = startY;
            TextRenderer.DrawText(g, "Stroke Color", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, strokeY, PROPERTY_LABEL_WIDTH, PROPERTY_ROW_HEIGHT),
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            _propStrokeSwatch = new Rectangle(SECTION_PADDING + PROPERTY_LABEL_WIDTH + 4, strokeY + (PROPERTY_ROW_HEIGHT - swatchSize) / 2, swatchSize, swatchSize);
            using (var strokeBrush = new SolidBrush(_selectedShape != null ? _selectedShape.StrokeColor : Color.Black))
                g.FillRectangle(strokeBrush, _propStrokeSwatch);
            using (var strokePen = new Pen(ThemeManager.Border))
                g.DrawRectangle(strokePen, _propStrokeSwatch);
            startY += PROPERTY_ROW_HEIGHT + swatchGap;

            if (_selectedShape != null)
            {
                int iy = startY + 4;
                string lk = _selectedShape.IsLocked ? "Locked" : "Unlocked";
                TextRenderer.DrawText(g, lk, ThemeManager.FontSmall, new Rectangle(SECTION_PADDING, iy, cw, 18),
                    _selectedShape.IsLocked ? ThemeManager.Warning : ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }

        private void DrawColorsTab(Graphics g)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();
            int swatchSize = 32;

            TextRenderer.DrawText(g, "Fill Color", ThemeManager.FontBold, new Rectangle(SECTION_PADDING, startY, cw, 20),
                ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            startY += 22;

            Rectangle fillRect = new Rectangle(SECTION_PADDING, startY, swatchSize, swatchSize);
            using (var b = new SolidBrush(_primaryColor)) { using (var p = ThemeManager.GetRoundedPath(fillRect, 4)) g.FillPath(b, p); }
            using (var bp = new Pen(ThemeManager.Accent, 2)) { using (var p = ThemeManager.GetRoundedPath(fillRect, 4)) g.DrawPath(bp, p); }
            TextRenderer.DrawText(g, "Fill", ThemeManager.FontSmall, new Rectangle(SECTION_PADDING, startY + swatchSize + 2, swatchSize, 14),
                ThemeManager.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

            Rectangle fillPickerBtn = new Rectangle(SECTION_PADDING + swatchSize + 8, startY + 4, 55, swatchSize - 8);
            DrawPanelButton(g, fillPickerBtn, "Pick...");
            startY += swatchSize + 20;

            TextRenderer.DrawText(g, "Stroke Color", ThemeManager.FontBold, new Rectangle(SECTION_PADDING, startY, cw, 20),
                ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            startY += 22;

            Rectangle strokeRect = new Rectangle(SECTION_PADDING, startY, swatchSize, swatchSize);
            using (var b = new SolidBrush(_borderColor)) { using (var p = ThemeManager.GetRoundedPath(strokeRect, 4)) g.FillPath(b, p); }
            using (var bp = new Pen(ThemeManager.Border)) { using (var p = ThemeManager.GetRoundedPath(strokeRect, 4)) g.DrawPath(bp, p); }
            TextRenderer.DrawText(g, "Stroke", ThemeManager.FontSmall, new Rectangle(SECTION_PADDING, startY + swatchSize + 2, swatchSize, 14),
                ThemeManager.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

            Rectangle strokePickerBtn = new Rectangle(SECTION_PADDING + swatchSize + 8, startY + 4, 55, swatchSize - 8);
            DrawPanelButton(g, strokePickerBtn, "Pick...");
            startY += swatchSize + 20;

            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 8;

            TextRenderer.DrawText(g, "Stroke Width", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, 100, 18),
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            string swText = _selectedShape != null ? _selectedShape.StrokeWidth.ToString("F1") : "1.0";
            TextRenderer.DrawText(g, swText, ThemeManager.FontSmall, new Rectangle(SECTION_PADDING + cw - 40, startY, 40, 18),
                ThemeManager.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            startY += 20;

            Rectangle swTrackBg = new Rectangle(SECTION_PADDING, startY, cw, 8);
            float swRatio = _selectedShape != null ? Math.Min(1f, _selectedShape.StrokeWidth / 10f) : 0.1f;
            Rectangle swTrackFill = new Rectangle(SECTION_PADDING, startY, (int)(cw * swRatio), 8);
            using (var p = ThemeManager.GetRoundedPath(swTrackBg, 3)) using (var b = new SolidBrush(ThemeManager.Background)) g.FillPath(b, p);
            using (var p = ThemeManager.GetRoundedPath(swTrackFill, 3)) using (var b = new SolidBrush(ThemeManager.Accent)) g.FillPath(b, p);
            int swThumbX = SECTION_PADDING + (int)(cw * swRatio) - 5;
            Rectangle swThumb = new Rectangle(swThumbX, startY - 3, 10, 12);
            using (var p = ThemeManager.GetRoundedPath(swThumb, 5)) using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
            using (var pp = new Pen(ThemeManager.Accent, 1)) { using (var p = ThemeManager.GetRoundedPath(swThumb, 5)) g.DrawPath(pp, p); }
            startY += 18;

            TextRenderer.DrawText(g, "Opacity", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, 100, 18),
                ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            string opText = _selectedShape != null ? ((int)(_selectedShape.Opacity * 100)).ToString() + "%" : "100%";
            TextRenderer.DrawText(g, opText, ThemeManager.FontSmall, new Rectangle(SECTION_PADDING + cw - 40, startY, 40, 18),
                ThemeManager.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            startY += 20;

            float opRatio = _selectedShape != null ? _selectedShape.Opacity : 1f;
            Rectangle opTrackBg = new Rectangle(SECTION_PADDING, startY, cw, 8);
            Rectangle opTrackFill = new Rectangle(SECTION_PADDING, startY, (int)(cw * opRatio), 8);
            using (var p = ThemeManager.GetRoundedPath(opTrackBg, 3)) using (var b = new SolidBrush(ThemeManager.Background)) g.FillPath(b, p);
            using (var p = ThemeManager.GetRoundedPath(opTrackFill, 3)) using (var b = new SolidBrush(ThemeManager.Accent)) g.FillPath(b, p);
            int opThumbX = SECTION_PADDING + (int)(cw * opRatio) - 5;
            Rectangle opThumb = new Rectangle(opThumbX, startY - 3, 10, 12);
            using (var p = ThemeManager.GetRoundedPath(opThumb, 5)) using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
            using (var pp = new Pen(ThemeManager.Accent, 1)) { using (var p = ThemeManager.GetRoundedPath(opThumb, 5)) g.DrawPath(pp, p); }
            startY += 20;

            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 8;

            TextRenderer.DrawText(g, "Palette", ThemeManager.FontBold, new Rectangle(SECTION_PADDING, startY, cw, 20),
                ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            startY += 22;

            Color[] palette = {
                Color.FromArgb(244, 67, 54), Color.FromArgb(233, 30, 99), Color.FromArgb(156, 39, 176),
                Color.FromArgb(103, 58, 183), Color.FromArgb(63, 81, 181), Color.FromArgb(33, 150, 243),
                Color.FromArgb(3, 169, 244), Color.FromArgb(0, 188, 212), Color.FromArgb(0, 150, 136),
                Color.FromArgb(76, 175, 80), Color.FromArgb(139, 195, 74), Color.FromArgb(205, 220, 57),
                Color.FromArgb(255, 235, 59), Color.FromArgb(255, 193, 7), Color.FromArgb(255, 152, 0),
                Color.FromArgb(255, 87, 34), Color.FromArgb(121, 85, 72), Color.FromArgb(158, 158, 158),
                Color.FromArgb(96, 125, 139), Color.Black, Color.FromArgb(66, 66, 66),
                Color.FromArgb(117, 117, 117), Color.FromArgb(189, 189, 189), Color.White
            };

            int cellSize = 20, gap = 2, cols = cw / (cellSize + gap);
            int px = SECTION_PADDING, py = startY;
            for (int i = 0; i < palette.Length; i++)
            {
                if (i > 0 && i % cols == 0) { px = SECTION_PADDING; py += cellSize + gap; }
                Rectangle cr = new Rectangle(px, py, cellSize, cellSize);
                using (var b = new SolidBrush(palette[i])) { using (var p = ThemeManager.GetRoundedPath(cr, 3)) g.FillPath(b, p); }
                if (palette[i] == Color.Black) { using (var bp = new Pen(ThemeManager.Border)) { using (var p = ThemeManager.GetRoundedPath(cr, 3)) g.DrawPath(bp, p); } }
                px += cellSize + gap;
            }
            py += cellSize + gap + 4;

            if (_colorHistory != null && _colorHistory.Count > 0)
            {
                using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, py, Width - SECTION_PADDING, py);
                py += 8;
                TextRenderer.DrawText(g, "Recent", ThemeManager.FontBold, new Rectangle(SECTION_PADDING, py, cw, 20),
                    ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                py += 22;
                px = SECTION_PADDING;
                int rc = Math.Min(_colorHistory.Count, cols * 2);
                for (int i = 0; i < rc; i++)
                {
                    if (i > 0 && i % cols == 0) { px = SECTION_PADDING; py += cellSize + gap; }
                    Rectangle cr = new Rectangle(px, py, cellSize, cellSize);
                    using (var b = new SolidBrush(_colorHistory.Colors[i])) { using (var p = ThemeManager.GetRoundedPath(cr, 3)) g.FillPath(b, p); }
                    px += cellSize + gap;
                }
            }
        }

        private void DrawTransformTab(Graphics g)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();

            TextRenderer.DrawText(g, "Transform", ThemeManager.FontBold, new Rectangle(SECTION_PADDING, startY, cw, 22),
                ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            startY += 26;

            if (_selectedShape == null)
            {
                TextRenderer.DrawText(g, "No shape selected", ThemeManager.FontRegular, new Rectangle(SECTION_PADDING, startY, cw, 22),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                return;
            }

            int btnH = 28, btnGap = 4;
            int halfW = (cw - btnGap) / 2;

            Rectangle moveBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            DrawPanelButton(g, moveBtn, "Move Up 10px"); startY += btnH + btnGap;

            Rectangle moveDownBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            DrawPanelButton(g, moveDownBtn, "Move Down 10px"); startY += btnH + btnGap;

            Rectangle moveLeftBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle moveRightBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, moveLeftBtn, "Move Left");
            DrawPanelButton(g, moveRightBtn, "Move Right"); startY += btnH + btnGap;

            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 8;

            Rectangle rotMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle rotPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, rotMinusBtn, "Rotate -15");
            DrawPanelButton(g, rotPlusBtn, "Rotate +15"); startY += btnH + btnGap;

            Rectangle scaleUpBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle scaleDownBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, scaleUpBtn, "Scale Up");
            DrawPanelButton(g, scaleDownBtn, "Scale Down"); startY += btnH + btnGap;

            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 8;

            Rectangle reflHBt = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle reflVBt = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, reflHBt, "Reflect H");
            DrawPanelButton(g, reflVBt, "Reflect V"); startY += btnH + btnGap;

            Rectangle shearXMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle shearXPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, shearXMinusBtn, "Shear X -");
            DrawPanelButton(g, shearXPlusBtn, "Shear X +"); startY += btnH + btnGap;

            Rectangle shearYMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle shearYPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            DrawPanelButton(g, shearYMinusBtn, "Shear Y -");
            DrawPanelButton(g, shearYPlusBtn, "Shear Y +"); startY += btnH + btnGap;

            using (var sep = new Pen(ThemeManager.Separator)) g.DrawLine(sep, SECTION_PADDING, startY, Width - SECTION_PADDING, startY);
            startY += 8;

            Rectangle resetBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            DrawPanelButton(g, resetBtn, "Reset Transform"); startY += btnH + btnGap;
        }

        private void DrawPanelButton(Graphics g, Rectangle rect, string text)
        {
            bool isHov = rect.Contains(PointToClient(Cursor.Position));
            Color bg = isHov ? ThemeManager.HoverSubtle : ThemeManager.Background;
            using (var p = ThemeManager.GetRoundedPath(rect, 3)) using (var b = new SolidBrush(bg)) g.FillPath(b, p);
            using (var bp = new Pen(ThemeManager.Border)) { using (var p = ThemeManager.GetRoundedPath(rect, 3)) g.DrawPath(bp, p); }
            TextRenderer.DrawText(g, text, ThemeManager.FontSmall, rect, isHov ? Color.White : ThemeManager.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void HidePropertyInputs()
        {
            if (_selectedTab != 1)
            {
                _propX?.Hide(); _propY?.Hide(); _propW?.Hide(); _propH?.Hide();
                _propRotation?.Hide(); _propScale?.Hide(); _propOpacity?.Hide(); _propStrokeWidth?.Hide();
                _propShearX?.Hide(); _propShearY?.Hide(); _propTextContent?.Hide();
            }
        }

        public void SetPrimaryColor(Color color) { _primaryColor = color; Invalidate(); }
        public void SetBorderColor(Color color) { _borderColor = color; Invalidate(); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int ht = GetTabIndexAtX(e.X);
            if (ht != _hoverTab) { _hoverTab = ht; Invalidate(); }

            if (_selectedTab == 0)
            {
                int startY = GetContentStartY() + 34 + 4;
                int relY = e.Y - startY + _scrollOffset;
                int nh = relY / LAYER_ITEM_HEIGHT;
                if (nh < 0 || nh >= _layers.Count) nh = -1;
                if (nh != _hoverLayerIndex) { _hoverLayerIndex = nh; Invalidate(); }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (e.Y < ThemeManager.TabHeight)
            {
                int clickTab = GetTabIndexAtX(e.X);
                if (clickTab >= 0) { _selectedTab = clickTab; HidePropertyInputs(); if (_selectedTab == 1 && _selectedShape != null) PopulateProperties(_selectedShape); Invalidate(); return; }
            }

            if (_selectedTab == 2) HandleColorsTabClick(e);
            else if (_selectedTab == 0) HandleLayersTabClick(e);
            else if (_selectedTab == 1) HandlePropertiesTabClick(e);
            else if (_selectedTab == 3) HandleTransformTabClick(e);
            else if (_selectedTab == 4) HandleGuideTabClick(e);
        }

        private void HandlePropertiesTabClick(MouseEventArgs e)
        {
            if (_selectedShape == null) return;

            if (_propFillSwatch.Contains(e.Location))
            {
                OpenFillColorPicker?.Invoke(this, EventArgs.Empty);
                return;
            }
            if (_propStrokeSwatch.Contains(e.Location))
            {
                OpenStrokeColorPicker?.Invoke(this, EventArgs.Empty);
                return;
            }
            if (_selectedShape is TextShape && _propTextColorSwatch.Contains(e.Location))
            {
                OpenTextColorPicker?.Invoke(this, EventArgs.Empty);
                return;
            }
            if (_selectedShape is TextShape)
            {
                int cw = GetContentWidth();
                int textLabelW = 80;
                int standardRows = 10;
                int editBtnY = GetContentStartY() + 26 + standardRows * PROPERTY_ROW_HEIGHT + PROPERTY_ROW_HEIGHT + PROPERTY_ROW_HEIGHT;
                Rectangle editTextBtn = new Rectangle(SECTION_PADDING + textLabelW + 18 + 4, editBtnY + 4, 60, 22);
                if (editTextBtn.Contains(e.Location))
                {
                    EditTextRequested?.Invoke(this, EventArgs.Empty);
                    return;
                }
            }
        }

        private void HandleColorsTabClick(MouseEventArgs e)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();
            int swatchSize = 32;

            startY += 22;
            Rectangle fillRect = new Rectangle(SECTION_PADDING, startY, swatchSize, swatchSize);
            Rectangle fillPickerBtn = new Rectangle(SECTION_PADDING + swatchSize + 8, startY + 4, 55, swatchSize - 8);
            startY += swatchSize + 20;

            startY += 22;
            Rectangle strokeRect = new Rectangle(SECTION_PADDING, startY, swatchSize, swatchSize);
            Rectangle strokePickerBtn = new Rectangle(SECTION_PADDING + swatchSize + 8, startY + 4, 55, swatchSize - 8);
            startY += swatchSize + 20;

            if (fillPickerBtn.Contains(e.Location)) { OpenFillColorPicker?.Invoke(this, EventArgs.Empty); Invalidate(); return; }
            if (strokePickerBtn.Contains(e.Location)) { OpenStrokeColorPicker?.Invoke(this, EventArgs.Empty); Invalidate(); return; }
            if (fillRect.Contains(e.Location))
            {
                _primaryColor = _selectedShape != null ? _selectedShape.FillColor : _primaryColor;
                PrimaryColorChanged?.Invoke(this, _primaryColor);
                _colorHistory?.AddColor(_primaryColor);
                Invalidate(); return;
            }
            if (strokeRect.Contains(e.Location))
            {
                _borderColor = _selectedShape != null ? _selectedShape.StrokeColor : _borderColor;
                BorderColorChanged?.Invoke(this, _borderColor);
                _colorHistory?.AddColor(_borderColor);
                Invalidate(); return;
            }

            startY += 8;
            startY += 20;

            Rectangle swTrack = new Rectangle(SECTION_PADDING, startY - 4, cw, 16);
            if (swTrack.Contains(e.Location) && _selectedShape != null)
            {
                float ratio = Math.Max(0, Math.Min(1, (float)(e.X - SECTION_PADDING) / cw));
                _selectedShape.StrokeWidth = ratio * 10f;
                ShapePropertyChanged?.Invoke(this, _selectedShape);
                Invalidate(); return;
            }
            startY += 18;

            startY += 20;
            Rectangle opTrack = new Rectangle(SECTION_PADDING, startY - 4, cw, 16);
            if (opTrack.Contains(e.Location) && _selectedShape != null)
            {
                float ratio = Math.Max(0, Math.Min(1, (float)(e.X - SECTION_PADDING) / cw));
                _selectedShape.Opacity = ratio;
                ShapePropertyChanged?.Invoke(this, _selectedShape);
                Invalidate(); return;
            }
            startY += 20 + 8 + 22;

            int cellSize = 20, gap = 2, cols = cw / (cellSize + gap);
            int px = SECTION_PADDING, py = startY;
            Color[] palette = {
                Color.FromArgb(244, 67, 54), Color.FromArgb(233, 30, 99), Color.FromArgb(156, 39, 176),
                Color.FromArgb(103, 58, 183), Color.FromArgb(63, 81, 181), Color.FromArgb(33, 150, 243),
                Color.FromArgb(3, 169, 244), Color.FromArgb(0, 188, 212), Color.FromArgb(0, 150, 136),
                Color.FromArgb(76, 175, 80), Color.FromArgb(139, 195, 74), Color.FromArgb(205, 220, 57),
                Color.FromArgb(255, 235, 59), Color.FromArgb(255, 193, 7), Color.FromArgb(255, 152, 0),
                Color.FromArgb(255, 87, 34), Color.FromArgb(121, 85, 72), Color.FromArgb(158, 158, 158),
                Color.FromArgb(96, 125, 139), Color.Black, Color.FromArgb(66, 66, 66),
                Color.FromArgb(117, 117, 117), Color.FromArgb(189, 189, 189), Color.White
            };
            for (int i = 0; i < palette.Length; i++)
            {
                if (i > 0 && i % cols == 0) { px = SECTION_PADDING; py += cellSize + gap; }
                Rectangle cr = new Rectangle(px, py, cellSize, cellSize);
                if (cr.Contains(e.Location))
                {
                    _primaryColor = palette[i];
                    if (_selectedShape != null) { _selectedShape.FillColor = palette[i]; _selectedShape.IsFilled = true; ShapePropertyChanged?.Invoke(this, _selectedShape); }
                    PrimaryColorChanged?.Invoke(this, _primaryColor);
                    _colorHistory?.AddColor(palette[i]);
                    Invalidate(); return;
                }
                px += cellSize + gap;
            }
            py += cellSize + gap + 4;

            if (_colorHistory != null && _colorHistory.Count > 0)
            {
                py += 8;
                py += 22;
                px = SECTION_PADDING;
                int rc = Math.Min(_colorHistory.Count, cols * 2);
                for (int i = 0; i < rc; i++)
                {
                    if (i > 0 && i % cols == 0) { px = SECTION_PADDING; py += cellSize + gap; }
                    Rectangle cr = new Rectangle(px, py, cellSize, cellSize);
                    if (cr.Contains(e.Location))
                    {
                        _primaryColor = _colorHistory.Colors[i];
                        if (_selectedShape != null) { _selectedShape.FillColor = _colorHistory.Colors[i]; _selectedShape.IsFilled = true; ShapePropertyChanged?.Invoke(this, _selectedShape); }
                        PrimaryColorChanged?.Invoke(this, _primaryColor);
                        Invalidate(); return;
                    }
                    px += cellSize + gap;
                }
            }
        }

        private void HandleLayersTabClick(MouseEventArgs e)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();
            Rectangle addBtn = new Rectangle(SECTION_PADDING, startY, cw / 2 - 2, 26);
            Rectangle delBtn = new Rectangle(SECTION_PADDING + cw / 2 + 4, startY, cw / 2 - 2, 26);

            if (addBtn.Contains(e.Location))
            {
                var nl = new Layer("Layer " + (_layers.Count + 1));
                _layers.Add(nl); _selectedLayerIndex = _layers.Count - 1;
                LayerAdded?.Invoke(this, EventArgs.Empty); Invalidate(); return;
            }
            if (delBtn.Contains(e.Location))
            {
                if (_layers.Count > 1 && _selectedLayerIndex > 0)
                {
                    var deletedLayer = _layers[_selectedLayerIndex];
                    Guid? shapeId = deletedLayer.ShapeId;
                    _layers.RemoveAt(_selectedLayerIndex);
                    _selectedLayerIndex = Math.Min(_selectedLayerIndex, _layers.Count - 1);
                    LayerDeletedWithShape?.Invoke(this, shapeId);
                    LayerDeleted?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                }
                return;
            }

            int layerStartY = startY + 34 + 4;
            int relY = e.Y - layerStartY + _scrollOffset;
            int layerIndex = relY / LAYER_ITEM_HEIGHT;
            if (layerIndex >= 0 && layerIndex < _layers.Count)
            {
                _selectedLayerIndex = layerIndex;
                LayerSelected?.Invoke(this, layerIndex);
                if (layerIndex > 0 && _layers[layerIndex].ShapeId.HasValue)
                    ShapeLayerSelected?.Invoke(this, _layers[layerIndex].ShapeId.Value);
                Invalidate();
            }

            if (_hoverLayerIndex >= 0 && _hoverLayerIndex < _layers.Count)
            {
                Rectangle ir = new Rectangle(SECTION_PADDING, layerStartY + _hoverLayerIndex * LAYER_ITEM_HEIGHT - _scrollOffset, cw, LAYER_ITEM_HEIGHT - 2);
                Rectangle eyeR = new Rectangle(ir.X + 6, ir.Y + 4, 20, 20);
                Rectangle lockR = new Rectangle(ir.X + 26, ir.Y + 4, 20, 20);
                if (eyeR.Contains(e.Location)) { _layers[_hoverLayerIndex].IsVisible = !_layers[_hoverLayerIndex].IsVisible; LayerVisibilityToggled?.Invoke(this, _layers[_hoverLayerIndex].Name); Invalidate(); return; }
                if (lockR.Contains(e.Location)) { _layers[_hoverLayerIndex].IsLocked = !_layers[_hoverLayerIndex].IsLocked; LayerLockToggled?.Invoke(this, _layers[_hoverLayerIndex].Name); Invalidate(); return; }
            }
        }

        private void HandleTransformTabClick(MouseEventArgs e)
        {
            if (_selectedShape == null) return;
            int startY = GetContentStartY() + 26, cw = GetContentWidth();
            int btnH = 28, btnGap = 4, halfW = (cw - btnGap) / 2;

            Rectangle moveUpBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            if (moveUpBtn.Contains(e.Location))
            {
                _selectedShape.Bounds = new RectangleF(
                    _selectedShape.Bounds.X,
                    _selectedShape.Bounds.Y - 10,
                    _selectedShape.Bounds.Width,
                    _selectedShape.Bounds.Height);
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap;

            Rectangle moveDownBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            if (moveDownBtn.Contains(e.Location))
            {
                _selectedShape.Bounds = new RectangleF(
                    _selectedShape.Bounds.X,
                    _selectedShape.Bounds.Y + 10,
                    _selectedShape.Bounds.Width,
                    _selectedShape.Bounds.Height);
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap;

            Rectangle moveLeftBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle moveRightBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (moveLeftBtn.Contains(e.Location))
            {
                _selectedShape.Bounds = new RectangleF(
                    _selectedShape.Bounds.X - 10,
                    _selectedShape.Bounds.Y,
                    _selectedShape.Bounds.Width,
                    _selectedShape.Bounds.Height);
                OnTransformApplied();
                return;
            }
            if (moveRightBtn.Contains(e.Location))
            {
                _selectedShape.Bounds = new RectangleF(
                    _selectedShape.Bounds.X + 10,
                    _selectedShape.Bounds.Y,
                    _selectedShape.Bounds.Width,
                    _selectedShape.Bounds.Height);
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap + 8;

            Rectangle rotMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle rotPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (rotMinusBtn.Contains(e.Location))
            {
                _selectedShape.Rotation -= 15;
                OnTransformApplied();
                return;
            }
            if (rotPlusBtn.Contains(e.Location))
            {
                _selectedShape.Rotation += 15;
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap;

            Rectangle scaleUpBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle scaleDownBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (scaleUpBtn.Contains(e.Location))
            {
                float cx = _selectedShape.Bounds.X + _selectedShape.Bounds.Width / 2f;
                float cy = _selectedShape.Bounds.Y + _selectedShape.Bounds.Height / 2f;
                float nw = _selectedShape.Bounds.Width * 1.1f;
                float nh = _selectedShape.Bounds.Height * 1.1f;
                _selectedShape.Bounds = new RectangleF(cx - nw / 2f, cy - nh / 2f, nw, nh);
                _selectedShape.Scale *= 1.1f;
                OnTransformApplied();
                return;
            }
            if (scaleDownBtn.Contains(e.Location))
            {
                float cx = _selectedShape.Bounds.X + _selectedShape.Bounds.Width / 2f;
                float cy = _selectedShape.Bounds.Y + _selectedShape.Bounds.Height / 2f;
                float nw = _selectedShape.Bounds.Width * 0.9f;
                float nh = _selectedShape.Bounds.Height * 0.9f;
                _selectedShape.Bounds = new RectangleF(cx - nw / 2f, cy - nh / 2f, nw, nh);
                _selectedShape.Scale *= 0.9f;
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap + 8;

            Rectangle reflHBt = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle reflVBt = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (reflHBt.Contains(e.Location))
            {
                _selectedShape.ReflectedH = !_selectedShape.ReflectedH;
                OnTransformApplied();
                return;
            }
            if (reflVBt.Contains(e.Location))
            {
                _selectedShape.ReflectedV = !_selectedShape.ReflectedV;
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap;

            Rectangle shearXMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle shearXPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (shearXMinusBtn.Contains(e.Location))
            {
                _selectedShape.ShearX -= 0.1f;
                OnTransformApplied();
                return;
            }
            if (shearXPlusBtn.Contains(e.Location))
            {
                _selectedShape.ShearX += 0.1f;
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap;

            Rectangle shearYMinusBtn = new Rectangle(SECTION_PADDING, startY, halfW, btnH);
            Rectangle shearYPlusBtn = new Rectangle(SECTION_PADDING + halfW + btnGap, startY, halfW, btnH);
            if (shearYMinusBtn.Contains(e.Location))
            {
                _selectedShape.ShearY -= 0.1f;
                OnTransformApplied();
                return;
            }
            if (shearYPlusBtn.Contains(e.Location))
            {
                _selectedShape.ShearY += 0.1f;
                OnTransformApplied();
                return;
            }
            startY += btnH + btnGap + 8;

            Rectangle resetBtn = new Rectangle(SECTION_PADDING, startY, cw, btnH);
            if (resetBtn.Contains(e.Location))
            {
                _selectedShape.Bounds = _originalBounds;
                _selectedShape.Rotation = 0f;
                _selectedShape.Scale = 1.0f;
                _selectedShape.ShearX = 0f;
                _selectedShape.ShearY = 0f;
                _selectedShape.ReflectedH = false;
                _selectedShape.ReflectedV = false;
                PopulateProperties(_selectedShape);
                OnTransformApplied();
                return;
            }
        }

        private void OnTransformApplied()
        {
            PopulateProperties(_selectedShape);
            ShapePropertyChanged?.Invoke(this, _selectedShape);
            Invalidate();
        }

        private int CalculateGuideContentHeight()
        {
            int y = GetContentStartY();
            y += 30;
            if (!_guideExpanded) return y;

            y += 26;
            y += 22;
            y += 12;

            y += 22;
            y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18; y += 18; y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18;
            y += 18; y += 18; y += 18; y += 18;
            y += 18; y += 18; y += 18; y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18;
            y += 18; y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18; y += 18;
            y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18; y += 18;
            y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18;
            y += 18;
            y += 18;
            y += 16;

            y += 22;
            y += 18;
            y += 18; y += 18; y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18; y += 18; y += 18;
            y += 16;

            y += 22;
            y += 18; y += 18; y += 18;
            y += 20;

            y += 22;
            y += 18; y += 18; y += 18;
            y += 18; y += 18;
            y += 18; y += 18;
            y += 20;

            y += 22;
            y += 18; y += 18; y += 18; y += 18; y += 18;
            y += 18; y += 18; y += 18; y += 18; y += 18;
            y += 10;

            return y;
        }

        private void DrawGuideSectionTitle(Graphics g, string title, Font font, int x, ref int y, int width)
        {
            TextRenderer.DrawText(g, title, font, new Rectangle(x, y, width, 20),
                ThemeManager.Accent, TextFormatFlags.Left | TextFormatFlags.Top);
            y += 22;
        }

        private void DrawGuideBodyLine(Graphics g, string text, Font font, int x, ref int y, int width)
        {
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, width, 16),
                ThemeManager.Text, TextFormatFlags.Left | TextFormatFlags.Top);
            y += 18;
        }

        private void DrawGuideSeparator(Graphics g, ref int y, int width)
        {
            using (var sep = new Pen(ThemeManager.Separator))
                g.DrawLine(sep, SECTION_PADDING, y, SECTION_PADDING + width, y);
            y += 12;
        }

        private void DrawGuideTab(Graphics g)
        {
            int startY = GetContentStartY();
            int cw = GetContentWidth();
            int y = startY;

            int scrollY = _guideScrollOffset;
            y -= scrollY;

            Rectangle headerRect = new Rectangle(SECTION_PADDING, y, cw, 26);
            string arrow = _guideExpanded ? "\u25BC" : "\u25B6";
            bool isHeaderHov = headerRect.Contains(PointToClient(Cursor.Position));
            if (isHeaderHov)
            {
                using (var p = ThemeManager.GetRoundedPath(headerRect, 3))
                using (var b = new SolidBrush(ThemeManager.HoverSubtle)) g.FillPath(b, p);
            }
            TextRenderer.DrawText(g, $"{arrow} Quick Guide", ThemeManager.FontBold, headerRect,
                ThemeManager.Accent, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            y += 30;

            if (!_guideExpanded) return;

            using (var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var bodyFont = new Font("Segoe UI", 10f, FontStyle.Regular))
            {
                TextRenderer.DrawText(g, "Graphics Studio Pro - User Guide", titleFont,
                    new Rectangle(SECTION_PADDING, y, cw, 24),
                    ThemeManager.Accent, TextFormatFlags.Left | TextFormatFlags.Top);
                y += 26;

                TextRenderer.DrawText(g, "Computer Graphics Project", bodyFont,
                    new Rectangle(SECTION_PADDING, y, cw, 18),
                    ThemeManager.TextDim, TextFormatFlags.Left | TextFormatFlags.Top);
                y += 22;

                DrawGuideSeparator(g, ref y, cw);

                DrawGuideSectionTitle(g, "CREATE A SHAPE", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Select Rectangle, Circle, Polygon or Line.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Click and drag to draw.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Double-click Polygon to finish.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "SELECT", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Choose the Select Tool.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Click a shape to select it.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Drag to move.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Drag corner handles to resize.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Drag the top handle to rotate.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "TRANSFORM", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Use the Transform tab to:", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Move Up", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Move Down", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Move Left", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Move Right", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Rotate", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Scale Up", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Scale Down", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Reset Transform", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "COLORS", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Open the Colors tab.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "You can change:", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Fill Color", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Stroke Color", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Stroke Width", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "• Opacity", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "BOUNDARY FILL", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "1. Draw a CLOSED shape.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "2. Select Boundary Fill.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "3. Choose 4 Connected or 8 Connected.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "4. Click inside the shape.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "Boundary Fill stops at the boundary line.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "FLOOD FILL", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "1. Select Flood Fill.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "2. Choose 4 Connected or 8 Connected.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "3. Click inside a colored region.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "Flood Fill replaces connected pixels.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "CONNECTIVITY", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "4 Connected", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "    ↑", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "  ← →", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "    ↓", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "Uses only Up, Down, Left and Right.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 8;
                DrawGuideBodyLine(g, "8 Connected", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "  ↖ ↑ ↗", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "  ← ● →", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "  ↙ ↓ ↘", bodyFont, SECTION_PADDING, ref y, cw);
                y += 4;
                DrawGuideBodyLine(g, "Also includes diagonal pixels.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "LAYERS", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Every new object creates a new layer.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Click a layer to select the object.", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Delete removes both the object and its layer.", bodyFont, SECTION_PADDING, ref y, cw);
                y += 16;

                DrawGuideSectionTitle(g, "SAVE", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "File > Save", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "File > Save As", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "File > Export Image", bodyFont, SECTION_PADDING, ref y, cw);
                y += 20;

                DrawGuideSeparator(g, ref y, cw);

                DrawGuideSectionTitle(g, "Keyboard Shortcuts", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Ctrl + C    Copy", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Ctrl + V    Paste", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Ctrl + D    Duplicate", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Delete        Delete Shape", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Ctrl + Z    Undo", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "Ctrl + Y    Redo", bodyFont, SECTION_PADDING, ref y, cw);
                y += 20;

                DrawGuideSeparator(g, ref y, cw);

                DrawGuideSectionTitle(g, "Project Features", titleFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Polygon Drawing", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Boundary Fill", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Flood Fill", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Translation", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Rotation", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Scaling", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Layer Management", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Color Picker", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ Eraser", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ 4 Connected", bodyFont, SECTION_PADDING, ref y, cw);
                DrawGuideBodyLine(g, "✔ 8 Connected", bodyFont, SECTION_PADDING, ref y, cw);
                y += 10;
            }
        }

        private void HandleGuideTabClick(MouseEventArgs e)
        {
            int startY = GetContentStartY(), cw = GetContentWidth();
            Rectangle headerRect = new Rectangle(SECTION_PADDING, startY, cw, 26);
            if (headerRect.Contains(e.Location))
            {
                _guideExpanded = !_guideExpanded;
                Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && _selectedTab == 0)
            {
                int startY = GetContentStartY() + 34 + 4;
                int relY = e.Y - startY + _scrollOffset;
                int layerIndex = relY / LAYER_ITEM_HEIGHT;
                if (layerIndex > 0 && layerIndex < _layers.Count)
                {
                    var inputBox = new TextBox
                    {
                        Location = PointToScreen(new Point(SECTION_PADDING + 48, startY + layerIndex * LAYER_ITEM_HEIGHT - _scrollOffset)),
                        Size = new Size(Width - SECTION_PADDING * 2 - 54, 22),
                        BackColor = ThemeManager.InputBg, ForeColor = ThemeManager.Text,
                        Font = ThemeManager.FontRegular, Text = _layers[layerIndex].Name,
                        BorderStyle = BorderStyle.FixedSingle
                    };
                    Controls.Add(inputBox); inputBox.BringToFront(); inputBox.Focus(); inputBox.SelectAll();
                    Action finishRename = () =>
                    {
                        if (!string.IsNullOrWhiteSpace(inputBox.Text) && inputBox.Text != _layers[layerIndex].Name)
                        { _layers[layerIndex].Name = inputBox.Text; LayerRenamed?.Invoke(this, inputBox.Text); }
                        Controls.Remove(inputBox); inputBox.Dispose(); Invalidate();
                    };
                    inputBox.KeyDown += (s, ke) =>
                    {
                        if (ke.KeyCode == Keys.Enter) finishRename();
                        else if (ke.KeyCode == Keys.Escape) { Controls.Remove(inputBox); inputBox.Dispose(); Invalidate(); }
                    };
                    inputBox.Leave += (s, ev) => finishRename();
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int delta = e.Delta > 0 ? 20 : -20;
            if (_selectedTab == 0)
            {
                _scrollOffset -= delta;
                _scrollOffset = Math.Max(0, _scrollOffset);
            }
            else if (_selectedTab == 4)
            {
                int totalH = CalculateGuideContentHeight();
                int viewH = Height - ThemeManager.TabHeight - SECTION_PADDING;
                _guideScrollOffset -= delta;
                _guideScrollOffset = Math.Max(0, Math.Min(_guideScrollOffset, Math.Max(0, totalH - viewH)));
            }
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverTab = -1; _hoverLayerIndex = -1; Invalidate();
        }
    }
}
