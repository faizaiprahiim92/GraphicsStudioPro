using System.Drawing;
using Com_Graphics_Project.Models;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Engine
{
    public static class ShapeFactory
    {
        public static Shape Create(ToolType tool, PointF start, PointF end)
        {
            return tool switch
            {
                ToolType.Rectangle => new RectangleShape(start, end),
                ToolType.Circle => new CircleShape(start, end),
                ToolType.Ellipse => new EllipseShape(start, end),
                ToolType.Line => new LineShape(start, end),
                ToolType.Triangle => new TriangleShape(start, end),
                ToolType.Pentagon => new PentagonShape(start, end),
                ToolType.Star => new StarShape(start, end),
                ToolType.Arrow => new ArrowShape(start, end),
                ToolType.RoundedRect => new RoundedRectShape(start, end),
                ToolType.Text => new TextShape(start, "Text"),
                _ => new RectangleShape(start, end)
            };
        }

        public static PolygonShape CreatePolygon(List<PointF> vertices, bool closed)
        {
            return new PolygonShape(vertices, closed);
        }

        public static PencilShape CreatePencil(List<PointF> points)
        {
            return new PencilShape(points);
        }
    }
}
