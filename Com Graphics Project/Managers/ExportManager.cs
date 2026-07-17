using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public enum ExportFormat
    {
        PNG,
        JPG,
        BMP
    }

    public class ExportOptions
    {
        public ExportFormat Format { get; set; } = ExportFormat.PNG;
        public int Width { get; set; } = 1920;
        public int Height { get; set; } = 1080;
        public bool Transparent { get; set; } = false;
        public int Quality { get; set; } = 95;
        public bool ExportSelectedOnly { get; set; } = false;
    }

    public class ExportManager
    {
        public Bitmap RenderToBitmap(ShapeManager shapes, FillManager fill, Size canvasSize, ExportOptions options)
        {
            if (shapes == null)
                return new Bitmap(1, 1, PixelFormat.Format32bppArgb);

            int width = options.Width > 0 ? options.Width : canvasSize.Width;
            int height = options.Height > 0 ? options.Height : canvasSize.Height;

            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

                if (!options.Transparent)
                {
                    g.Clear(Color.White);
                }
                else
                {
                    g.Clear(Color.Transparent);
                }

                if (fill != null && fill.HasFillLayer)
                {
                    Rectangle destRect = new Rectangle(0, 0, width, height);
                    fill.RenderFillLayer(g, destRect, 1.0f);
                }

                if (options.ExportSelectedOnly)
                {
                    foreach (var shape in shapes.SelectedShapes)
                    {
                        if (!shape.IsVisible) continue;

                        var state = g.Save();
                        DrawShape(g, shape);
                        g.Restore(state);
                    }
                }
                else
                {
                    foreach (var shape in shapes.Shapes)
                    {
                        if (!shape.IsVisible) continue;

                        var state = g.Save();
                        DrawShape(g, shape);
                        g.Restore(state);
                    }
                }
            }

            return bitmap;
        }

        public bool ExportCanvas(ShapeManager shapes, FillManager fill, Size canvasSize, string filePath, ExportOptions options)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            if (shapes == null) return false;

            Bitmap bitmap = null;
            try
            {
                bitmap = RenderToBitmap(shapes, fill, canvasSize, options);
                return SaveBitmap(bitmap, filePath, options);
            }
            catch
            {
                return false;
            }
            finally
            {
                bitmap?.Dispose();
            }
        }

        public bool ExportShape(Shape shape, string filePath, ExportOptions options)
        {
            if (shape == null || string.IsNullOrEmpty(filePath)) return false;

            try
            {
                int padding = (int)(shape.StrokeWidth * 2) + 10;
                int width = (int)shape.Bounds.Width + padding * 2;
                int height = (int)shape.Bounds.Height + padding * 2;

                if (width <= 0) width = 1;
                if (height <= 0) height = 1;

                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);

                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

                    if (!options.Transparent)
                    {
                        g.Clear(Color.White);
                    }
                    else
                    {
                        g.Clear(Color.Transparent);
                    }

                    g.TranslateTransform(-shape.Bounds.X + padding, -shape.Bounds.Y + padding);

                    var state = g.Save();
                    DrawShape(g, shape);
                    g.Restore(state);
                }

                return SaveBitmap(bitmap, filePath, options);
            }
            catch
            {
                return false;
            }
        }

        public (string path, ExportOptions options)? ShowExportDialog()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export Image";
                dialog.Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp";
                dialog.FilterIndex = 1;
                dialog.DefaultExt = "png";
                dialog.FileName = "export";

                if (dialog.ShowDialog() != DialogResult.OK)
                    return null;

                ExportFormat format;
                switch (dialog.FilterIndex)
                {
                    case 2:
                        format = ExportFormat.JPG;
                        break;
                    case 3:
                        format = ExportFormat.BMP;
                        break;
                    default:
                        format = ExportFormat.PNG;
                        break;
                }

                ExportOptions options = new ExportOptions
                {
                    Format = format,
                    Width = 1920,
                    Height = 1080,
                    Transparent = format == ExportFormat.PNG,
                    Quality = 95,
                    ExportSelectedOnly = false
                };

                using (ExportOptionsDialog optionsDialog = new ExportOptionsDialog(options))
                {
                    if (optionsDialog.ShowDialog() == DialogResult.OK)
                    {
                        return (dialog.FileName, options);
                    }
                }

                return null;
            }
        }

        private bool SaveBitmap(Bitmap bitmap, string filePath, ExportOptions options)
        {
            ImageFormat imageFormat;
            ImageCodecInfo codecInfo = null;
            EncoderParameters encoderParams = null;

            switch (options.Format)
            {
                case ExportFormat.PNG:
                    imageFormat = ImageFormat.Png;
                    break;
                case ExportFormat.JPG:
                    imageFormat = ImageFormat.Jpeg;
                    codecInfo = GetEncoderInfo(ImageFormat.Jpeg);
                    if (codecInfo != null)
                    {
                        encoderParams = new EncoderParameters(1);
                        int qualityValue = Math.Max(1, Math.Min(100, options.Quality));
                        encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, (long)qualityValue);
                    }
                    break;
                case ExportFormat.BMP:
                    imageFormat = ImageFormat.Bmp;
                    break;
                default:
                    imageFormat = ImageFormat.Png;
                    break;
            }

            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (codecInfo != null && encoderParams != null)
            {
                bitmap.Save(filePath, codecInfo, encoderParams);
                encoderParams.Dispose();
            }
            else
            {
                bitmap.Save(filePath, imageFormat);
            }

            return true;
        }

        private bool DrawShape(Graphics g, Shape shape)
        {
            if (shape.Opacity >= 1.0f)
            {
                shape.Draw(g);
                return true;
            }

            if (shape.Opacity <= 0f) return false;

            float alpha = Math.Max(0f, Math.Min(1f, shape.Opacity));

            Rectangle bounds = Rectangle.Ceiling(shape.Bounds);
            if (bounds.Width <= 0 || bounds.Height <= 0) return false;

            int padding = (int)shape.StrokeWidth + 5;
            int bmpWidth = bounds.Width + padding * 2;
            int bmpHeight = bounds.Height + padding * 2;

            using (Bitmap tempBitmap = new Bitmap(bmpWidth, bmpHeight, PixelFormat.Format32bppArgb))
            {
                using (Graphics tempG = Graphics.FromImage(tempBitmap))
                {
                    tempG.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    tempG.TranslateTransform(-bounds.X + padding, -bounds.Y + padding);
                    shape.Draw(tempG);
                }

                ColorMatrix colorMatrix = new ColorMatrix
                {
                    Matrix33 = alpha
                };

                using (ImageAttributes attributes = new ImageAttributes())
                {
                    attributes.SetColorMatrix(colorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                    Rectangle destRect = new Rectangle(
                        bounds.X - padding,
                        bounds.Y - padding,
                        bmpWidth,
                        bmpHeight
                    );

                    g.DrawImage(tempBitmap, destRect, 0, 0, bmpWidth, bmpHeight, GraphicsUnit.Pixel, attributes);
                }
            }

            return true;
        }

        private static ImageCodecInfo GetEncoderInfo(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == format.Guid)
                    return codec;
            }
            return null;
        }
    }

    internal class ExportOptionsDialog : Form
    {
        private ExportOptions _options;

        private ComboBox cmbFormat;
        private NumericUpDown nudWidth;
        private NumericUpDown nudHeight;
        private CheckBox chkTransparent;
        private NumericUpDown nudQuality;
        private CheckBox chkSelectedOnly;
        private Button btnExport;
        private Button btnCancel;
        private Label lblQuality;

        public ExportOptionsDialog(ExportOptions options)
        {
            _options = options;
            InitializeControls();
            LoadValues();
        }

        private void InitializeControls()
        {
            Text = "Export Options";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(350, 320);

            Label lblFormat = new Label { Text = "Format:", Location = new Point(15, 20), AutoSize = true };
            cmbFormat = new ComboBox
            {
                Location = new Point(130, 17),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 195
            };
            cmbFormat.Items.AddRange(new object[] { "PNG", "JPG", "BMP" });

            Label lblWidth = new Label { Text = "Width:", Location = new Point(15, 55), AutoSize = true };
            nudWidth = new NumericUpDown
            {
                Location = new Point(130, 52),
                Minimum = 1,
                Maximum = 10000,
                Width = 195
            };

            Label lblHeight = new Label { Text = "Height:", Location = new Point(15, 90), AutoSize = true };
            nudHeight = new NumericUpDown
            {
                Location = new Point(130, 87),
                Minimum = 1,
                Maximum = 10000,
                Width = 195
            };

            chkTransparent = new CheckBox
            {
                Text = "Transparent background (PNG only)",
                Location = new Point(15, 125),
                AutoSize = true
            };

            lblQuality = new Label { Text = "Quality (1-100):", Location = new Point(15, 160), AutoSize = true };
            nudQuality = new NumericUpDown
            {
                Location = new Point(130, 157),
                Minimum = 1,
                Maximum = 100,
                Width = 195
            };

            chkSelectedOnly = new CheckBox
            {
                Text = "Export selected objects only",
                Location = new Point(15, 195),
                AutoSize = true
            };

            btnExport = new Button
            {
                Text = "Export",
                DialogResult = DialogResult.OK,
                Location = new Point(155, 275),
                Width = 85
            };

            btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(250, 275),
                Width = 85
            };

            Controls.AddRange(new Control[]
            {
                lblFormat, cmbFormat,
                lblWidth, nudWidth,
                lblHeight, nudHeight,
                chkTransparent,
                lblQuality, nudQuality,
                chkSelectedOnly,
                btnExport, btnCancel
            });

            AcceptButton = btnExport;
            CancelButton = btnCancel;

            cmbFormat.SelectedIndexChanged += CmbFormat_SelectedIndexChanged;
        }

        private void LoadValues()
        {
            cmbFormat.SelectedIndex = (int)_options.Format;
            nudWidth.Value = _options.Width;
            nudHeight.Value = _options.Height;
            chkTransparent.Checked = _options.Transparent;
            nudQuality.Value = _options.Quality;
            chkSelectedOnly.Checked = _options.ExportSelectedOnly;
            UpdateQualityVisibility();
        }

        private void CmbFormat_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateQualityVisibility();
        }

        private void UpdateQualityVisibility()
        {
            bool isJpg = cmbFormat.SelectedIndex == 1;
            nudQuality.Enabled = isJpg;
            lblQuality.Enabled = isJpg;
            if (!isJpg)
            {
                chkTransparent.Enabled = cmbFormat.SelectedIndex == 0;
                if (!chkTransparent.Enabled)
                    chkTransparent.Checked = false;
            }
            else
            {
                chkTransparent.Enabled = false;
                chkTransparent.Checked = false;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            if (DialogResult == DialogResult.OK)
            {
                _options.Format = (ExportFormat)cmbFormat.SelectedIndex;
                _options.Width = (int)nudWidth.Value;
                _options.Height = (int)nudHeight.Value;
                _options.Transparent = chkTransparent.Checked;
                _options.Quality = (int)nudQuality.Value;
                _options.ExportSelectedOnly = chkSelectedOnly.Checked;
            }
        }
    }
}
