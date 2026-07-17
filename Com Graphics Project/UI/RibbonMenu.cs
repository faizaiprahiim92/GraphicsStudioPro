using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Com_Graphics_Project.Core;
using Com_Graphics_Project.Managers;

namespace Com_Graphics_Project.UI
{
    public class RibbonMenu : MenuStrip
    {
        private FillManager _fillManager;

        public event EventHandler<string> MenuClicked;

        public RibbonMenu()
        {
            BackColor = ThemeManager.Panel;
            ForeColor = ThemeManager.Text;
            Font = ThemeManager.FontRegular;
            Renderer = new RibbonMenuRenderer();
            GripMargin = Padding.Empty;
            Padding = Padding.Empty;
            Height = ThemeManager.MenuHeight;

            InitializeMenus();
        }

        public void SetFillManager(FillManager fillManager)
        {
            _fillManager = fillManager;
        }

        private void InitializeMenus()
        {
            Items.Add(CreateFileMenu());
            Items.Add(CreateEditMenu());
            Items.Add(CreateShapesMenu());
            Items.Add(CreateFillMenu());
            Items.Add(CreateHelpMenu());
        }

        private ToolStripMenuItem CreateFileMenu()
        {
            var menu = new ToolStripMenuItem("File");
            menu.DropDownItems.Add("New", null, (s, e) => OnMenuClicked("New"));
            menu.DropDownItems.Add("Open...", null, (s, e) => OnMenuClicked("Open..."));
            menu.DropDownItems.Add("Save", null, (s, e) => OnMenuClicked("Save"));
            menu.DropDownItems.Add("Save As...", null, (s, e) => OnMenuClicked("Save As..."));
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add("Export Image...", null, (s, e) => OnMenuClicked("Export Image..."));
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add("Exit", null, (s, e) => OnMenuClicked("Exit"));
            return menu;
        }

        private ToolStripMenuItem CreateEditMenu()
        {
            var menu = new ToolStripMenuItem("Edit");
            var undoItem = new ToolStripMenuItem("Undo", null, (s, e) => OnMenuClicked("Undo")) { ShortcutKeys = Keys.Control | Keys.Z };
            var redoItem = new ToolStripMenuItem("Redo", null, (s, e) => OnMenuClicked("Redo")) { ShortcutKeys = Keys.Control | Keys.Y };
            var cutItem = new ToolStripMenuItem("Cut", null, (s, e) => OnMenuClicked("Cut")) { ShortcutKeys = Keys.Control | Keys.X };
            var copyItem = new ToolStripMenuItem("Copy", null, (s, e) => OnMenuClicked("Copy")) { ShortcutKeys = Keys.Control | Keys.C };
            var pasteItem = new ToolStripMenuItem("Paste", null, (s, e) => OnMenuClicked("Paste")) { ShortcutKeys = Keys.Control | Keys.V };
            var dupItem = new ToolStripMenuItem("Duplicate", null, (s, e) => OnMenuClicked("Duplicate")) { ShortcutKeys = Keys.Control | Keys.D };
            var deleteItem = new ToolStripMenuItem("Delete", null, (s, e) => OnMenuClicked("Delete")) { ShortcutKeys = Keys.Delete };
            var selectAllItem = new ToolStripMenuItem("Select All", null, (s, e) => OnMenuClicked("Select All")) { ShortcutKeys = Keys.Control | Keys.A };
            var deselectItem = new ToolStripMenuItem("Deselect", null, (s, e) => OnMenuClicked("Deselect"));

            menu.DropDownItems.Add(undoItem);
            menu.DropDownItems.Add(redoItem);
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(cutItem);
            menu.DropDownItems.Add(copyItem);
            menu.DropDownItems.Add(pasteItem);
            menu.DropDownItems.Add(dupItem);
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(deleteItem);
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(selectAllItem);
            menu.DropDownItems.Add(deselectItem);
            return menu;
        }

        private ToolStripMenuItem CreateShapesMenu()
        {
            var menu = new ToolStripMenuItem("Shapes");
            menu.DropDownItems.Add("Rectangle", null, (s, e) => OnMenuClicked("Rectangle"));
            menu.DropDownItems.Add("Rounded Rect", null, (s, e) => OnMenuClicked("Rounded Rect"));
            menu.DropDownItems.Add("Triangle", null, (s, e) => OnMenuClicked("Triangle"));
            menu.DropDownItems.Add("Circle", null, (s, e) => OnMenuClicked("Circle"));
            menu.DropDownItems.Add("Polygon", null, (s, e) => OnMenuClicked("Polygon"));
            menu.DropDownItems.Add("Line", null, (s, e) => OnMenuClicked("Line"));
            menu.DropDownItems.Add("Text", null, (s, e) => OnMenuClicked("Text"));
            return menu;
        }

