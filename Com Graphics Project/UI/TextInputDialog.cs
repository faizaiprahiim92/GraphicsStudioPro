using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.UI
{
    public class TextInputDialog : Form
    {
        private TextBox _txtContent;
        private ComboBox _cmbFontFamily;
        private TextBox _txtFontSize;
        private CheckBox _chkBold;
        private CheckBox _chkItalic;
        private CheckBox _chkUnderline;
        private Panel _colorPreview;
        private Label _previewLabel;
        private TextShape _editingShape;

        public string TextContent => _txtContent.Text;
        public string SelectedFontFamily => _cmbFontFamily.SelectedItem?.ToString() ?? "Segoe UI";
        public float SelectedFontSize => float.TryParse(_txtFontSize.Text, out float s) && s > 0 ? s : 14f;
        public FontStyle SelectedFontStyle
        {
            get
            {
                FontStyle style = FontStyle.Regular;
                if (_chkBold.Checked) style |= FontStyle.Bold;
                if (_chkItalic.Checked) style |= FontStyle.Italic;
                if (_chkUnderline.Checked) style |= FontStyle.Underline;
                return style;
            }
        }
        public Color SelectedTextColor => _colorPreview?.BackColor ?? Color.Black;

        public TextInputDialog() : this(null) { }

        public TextInputDialog(TextShape existingShape)
        {
            _editingShape = existingShape;
            Text = existingShape != null ? "Edit Text" : "Insert Text";
            Size = new Size(400, 440);
            MinimumSize = new Size(400, 440);
            MaximumSize = new Size(400, 440);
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
            int inputW = 250;
            int rowH = 30;

            var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
            var labelFont = ThemeManager.FontRegular;

            var lblTitle = new Label
            {
                Text = _editingShape != null ? "Edit Text" : "Insert Text",
                Location = new Point(16, y),
                Size = new Size(350, 24),
                Font = titleFont,
                ForeColor = ThemeManager.Accent
            };
            Controls.Add(lblTitle);
            y += 30;

            var sep1 = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, y), Size = new Size(350, 2) };
            Controls.Add(sep1);
            y += 10;

            var lblContent = new Label
            {
                Text = "Text:",
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblContent);

            _txtContent = new TextBox
            {
                Location = new Point(inputX, y + 2),
                Size = new Size(inputW, 60),
                BackColor = ThemeManager.InputBg,
                ForeColor = ThemeManager.Text,
                Font = ThemeManager.FontRegular,
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                Text = _editingShape?.Content ?? "Hello World"
            };
            Controls.Add(_txtContent);
            y += 72;

            var lblFont = new Label
            {
                Text = "Font:",
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblFont);

            _cmbFontFamily = new ComboBox
            {
                Location = new Point(inputX, y + 3),
                Size = new Size(inputW, 24),
                BackColor = ThemeManager.InputBg,
                ForeColor = ThemeManager.Text,
                Font = ThemeManager.FontRegular,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            string[] families = { "Segoe UI", "Arial", "Times New Roman", "Courier New", "Verdana", "Georgia", "Comic Sans MS", "Impact", "Trebuchet MS", "Tahoma" };
            _cmbFontFamily.Items.AddRange(families);
            _cmbFontFamily.SelectedItem = _editingShape?.FontFamily ?? "Segoe UI";
            if (_cmbFontFamily.SelectedIndex < 0) _cmbFontFamily.SelectedIndex = 0;
            Controls.Add(_cmbFontFamily);
            y += rowH;

            var lblSize = new Label
            {
                Text = "Size:",
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblSize);

            _txtFontSize = new TextBox
            {
                Location = new Point(inputX, y + 3),
                Size = new Size(60, 24),
                BackColor = ThemeManager.InputBg,
                ForeColor = ThemeManager.Text,
                Font = ThemeManager.FontRegular,
                Text = (_editingShape?.FontSize ?? 14f).ToString("F0")
            };
            Controls.Add(_txtFontSize);
            y += rowH;

            var lblStyle = new Label
            {
                Text = "Style:",
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblStyle);

            var style = _editingShape?.FontStyle ?? FontStyle.Regular;
            _chkBold = new CheckBox
            {
                Text = "Bold",
                Location = new Point(inputX, y + 4),
                Size = new Size(60, 20),
                Font = new Font(labelFont, FontStyle.Bold),
                ForeColor = ThemeManager.Text,
                Checked = (style & FontStyle.Bold) != 0
            };
            Controls.Add(_chkBold);

            _chkItalic = new CheckBox
            {
                Text = "Italic",
                Location = new Point(inputX + 65, y + 4),
                Size = new Size(60, 20),
                Font = new Font(labelFont, FontStyle.Italic),
                ForeColor = ThemeManager.Text,
                Checked = (style & FontStyle.Italic) != 0
            };
            Controls.Add(_chkItalic);

            _chkUnderline = new CheckBox
            {
                Text = "Underline",
                Location = new Point(inputX + 130, y + 4),
                Size = new Size(80, 20),
                Font = labelFont,
                ForeColor = ThemeManager.Text,
                Checked = (style & FontStyle.Underline) != 0
            };
            Controls.Add(_chkUnderline);
            y += rowH;

            var lblColor = new Label
            {
                Text = "Color:",
                Location = new Point(16, y),
                Size = new Size(labelW, rowH),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Controls.Add(lblColor);

            _colorPreview = new Panel
            {
                Location = new Point(inputX, y + 4),
                Size = new Size(24, 24),
                BackColor = _editingShape?.TextColor ?? Color.Black,
                BorderStyle = BorderStyle.FixedSingle
            };
            _colorPreview.Click += (s, e) =>
            {
                using (var dlg = new ColorPickerDialog(_colorPreview.BackColor))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        _colorPreview.BackColor = dlg.SelectedColor;
                }
            };
            Controls.Add(_colorPreview);

            var btnPickColor = new Button
            {
                Text = "Pick...",
                Location = new Point(inputX + 34, y + 3),
                Size = new Size(60, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Background,
                ForeColor = ThemeManager.Text,
                Font = ThemeManager.FontSmall
            };
            btnPickColor.FlatAppearance.BorderColor = ThemeManager.Border;
            btnPickColor.Click += (s, e) =>
            {
                using (var dlg = new ColorPickerDialog(_colorPreview.BackColor))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        _colorPreview.BackColor = dlg.SelectedColor;
                }
            };
            Controls.Add(btnPickColor);
            y += rowH + 6;

            var sep2 = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, y), Size = new Size(350, 2) };
            Controls.Add(sep2);
            y += 10;

            _previewLabel = new Label
            {
                Text = "Preview",
                Location = new Point(16, y),
                Size = new Size(350, 20),
                Font = labelFont,
                ForeColor = ThemeManager.TextDim
            };
            Controls.Add(_previewLabel);
            y += 22;

            var previewPanel = new Panel
            {
                Location = new Point(16, y),
                Size = new Size(350, 60),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(previewPanel);
            previewPanel.Paint += (s, e) =>
            {
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                try
                {
                    using var font = new Font(SelectedFontFamily, Math.Min(SelectedFontSize, 24), SelectedFontStyle);
                    using var brush = new SolidBrush(_colorPreview.BackColor);
                    e.Graphics.DrawString(_txtContent.Text ?? "", font, brush, new RectangleF(4, 4, 342, 52));
                }
                catch { }
            };
            y += 68;

            var btnOk = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new Point(200, y),
                Size = new Size(80, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Accent,
                ForeColor = Color.White,
                Font = ThemeManager.FontRegular
            };
            btnOk.FlatAppearance.BorderSize = 0;
            Controls.Add(btnOk);

            var btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(286, y),
                Size = new Size(80, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Background,
                ForeColor = ThemeManager.Text,
                Font = ThemeManager.FontRegular
            };
            btnCancel.FlatAppearance.BorderColor = ThemeManager.Border;
            Controls.Add(btnCancel);

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            _txtContent.TextChanged += (s, e) => previewPanel.Invalidate();
            _cmbFontFamily.SelectedIndexChanged += (s, e) => previewPanel.Invalidate();
            _txtFontSize.TextChanged += (s, e) => previewPanel.Invalidate();
            _chkBold.CheckedChanged += (s, e) => previewPanel.Invalidate();
            _chkItalic.CheckedChanged += (s, e) => previewPanel.Invalidate();
            _chkUnderline.CheckedChanged += (s, e) => previewPanel.Invalidate();
        }

        private void LoadValues()
        {
            if (_editingShape != null)
            {
                _txtContent.Text = _editingShape.Content;
                _cmbFontFamily.SelectedItem = _editingShape.FontFamily;
                _txtFontSize.Text = _editingShape.FontSize.ToString("F0");
                _colorPreview.BackColor = _editingShape.TextColor;
            }
        }
    }
}
