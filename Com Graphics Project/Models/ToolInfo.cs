using System.Drawing;

namespace Com_Graphics_Project.Models
{
    public enum ToolType
    {
        Select,
        Polygon,
        Rectangle,
        Circle,
        Ellipse,
        Triangle,
        Pentagon,
        Star,
        Arrow,
        Line,
        BezierCurve,
        Pencil,
        Brush,
        Eraser,
        Fill,
        BoundaryFill,
        FloodFill,
        ColorPicker,
        Text,
        RoundedRect
    }

    public class ToolInfo
    {
        public ToolType Type { get; set; }
        public string Name { get; set; }
        public string Tooltip { get; set; }
        public Keys ShortcutKey { get; set; }

        public ToolInfo(ToolType type, string name, string tooltip, Keys shortcut = Keys.None)
        {
            Type = type;
            Name = name;
            Tooltip = tooltip;
            ShortcutKey = shortcut;
        }
    }
}
