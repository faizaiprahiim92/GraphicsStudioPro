using System;
using System.Drawing;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.UI
{
    public class PropertiesDialog : Form
    {
        private Shape _shape;
        private bool _suppressEvents;

        private TextBox _txtX;
        private TextBox _txtY;
        private TextBox _txtWidth;
        private TextBox _txtHeight;
        private TextBox _txtRotation;
        private TextBox _txtScale;
        private TextBox _txtOpacity;
        private TextBox _txtStrokeWidth;
        private TextBox _txtShearX;
        private TextBox _txtShearY;
        private Panel _fillPreview;
        private Panel _strokePreview;

        public bool WasModified { get; private set; }

        public PropertiesDialog(Shape shape)
        {
            _shape = shape ?? throw new ArgumentNullException(nameof(shape));

            Text = $"Properties — {shape.Type}";
            Size = new Size(380, 500);
            MinimumSize = new Size(380, 500);
            MaximumSize = new Size(380, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemeManager.Background;
            ForeColor = ThemeManager.Text;
            Font = ThemeManager.FontRegular;

            BuildLayout();
            LoadValues();
        }

        private void BuildLayout()
        {
            int y = 16;
            int labelW = 90;
            int inputX = 105;
            int inputW = 130;
            int rowH = 30;
            int cw = 350;

            var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
            var labelFont = ThemeManager.FontRegular;

            var lblTitle = new Label
            {
                Text = _shape.Type.ToString(),
                Location = new Point(16, y),
                Size = new Size(cw, 24),
                Font = titleFont,
                ForeColor = ThemeManager.Accent
            };
            Controls.Add(lblTitle);
            y += 30;

            var sep1 = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, y), Size = new Size(cw, 2) };
            Controls.Add(sep1);
            y += 10;

            _txtX = AddField("X:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtY = AddField("Y:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtWidth = AddField("Width:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtHeight = AddField("Height:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtRotation = AddField("Rotation:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtScale = AddField("Scale:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtOpacity = AddField("Opacity %:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtStrokeWidth = AddField("Stroke W.:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtShearX = AddField("Shear X:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH;
            _txtShearY = AddField("Shear Y:", labelFont, labelW, inputX, inputW, y, rowH);
            y += rowH + 4;

            var sep2 = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, y), Size = new Size(cw, 2) };
            Controls.Add(sep2);
            y += 10;

            var lblFill = new Label { Text = "Fill Color", Location = new Point(16, y), Size = new Size(labelW, 22), Font = labelFont, ForeColor = ThemeManager.TextDim };
            Controls.Add(lblFill);
            _fillPreview = new Panel
            {
                Location = new Point(inputX, y),
                Size = new Size(40, 22),
                BackColor = _shape.FillColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            _fillPreview.Click += (s, e) => PickColor(true);
            Controls.Add(_fillPreview);

            var btnFillPick = new Button
            {
                Text = "Pick...",
                Location = new Point(inputX + 48, y - 1),
                Size = new Size(60, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Panel,
                ForeColor = ThemeManager.Text
            };
            btnFillPick.Click += (s, e) => PickColor(true);
            Controls.Add(btnFillPick);
            y += 30;

            var lblStroke = new Label { Text = "Stroke Color", Location = new Point(16, y), Size = new Size(labelW, 22), Font = labelFont, ForeColor = ThemeManager.TextDim };
            Controls.Add(lblStroke);
            _strokePreview = new Panel
            {
                Location = new Point(inputX, y),
                Size = new Size(40, 22),
                BackColor = _shape.StrokeColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            _strokePreview.Click += (s, e) => PickColor(false);
            Controls.Add(_strokePreview);

            var btnStrokePick = new Button
            {
                Text = "Pick...",
                Location = new Point(inputX + 48, y - 1),
                Size = new Size(60, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Panel,
                ForeColor = ThemeManager.Text
            };
            btnStrokePick.Click += (s, e) => PickColor(false);
            Controls.Add(btnStrokePick);
            y += 38;

            var sep3 = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, y), Size = new Size(cw, 2) };
            Controls.Add(sep3);
            y += 10;

            int btnW = 100;
            int btnGap = 10;
            int btnY = y;

            var btnOK = new Button
            {
                Text = "OK",
                Location = new Point(cw / 2 - btnW - btnGap / 2, btnY),
                Size = new Size(btnW, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Accent,
                ForeColor = Color.White,
                DialogResult = DialogResult.OK
            };
            btnOK.Click += (s, e) => { ApplyValues(); DialogResult = DialogResult.OK; };
            Controls.Add(btnOK);

            var btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(cw / 2 + btnGap / 2, btnY),
                Size = new Size(btnW, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Panel,
                ForeColor = ThemeManager.TextSecondary,
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(btnCancel);
        }

        private TextBox AddField(string labelText, Font font, int labelW, int inputX, int inputW, int y, int rowH)
        {
            var lbl = new Label
            {
                Text = labelText,
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = font,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lbl);

            var txt = new TextBox
            {
                Location = new Point(inputX, y + (rowH - 22) / 2),
                Size = new Size(inputW, 22),
                BackColor = ThemeManager.InputBg,
                ForeColor = ThemeManager.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ThemeManager.FontSmall
            };
            Controls.Add(txt);
            return txt;
        }

        private void LoadValues()
        {
            _suppressEvents = true;
            _txtX.Text = ((int)_shape.Bounds.X).ToString();
            _txtY.Text = ((int)_shape.Bounds.Y).ToString();
            _txtWidth.Text = ((int)_shape.Bounds.Width).ToString();
            _txtHeight.Text = ((int)_shape.Bounds.Height).ToString();
            _txtRotation.Text = ((int)_shape.Rotation).ToString();
            _txtScale.Text = _shape.Scale.ToString("F2");
            _txtOpacity.Text = ((int)(_shape.Opacity * 100)).ToString();
            _txtStrokeWidth.Text = _shape.StrokeWidth.ToString("F1");
            _txtShearX.Text = _shape.ShearX.ToString("F2");
            _txtShearY.Text = _shape.ShearY.ToString("F2");
            _fillPreview.BackColor = _shape.FillColor;
            _strokePreview.BackColor = _shape.StrokeColor;
            _suppressEvents = false;
        }

        private void ApplyValues()
        {
            if (_suppressEvents) return;

            if (float.TryParse(_txtX.Text, out float nx))
                _shape.Bounds = new RectangleF(nx, _shape.Bounds.Y, _shape.Bounds.Width, _shape.Bounds.Height);
            if (float.TryParse(_txtY.Text, out float ny))
                _shape.Bounds = new RectangleF(_shape.Bounds.X, ny, _shape.Bounds.Width, _shape.Bounds.Height);
            if (float.TryParse(_txtWidth.Text, out float nw) && nw > 0)
                _shape.Bounds = new RectangleF(_shape.Bounds.X, _shape.Bounds.Y, nw, _shape.Bounds.Height);
            if (float.TryParse(_txtHeight.Text, out float nh) && nh > 0)
                _shape.Bounds = new RectangleF(_shape.Bounds.X, _shape.Bounds.Y, _shape.Bounds.Width, nh);
            if (float.TryParse(_txtRotation.Text, out float rot))
                _shape.Rotation = rot;
            if (float.TryParse(_txtScale.Text, out float sc) && sc > 0)
                _shape.Scale = sc;
            if (float.TryParse(_txtOpacity.Text, out float op))
                _shape.Opacity = Math.Max(0, Math.Min(1, op / 100f));
            if (float.TryParse(_txtStrokeWidth.Text, out float sw) && sw >= 0)
                _shape.StrokeWidth = sw;
            if (float.TryParse(_txtShearX.Text, out float shx))
                _shape.ShearX = shx;
            if (float.TryParse(_txtShearY.Text, out float shy))
                _shape.ShearY = shy;

            _shape.FillColor = _fillPreview.BackColor;
            _shape.StrokeColor = _strokePreview.BackColor;

            WasModified = true;
        }

        private void PickColor(bool isFill)
        {
            Color current = isFill ? _fillPreview.BackColor : _strokePreview.BackColor;
            using (var picker = new ColorPickerDialog(current))
            {
                if (picker.ShowDialog(this) == DialogResult.OK)
                {
                    if (isFill)
                        _fillPreview.BackColor = picker.SelectedColor;
                    else
                        _strokePreview.BackColor = picker.SelectedColor;
                }
            }
        }

    }
}
