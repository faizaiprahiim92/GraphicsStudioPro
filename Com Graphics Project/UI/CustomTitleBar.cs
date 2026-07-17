using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Com_Graphics_Project.Core;

namespace Com_Graphics_Project.UI
{
    public class CustomTitleBar : Control
    {
        private bool _isMaximized;
        private int _hoverButton = -1;
        private bool _isDragging;
        private Point _dragOffset;
        private Form _parentForm;
        private string _projectName = "Untitled";

        private Rectangle MinimizeRect => new Rectangle(Width - 105, 0, 35, ThemeManager.TitleBarHeight);
        private Rectangle MaximizeRect => new Rectangle(Width - 70, 0, 35, ThemeManager.TitleBarHeight);
        private Rectangle CloseRect => new Rectangle(Width - 35, 0, 35, ThemeManager.TitleBarHeight);

        public string ProjectName
        {
            get => _projectName;
            set { _projectName = value; Invalidate(); }
        }

        public CustomTitleBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = ThemeManager.TitleBarHeight;
            BackColor = ThemeManager.TitleBar;
        }

        public void SetParentForm(Form form)
        {
            _parentForm = form;
            _isMaximized = form.WindowState == FormWindowState.Maximized;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bg = new SolidBrush(ThemeManager.TitleBar))
                g.FillRectangle(bg, ClientRectangle);

            DrawLogo(g);
            DrawTitle(g);
            DrawProjectName(g);
            DrawWindowButtons(g);

            using (Pen sepPen = new Pen(ThemeManager.Separator))
                g.DrawLine(sepPen, 0, Height - 1, Width, Height - 1);
        }

        private void DrawLogo(Graphics g)
        {
            Rectangle logoRect = new Rectangle(12, 7, 20, 20);
            float cx = logoRect.X + logoRect.Width / 2f;
            float cy = logoRect.Y + logoRect.Height / 2f;

            PointF[] diamond = new PointF[]
            {
                new PointF(cx, cy - 9),
                new PointF(cx + 7, cy),
                new PointF(cx, cy + 9),
                new PointF(cx - 7, cy)
            };

            using (LinearGradientBrush brush = new LinearGradientBrush(logoRect, ThemeManager.Accent, ThemeManager.AccentLight, 45f))
            {
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddPolygon(diamond);
                    g.FillPath(brush, path);
                }
            }
        }

        private void DrawTitle(Graphics g)
        {
            string title = "Graphics Studio Pro";
            Rectangle titleRect = new Rectangle(40, 0, 220, ThemeManager.TitleBarHeight);
            TextRenderer.DrawText(g, title, ThemeManager.FontTitle, titleRect, ThemeManager.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void DrawProjectName(Graphics g)
        {
            string name = "— " + _projectName;
            Rectangle rect = new Rectangle(252, 0, 300, ThemeManager.TitleBarHeight);
            TextRenderer.DrawText(g, name, ThemeManager.FontRegular, rect, ThemeManager.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        private void DrawWindowButtons(Graphics g)
        {
            if (_hoverButton == 0)
            {
                using (SolidBrush hlBrush = new SolidBrush(ThemeManager.Hover))
                    g.FillRectangle(hlBrush, MinimizeRect);
                ThemeManager.DrawMinimizeLine(g, MinimizeRect, Color.White, 2);
            }
            else if (_hoverButton == 1)
            {
                using (SolidBrush hlBrush = new SolidBrush(ThemeManager.Hover))
                    g.FillRectangle(hlBrush, MaximizeRect);
                if (_isMaximized)
                    ThemeManager.DrawRestore(g, MaximizeRect, Color.White);
                else
                    ThemeManager.DrawMaximizeSquare(g, MaximizeRect, Color.White);
            }
            else if (_hoverButton == 2)
            {
                using (SolidBrush redBrush = new SolidBrush(Color.FromArgb(200, 196, 32, 32)))
                    g.FillRectangle(redBrush, CloseRect);
                ThemeManager.DrawCloseX(g, CloseRect, Color.White, 2);
            }
            else
            {
                ThemeManager.DrawMinimizeLine(g, MinimizeRect, ThemeManager.TextDim, 1);
                if (_isMaximized)
                    ThemeManager.DrawRestore(g, MaximizeRect, ThemeManager.TextDim, 1);
                else
                    ThemeManager.DrawMaximizeSquare(g, MaximizeRect, ThemeManager.TextDim, 1);
                ThemeManager.DrawCloseX(g, CloseRect, ThemeManager.TextDim, 1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int newHover = -1;
            if (MinimizeRect.Contains(e.Location)) newHover = 0;
            else if (MaximizeRect.Contains(e.Location)) newHover = 1;
            else if (CloseRect.Contains(e.Location)) newHover = 2;

            if (newHover != _hoverButton)
            {
                _hoverButton = newHover;
                Invalidate();
                Cursor = _hoverButton >= 0 ? Cursors.Hand : Cursors.Default;
            }

            if (_isDragging && _parentForm != null)
            {
                _parentForm.Location = new Point(
                    Screen.PrimaryScreen.WorkingArea.Left + e.X - _dragOffset.X,
                    Screen.PrimaryScreen.WorkingArea.Top + e.Y - _dragOffset.Y);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (MinimizeRect.Contains(e.Location))
                {
                    if (_parentForm != null)
                        _parentForm.WindowState = FormWindowState.Minimized;
                }
                else if (MaximizeRect.Contains(e.Location))
                {
                    if (_parentForm != null)
                    {
                        _isMaximized = !_isMaximized;
                        _parentForm.WindowState = _isMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
                    }
                }
                else if (CloseRect.Contains(e.Location))
                {
                    _parentForm?.Close();
                }
                else
                {
                    _isDragging = true;
                    _dragOffset = e.Location;
                    if (_isMaximized && _parentForm != null)
                    {
                        _isMaximized = false;
                        _parentForm.WindowState = FormWindowState.Normal;
                        _dragOffset = new Point(_parentForm.Width / 2, ThemeManager.TitleBarHeight / 2);
                    }
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverButton = -1;
            _isDragging = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            if (_parentForm == null) return;
            Point pos = PointToClient(Cursor.Position);
            if (!MinimizeRect.Contains(pos) && !CloseRect.Contains(pos))
            {
                _isMaximized = !_isMaximized;
                _parentForm.WindowState = _isMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
            }
        }
    }
}
