using System.Drawing;
using System.Drawing.Drawing2D;
using Com_Graphics_Project.Managers;
using Com_Graphics_Project.Shapes;
using Com_Graphics_Project.Utilities;

namespace Com_Graphics_Project.Engine
{
    public class CanvasRenderer
    {
        private readonly HandleRenderer _handleRenderer = new HandleRenderer();

        public void Render(Graphics g, ShapeManager shapeManager, Shape previewShape, List<PointF> polygonVertices,
            SelectionManager selectionManager, ResizeHandle hoveredHandle)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (var shape in shapeManager.Shapes)
            {
                if (shape.IsVisible)
                {
                    var state = g.Save();
                    shape.Draw(g);
                    g.Restore(state);
                }
            }

            if (selectionManager != null)
            {
                foreach (var shape in selectionManager.SelectedShapes)
                {
                    if (shape.IsVisible)
                    {
                        _handleRenderer.DrawSelection(g, shape, hoveredHandle);
                    }
                }
            }

            if (previewShape != null)
            {
                var state = g.Save();
                previewShape.Draw(g);
                g.Restore(state);
            }

            if (polygonVertices != null && polygonVertices.Count > 0)
            {
                using var pen = new Pen(Color.FromArgb(128, Color.DodgerBlue), 1.5f) { DashStyle = DashStyle.Dash };
                if (polygonVertices.Count >= 2)
                {
                    g.DrawLines(pen, polygonVertices.ToArray());
                }
                foreach (var v in polygonVertices)
                {
                    g.FillEllipse(Brushes.White, v.X - 4, v.Y - 4, 8, 8);
                    g.DrawEllipse(Pens.DodgerBlue, v.X - 4, v.Y - 4, 8, 8);
                }
            }
        }
    }
}