        private ToolStripMenuItem CreateFillMenu()
        {
            var menu = new ToolStripMenuItem("Fill");
            menu.Name = "Fill";

            menu.DropDownItems.Add("Boundary Fill", null, (s, e) => OnMenuClicked("Boundary Fill"));
            menu.DropDownItems.Add("Flood Fill", null, (s, e) => OnMenuClicked("Flood Fill"));
            menu.DropDownItems.Add(new ToolStripSeparator());

            var connectivityItem = new ToolStripMenuItem("Connectivity");
            connectivityItem.Name = "Connectivity";
            var fourItem = new ToolStripMenuItem("4 Connected", null, (s, e) =>
            {
                UpdateConnectivityCheck(FillConnectivity.FourConnected);
                OnMenuClicked("4 Connected");
            });
            fourItem.Name = "4 Connected";
            var eightItem = new ToolStripMenuItem("8 Connected", null, (s, e) =>
            {
                UpdateConnectivityCheck(FillConnectivity.EightConnected);
                OnMenuClicked("8 Connected");
            });
            eightItem.Name = "8 Connected";
            fourItem.Checked = true;
            connectivityItem.DropDownItems.Add(fourItem);
            connectivityItem.DropDownItems.Add(eightItem);
            menu.DropDownItems.Add(connectivityItem);

            return menu;
        }

        private void UpdateConnectivityCheck(FillConnectivity connectivity)
        {
            var fillMenu = Items["Fill"] as ToolStripMenuItem;
            if (fillMenu == null) return;
            var connectivityItem = fillMenu.DropDownItems["Connectivity"] as ToolStripMenuItem;
            if (connectivityItem == null) return;
            foreach (ToolStripMenuItem item in connectivityItem.DropDownItems)
            {
                item.Checked = item.Text == (connectivity == FillConnectivity.FourConnected ? "4 Connected" : "8 Connected");
            }
        }

        private ToolStripMenuItem CreateHelpMenu()
        {
            var menu = new ToolStripMenuItem("Help");
            menu.DropDownItems.Add("About Graphics Studio Pro", null, (s, e) => OnMenuClicked("About"));
            return menu;
        }

        private void OnMenuClicked(string text)
        {
            MenuClicked?.Invoke(this, text);
        }

        private class RibbonMenuRenderer : ToolStripProfessionalRenderer
        {
            public RibbonMenuRenderer()
            {
                RoundedEdges = false;
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip is ToolStripDropDown)
                {
                    using (var brush = new SolidBrush(ThemeManager.Panel))
                        e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.ToolStrip.Size));
                }
                else
                {
                    base.OnRenderToolStripBackground(e);
                }
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (e.Item.IsOnDropDown)
                {
                    if (e.Item.Selected)
                    {
                        using (var brush = new SolidBrush(ThemeManager.HoverSubtle))
                            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                    }
                }
                else
                {
                    if (e.Item.Pressed || (e.Item as ToolStripMenuItem)?.DropDown.Visible == true)
                    {
                        using (var brush = new SolidBrush(ThemeManager.Accent))
                            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                    }
                    else if (e.Item.Selected)
                    {
                        using (var brush = new SolidBrush(ThemeManager.HoverSubtle))
                            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
                    }
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if ((e.Item.Pressed || ((e.Item as ToolStripMenuItem)?.DropDown.Visible == true)) && !e.Item.IsOnDropDown)
                    e.TextColor = Color.White;
                else if (e.Item.Selected && e.Item.IsOnDropDown)
                    e.TextColor = ThemeManager.Text;
                else
                    e.TextColor = ThemeManager.TextSecondary;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using (var pen = new Pen(ThemeManager.Separator))
                    e.Graphics.DrawLine(pen, e.Item.ContentRectangle.Left + 4, e.Item.Height / 2,
                        e.Item.ContentRectangle.Right - 4, e.Item.Height / 2);
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
            {
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip is ToolStripDropDown)
                {
                    using (var pen = new Pen(ThemeManager.BorderLight))
                        e.Graphics.DrawRectangle(pen, new Rectangle(Point.Empty,
                            new Size(e.ToolStrip.Width - 1, e.ToolStrip.Height - 1)));
                }
            }

            protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
            {
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = ThemeManager.TextSecondary;
                base.OnRenderArrow(e);
            }
        }
    }
}
