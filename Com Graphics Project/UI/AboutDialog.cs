using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.UI
{
    public class AboutDialog : Form
    {
        private const string ProfileImagePath = @"Assets\Images\developer.jpeg";
        private const int TITLE_BAR_H = 36;
        private const int CLOSE_BTN_SIZE = 36;
        private const int CARD_PAD = 12;
        private const int CONTENT_PAD_X = 24;

        private Bitmap _profileImage;
        private Point _dragOrigin;
        private bool _hoverClose;
        private int _contentHeight;

        public AboutDialog()
        {
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(720, 820);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = ThemeManager.Background;
            DoubleBuffered = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            AutoScroll = true;

            LoadProfileImage();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            MouseDown += (s, e) => { if (e.Button == MouseButtons.Left && e.Y < TITLE_BAR_H) { _dragOrigin = e.Location; } };
            MouseMove += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && _dragOrigin != Point.Empty)
                    Location = new Point(Location.X + e.X - _dragOrigin.X, Location.Y + e.Y - _dragOrigin.Y);
                bool hover = new Rectangle(ClientSize.Width - CLOSE_BTN_SIZE, 0, CLOSE_BTN_SIZE, TITLE_BAR_H).Contains(e.Location);
                if (hover != _hoverClose) { _hoverClose = hover; Invalidate(new Rectangle(0, 0, ClientSize.Width, TITLE_BAR_H)); }
            };
            MouseUp += (s, e) => { _dragOrigin = Point.Empty; };
        }

        private void LoadProfileImage()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                if (exeDir == null) return;
                string path = Path.Combine(exeDir, ProfileImagePath);
                if (File.Exists(path))
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                        _profileImage = new Bitmap(fs);
                }
            }
            catch { _profileImage = null; }
        }

        private static string S(string s) => s ?? string.Empty;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (g == null) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = ClientSize.Width;
            int contentW = w - CONTENT_PAD_X * 2;

            // Title bar background (drawn in viewport coordinates, not scrolled)
            using (var bg = new SolidBrush(ThemeManager.TitleBar))
                g.FillRectangle(bg, 0, 0, w, TITLE_BAR_H);
            using (var pen = new Pen(ThemeManager.Border))
                g.DrawLine(pen, 0, TITLE_BAR_H, w, TITLE_BAR_H);

            using (var brush = new SolidBrush(ThemeManager.Text))
                g.DrawString("About Graphics Studio Pro", ThemeManager.FontBold, brush, 12, 9);

            Rectangle closeRect = new Rectangle(w - CLOSE_BTN_SIZE, 0, CLOSE_BTN_SIZE, TITLE_BAR_H);
            if (_hoverClose)
                using (var br = new SolidBrush(ThemeManager.Error))
                    g.FillRectangle(br, closeRect);
            ThemeManager.DrawCloseX(g, closeRect, Color.White, 2);

            // Apply scroll offset for content
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

            int y = TITLE_BAR_H + 20;

            y = DrawDescriptionCard(g, CONTENT_PAD_X, y, contentW);
            y = DrawFeaturesCard(g, CONTENT_PAD_X, y, contentW);
            y = DrawDeveloperCard(g, CONTENT_PAD_X, y, contentW);
            y = DrawTechnologiesCard(g, CONTENT_PAD_X, y, contentW);
            y = DrawContactCard(g, CONTENT_PAD_X, y, contentW);

            // Footer
            y += 8;
            using (var brush = new SolidBrush(ThemeManager.TextDim))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(S("\u00A9 2026 Graphics Studio Pro    |    Computer Graphics Project"),
                    ThemeManager.FontSmall, brush, new RectangleF(0, y, w, 20), sf);
            }
            y += 32;

            _contentHeight = y;

            // Set scroll range if content overflows viewport
            int viewportH = ClientSize.Height;
            int totalNeeded = TITLE_BAR_H + 20 + (_contentHeight - TITLE_BAR_H - 20) + 60;
            if (totalNeeded > viewportH)
                AutoScrollMinSize = new Size(0, totalNeeded - viewportH + 20);
            else
                AutoScrollMinSize = Size.Empty;

            g.ResetTransform();
        }

        private int DrawHeaderCard(Graphics g, int x, int y, int w)
        {
            int cardH = 90;
            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int iconSize = 44;
            int iconX = x + 20;
            int iconY = y + (cardH - iconSize) / 2;
            Rectangle iconRect = new Rectangle(iconX, iconY, iconSize, iconSize);
            using (var path = ThemeManager.GetRoundedPath(iconRect, 10))
            {
                using (var brush = new SolidBrush(ThemeManager.Accent))
                    g.FillPath(brush, path);
                using (var pen = new Pen(Color.White, 2.5f))
                {
                    int cx = iconX + iconSize / 2;
                    int cy = iconY + iconSize / 2;
                    g.DrawLine(pen, cx - 8, cy + 10, cx + 6, cy - 12);
                    g.DrawLine(pen, cx + 6, cy - 12, cx + 10, cy - 8);
                    g.DrawLine(pen, cx - 8, cy + 10, cx - 12, cy + 10);
                }
            }

            int textX = iconX + iconSize + 16;
            using (var font = new Font("Segoe UI", 18f, FontStyle.Bold))
            using (var brush = new SolidBrush(ThemeManager.Text))
                g.DrawString("Graphics Studio Pro", font, brush, textX, y + 20);

            using (var brush = new SolidBrush(ThemeManager.TextSecondary))
                g.DrawString("Version 1.0", ThemeManager.FontRegular, brush, textX, y + 56);

            return y + cardH + CARD_PAD;
        }

        private void DrawProfileImage(Graphics g, int x, int y, int size)
        {
            Rectangle imgRect = new Rectangle(x, y, size, size);
            try
            {
                if (_profileImage != null)
                {
                    using (var path = ThemeManager.GetRoundedPath(imgRect, size / 2))
                    {
                        g.SetClip(path);
                        g.DrawImage(_profileImage, imgRect);
                        g.ResetClip();
                    }
                    using (var penPath = ThemeManager.GetRoundedPath(imgRect, size / 2))
                    using (var pen = new Pen(ThemeManager.Accent, 2))
                        g.DrawPath(pen, penPath);
                }
                else
                {
                    DrawDefaultProfileIcon(g, imgRect);
                }
            }
            catch
            {
                DrawDefaultProfileIcon(g, imgRect);
            }
        }

        private void DrawDefaultProfileIcon(Graphics g, Rectangle imgRect)
        {
            using (var path = ThemeManager.GetRoundedPath(imgRect, imgRect.Width / 2))
            using (var brush = new SolidBrush(ThemeManager.HoverLight))
                g.FillPath(brush, path);
            using (var pen = new Pen(ThemeManager.TextDim, 1.5f))
            {
                g.DrawEllipse(pen, imgRect.X + imgRect.Width / 2 - 13, imgRect.Y + 14, 26, 26);
                g.DrawArc(pen, imgRect.X + imgRect.Width / 2 - 23, imgRect.Y + 44, 46, 30, 180, 180);
            }
        }

        private int DrawDescriptionCard(Graphics g, int x, int y, int w)
        {
            string text = "Graphics Studio Pro is a professional 2D Computer Graphics application " +
                          "developed using C# Windows Forms.\n\n" +
                          "The application demonstrates fundamental Computer Graphics concepts " +
                          "through interactive drawing, editing, transformation and filling algorithms.";

            int padY = 16;
            int titleH = 24;

            SizeF textSize = g.MeasureString(S(text), ThemeManager.FontRegular, w - 48);
            int cardH = padY + titleH + 8 + (int)textSize.Height + 16;

            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int cx = x + 20;
            int cy = y + padY;

            using (var brush = new SolidBrush(ThemeManager.Accent))
                g.DrawString("Project Description", ThemeManager.FontTitle, brush, cx, cy);
            cy += titleH;

            using (var pen = new Pen(ThemeManager.Accent, 2))
                g.DrawLine(pen, cx, cy - 4, cx + 40, cy - 4);
            cy += 4;

            using (var brush = new SolidBrush(ThemeManager.TextSecondary))
                g.DrawString(S(text), ThemeManager.FontRegular, brush, new RectangleF(cx, cy, w - 48, textSize.Height + 4));

            return y + cardH + CARD_PAD;
        }

        private int DrawFeaturesCard(Graphics g, int x, int y, int w)
        {
            int padY = 16;
            int titleH = 24;
            int sectionLineH = 22;
            int bulletLineH = 20;
            int colW = (w - 48) / 3;

            int cardH = padY + titleH + 8 + 320;

            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int cx = x + 20;
            int cy = y + padY;

            using (var brush = new SolidBrush(ThemeManager.Accent))
                g.DrawString("Features", ThemeManager.FontTitle, brush, cx, cy);
            cy += titleH;
            using (var pen = new Pen(ThemeManager.Accent, 2))
                g.DrawLine(pen, cx, cy - 4, cx + 40, cy - 4);
            cy += 4;

            int col1X = cx;
            int col2X = cx + colW;
            int col3X = cx + colW * 2;

            int col1Y = cy;
            int col2Y = cy;
            int col3Y = cy;

            col1Y = DrawFeatureSection(g, col1X, col1Y, colW, "Shapes", new string[]
            {
                "Rectangle", "Rounded Rectangle", "Triangle",
                "Circle", "Polygon", "Line"
            }, sectionLineH, bulletLineH);

            col1Y += 8;
            col1Y = DrawFeatureSection(g, col1X, col1Y, colW, "Tools", new string[]
            {
                "Select", "Color Picker", "Eraser", "Boundary Fill", "Flood Fill"
            }, sectionLineH, bulletLineH);

            col2Y = DrawFeatureSection(g, col2X, col2Y, colW, "Transformations", new string[]
            {
                "Translation", "Rotation", "Scaling", "Reflection", "Shear"
            }, sectionLineH, bulletLineH);

            col2Y += 8;
            col2Y = DrawFeatureSection(g, col2X, col2Y, colW, "Algorithms", new string[]
            {
                "Boundary Fill", "Flood Fill",
                "4-Connected Fill", "8-Connected Fill"
            }, sectionLineH, bulletLineH);

            col3Y = DrawFeatureSection(g, col3X, col3Y, colW, "Other Features", new string[]
            {
                "Layers", "Properties", "Colors", "Transform",
                "PNG Export", "JPG Export"
            }, sectionLineH, bulletLineH);

            return y + cardH + CARD_PAD;
        }

        private int DrawFeatureSection(Graphics g, int x, int y, int maxW, string sectionTitle, string[] items, int headerH, int itemH)
        {
            using (var headerBrush = new SolidBrush(ThemeManager.Text))
                g.DrawString(S(sectionTitle), ThemeManager.FontBold, headerBrush, x, y);
            y += headerH;

            using (var bulletBrush = new SolidBrush(ThemeManager.TextSecondary))
            using (var dotBrush = new SolidBrush(ThemeManager.TextDim))
            {
                for (int i = 0; i < items.Length; i++)
                {
                    g.DrawString("\u2022", ThemeManager.FontRegular, dotBrush, x + 4, y);
                    g.DrawString(S(items[i]), ThemeManager.FontRegular, bulletBrush, x + 18, y);
                    y += itemH;
                }
            }
            return y;
        }

        private int DrawDeveloperCard(Graphics g, int x, int y, int w)
        {
            int padY = 16;
            int titleH = 24;
            int lineH = 22;
            int photoSize = 90;
            int photoX = x + 20;
            int textLeftX = photoX + photoSize + 20;

            string[] lines = new string[]
            {
                "Developed by",
                "Faiza Ibrahim Abdullahi",
                "",
                "Jazeera University",
                "Course: Computer Graphics",
                "Supervisor: Eng. Karama"
            };

            int textBlockH = 0;
            for (int i = 0; i < lines.Length; i++)
                textBlockH += string.IsNullOrEmpty(lines[i]) ? lineH / 2 : lineH;

            int cardH = padY + titleH + 8 + Math.Max(photoSize, textBlockH) + 20;

            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int cx = x + 20;
            int cy = y + padY;

            using (var brush = new SolidBrush(ThemeManager.Accent))
                g.DrawString("Developer Information", ThemeManager.FontTitle, brush, cx, cy);
            cy += titleH;

            using (var pen = new Pen(ThemeManager.Accent, 2))
                g.DrawLine(pen, cx, cy - 4, cx + 40, cy - 4);
            cy += 4;

            int textY = cy + 4;
            int photoY = cy + 4;

            DrawProfileImage(g, photoX, photoY, photoSize);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = S(lines[i]);
                if (string.IsNullOrEmpty(line))
                {
                    textY += lineH / 2;
                    continue;
                }

                bool isName = (i == 1);
                bool isUniversity = (i == 3);

                if (isName)
                {
                    using (var font = new Font("Segoe UI", 10.5f, FontStyle.Bold))
                    using (var brush = new SolidBrush(ThemeManager.Text))
                        g.DrawString(line, font, brush, textLeftX, textY);
                }
                else if (isUniversity)
                {
                    using (var font = new Font("Segoe UI", 10f, FontStyle.Bold))
                    using (var brush = new SolidBrush(ThemeManager.TextSecondary))
                        g.DrawString(line, font, brush, textLeftX, textY);
                }
                else
                {
                    using (var brush = new SolidBrush(ThemeManager.TextSecondary))
                        g.DrawString(line, ThemeManager.FontRegular, brush, textLeftX, textY);
                }
                textY += lineH;
            }

            return y + cardH + CARD_PAD;
        }

        private int DrawTechnologiesCard(Graphics g, int x, int y, int w)
        {
            int padY = 16;
            int titleH = 24;
            int rowH = 22;
            int cardH = padY + titleH + 8 + rowH * 4 + 10;

            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int cx = x + 20;
            int cy = y + padY;

            using (var brush = new SolidBrush(ThemeManager.Accent))
                g.DrawString("Technologies Used", ThemeManager.FontTitle, brush, cx, cy);
            cy += titleH;
            using (var pen = new Pen(ThemeManager.Accent, 2))
                g.DrawLine(pen, cx, cy - 4, cx + 40, cy - 4);
            cy += 4;

            string[,] techs = new string[,]
            {
                { "Language", "C#" },
                { "Framework", ".NET Windows Forms" },
                { "Graphics Library", "System.Drawing (GDI+)" },
                { "IDE", "Visual Studio 2022" }
            };

            using (var labelBrush = new SolidBrush(ThemeManager.Text))
            using (var valueBrush = new SolidBrush(ThemeManager.TextSecondary))
            {
                for (int i = 0; i < techs.GetLength(0); i++)
                {
                    g.DrawString(S(techs[i, 0]), ThemeManager.FontBold, labelBrush, cx + 4, cy);
                    g.DrawString(S(techs[i, 1]), ThemeManager.FontRegular, valueBrush, cx + 160, cy);
                    cy += rowH;
                }
            }

            return y + cardH + CARD_PAD;
        }

        private int DrawContactCard(Graphics g, int x, int y, int w)
        {
            return DrawCard(g, x, y, w, "Contact", new string[]
            {
                "Jazeera University",
                "Computer Graphics Course"
            });
        }

        private int DrawCard(Graphics g, int x, int y, int w, string title, string[] lines)
        {
            int lineH = 20;
            int padY = 16;
            int titleH = 24;
            int contentH = lines.Length * lineH;
            int cardH = padY + titleH + contentH + 10;

            Rectangle card = new Rectangle(x, y, w, cardH);
            ThemeManager.DrawRoundedRectangle(g, card, 8, ThemeManager.Panel, ThemeManager.Border);

            int cx = x + 20;
            int cy = y + padY;

            using (var brush = new SolidBrush(ThemeManager.Accent))
                g.DrawString(S(title), ThemeManager.FontTitle, brush, cx, cy);
            cy += titleH;

            using (var pen = new Pen(ThemeManager.Accent, 2))
                g.DrawLine(pen, cx, cy - 4, cx + 40, cy - 4);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = S(lines[i]);
                if (string.IsNullOrEmpty(line))
                {
                    cy += lineH / 2;
                    continue;
                }

                using (var brush = new SolidBrush(ThemeManager.TextSecondary))
                    g.DrawString(line, ThemeManager.FontRegular, brush, cx + 4, cy);
                cy += lineH;
            }

            return y + cardH + CARD_PAD;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            int w = ClientSize.Width;

            Rectangle closeRect = new Rectangle(w - CLOSE_BTN_SIZE, 0, CLOSE_BTN_SIZE, TITLE_BAR_H);
            if (closeRect.Contains(e.Location))
            {
                Close();
                return;
            }


        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
    }
}
