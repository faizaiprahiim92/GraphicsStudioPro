using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.UI
{
    public class ColorPickerDialog : Form
    {
        private Color _selectedColor;
        private int _hue;
        private int _saturation;
        private int _brightness;
        private Bitmap _hueStrip;
        private Bitmap _svBitmap;
        private bool _isDraggingSV;
        private bool _isDraggingHue;
        private bool _suppressEvents;

        private TextBox _hexInput;
        private Panel _previewPanel;
        private Button _okButton;
        private Button _cancelButton;

        public Color SelectedColor => _selectedColor;
        public DialogResult PickerResult { get; private set; } = DialogResult.Cancel;

        public ColorPickerDialog(Color initialColor)
        {
            _selectedColor = initialColor;
            ColorToHSV(initialColor, out _hue, out _saturation, out _brightness);

            Text = "Color Picker";
            Size = new Size(480, 420);
            MinimumSize = new Size(480, 420);
            MaximumSize = new Size(480, 420);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemeManager.Background;
            ForeColor = ThemeManager.Text;
            Font = ThemeManager.FontRegular;

            InitializeControls();
            GenerateBitmaps();
        }

        private void InitializeControls()
        {
            _previewPanel = new Panel
            {
                Location = new Point(300, 15),
                Size = new Size(150, 50),
                BackColor = _selectedColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_previewPanel);

            var hexLabel = new Label
            {
                Text = "Hex:",
                Location = new Point(300, 80),
                Size = new Size(35, 22),
                ForeColor = ThemeManager.Text
            };
            Controls.Add(hexLabel);

            _hexInput = new TextBox
            {
                Location = new Point(340, 78),
                Size = new Size(110, 22),
                BackColor = ThemeManager.InputBg,
                ForeColor = ThemeManager.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Text = ColorTranslator.ToHtml(_selectedColor).Replace("#", "")
            };
            _hexInput.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    ApplyHexInput();
                    e.SuppressKeyPress = true;
                }
            };
            _hexInput.Leave += (s, e) => ApplyHexInput();
            Controls.Add(_hexInput);

            _okButton = new Button
            {
                Text = "OK",
                Location = new Point(300, 340),
                Size = new Size(70, 30),
                BackColor = ThemeManager.Accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            _okButton.Click += (s, e) =>
            {
                PickerResult = DialogResult.OK;
                DialogResult = DialogResult.OK;
            };
            Controls.Add(_okButton);

            _cancelButton = new Button
            {
                Text = "Cancel",
                Location = new Point(380, 340),
                Size = new Size(70, 30),
                BackColor = ThemeManager.Background,
                ForeColor = ThemeManager.TextSecondary,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            _cancelButton.Click += (s, e) =>
            {
                PickerResult = DialogResult.Cancel;
                DialogResult = DialogResult.Cancel;
            };
            Controls.Add(_cancelButton);
        }

        private void GenerateBitmaps()
        {
            _hueStrip?.Dispose();
            _svBitmap?.Dispose();

            _hueStrip = new Bitmap(20, 256);
            for (int y = 0; y < 256; y++)
            {
                int hue = (int)((float)y / 255f * 360);
                Color c = ColorFromHSV(hue, 255, 255);
                for (int x = 0; x < 20; x++)
                    _hueStrip.SetPixel(x, y, c);
            }

            _svBitmap = new Bitmap(256, 256);
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    int sat = x;
                    int val = 255 - y;
                    _svBitmap.SetPixel(x, y, ColorFromHSV(_hue, sat, val));
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var bgBrush = new SolidBrush(ThemeManager.Background))
                g.FillRectangle(bgBrush, ClientRectangle);

            if (_svBitmap != null)
                g.DrawImage(_svBitmap, 15, 15, 256, 256);

            using (var borderPen = new Pen(ThemeManager.Border))
                g.DrawRectangle(borderPen, 15, 15, 256, 256);

            if (_hueStrip != null)
                g.DrawImage(_hueStrip, 280, 15, 14, 256);

            using (var borderPen = new Pen(ThemeManager.Border))
                g.DrawRectangle(borderPen, 280, 15, 14, 256);

            int svX = 15 + _saturation;
            int svY = 15 + (255 - _brightness);
            using (var crossPen = new Pen(Color.White, 1.5f))
            {
                g.DrawEllipse(crossPen, svX - 6, svY - 6, 12, 12);
                using (var blackPen = new Pen(Color.Black, 0.5f))
                    g.DrawEllipse(blackPen, svX - 6, svY - 6, 12, 12);
            }

            int hueY = 15 + (int)((float)_hue / 360f * 255);
            using (var markerPen = new Pen(Color.White, 2f))
            {
                g.DrawLine(markerPen, 278, hueY, 296, hueY);
                using (var blackPen = new Pen(Color.Black, 0.5f))
                    g.DrawLine(blackPen, 277, hueY - 1, 297, hueY - 1);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (e.X >= 15 && e.X <= 271 && e.Y >= 15 && e.Y <= 271)
                {
                    _isDraggingSV = true;
                    UpdateSVFromMouse(e.Location);
                }
                else if (e.X >= 280 && e.X <= 294 && e.Y >= 15 && e.Y <= 271)
                {
                    _isDraggingHue = true;
                    UpdateHueFromMouse(e.Location);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDraggingSV && e.X >= 15 && e.X <= 271 && e.Y >= 15 && e.Y <= 271)
                UpdateSVFromMouse(e.Location);
            else if (_isDraggingHue && e.Y >= 15 && e.Y <= 271)
                UpdateHueFromMouse(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDraggingSV = false;
            _isDraggingHue = false;
        }

        private void UpdateSVFromMouse(Point p)
        {
            _saturation = Math.Max(0, Math.Min(255, p.X - 15));
            _brightness = Math.Max(0, Math.Min(255, 255 - (p.Y - 15)));
            _selectedColor = ColorFromHSV(_hue, _saturation, _brightness);
            UpdatePreview();
        }

        private void UpdateHueFromMouse(Point p)
        {
            _hue = (int)((float)(p.Y - 15) / 255f * 360);
            _hue = Math.Max(0, Math.Min(359, _hue));
            _selectedColor = ColorFromHSV(_hue, _saturation, _brightness);
            GenerateBitmaps();
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            _previewPanel.BackColor = _selectedColor;
            _suppressEvents = true;
            _hexInput.Text = ColorTranslator.ToHtml(_selectedColor).Replace("#", "");
            _suppressEvents = false;
            Invalidate();
        }

        private void ApplyHexInput()
        {
            if (_suppressEvents) return;
            try
            {
                string hex = _hexInput.Text.Trim().TrimStart('#');
                if (hex.Length == 6)
                {
                    int r = Convert.ToInt32(hex.Substring(0, 2), 16);
                    int g = Convert.ToInt32(hex.Substring(2, 2), 16);
                    int b = Convert.ToInt32(hex.Substring(4, 2), 16);
                    _selectedColor = Color.FromArgb(255, r, g, b);
                    ColorToHSV(_selectedColor, out _hue, out _saturation, out _brightness);
                    GenerateBitmaps();
                    UpdatePreview();
                }
            }
            catch { }
        }

        private static void ColorToHSV(Color color, out int hue, out int saturation, out int value)
        {
            int max = Math.Max(color.R, Math.Max(color.G, color.B));
            int min = Math.Min(color.R, Math.Min(color.G, color.B));
            int d = max - min;

            value = max;
            saturation = max == 0 ? 0 : (int)(d * 255f / max);

            if (d == 0)
            {
                hue = 0;
            }
            else if (max == color.R)
            {
                hue = (int)(60f * ((color.G - color.B) / (float)d));
                if (hue < 0) hue += 360;
            }
            else if (max == color.G)
            {
                hue = (int)(60f * ((color.B - color.R) / (float)d) + 120);
            }
            else
            {
                hue = (int)(60f * ((color.R - color.G) / (float)d) + 240);
            }
        }

        private static Color ColorFromHSV(int hue, int saturation, int value)
        {
            float h = hue / 60f;
            int s = saturation;
            int v = value;

            float f = h - (float)Math.Floor(h);
            int p = (v * (255 - s)) / 255;
            int q = (v * (255 - (int)(s * f))) / 255;
            int t = (v * (255 - (int)(s * (1f - f)))) / 255;

            int r, g, b;
            int sector = (int)Math.Floor(h) % 6;
            switch (sector)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }

            return Color.FromArgb(255, Math.Max(0, Math.Min(255, r)),
                                       Math.Max(0, Math.Min(255, g)),
                                       Math.Max(0, Math.Min(255, b)));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            _hueStrip?.Dispose();
            _svBitmap?.Dispose();
        }
    }
}
