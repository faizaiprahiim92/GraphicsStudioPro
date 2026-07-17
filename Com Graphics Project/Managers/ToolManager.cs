using System;
using Com_Graphics_Project.Models;

namespace Com_Graphics_Project.Managers
{
    public class ToolManager
    {
        private ToolType _currentTool = ToolType.Select;

        public ToolType CurrentTool => _currentTool;
        public string CurrentToolName => _currentTool.ToString();

        public event EventHandler<ToolType> ToolChanged;

        public void SetTool(ToolType tool)
        {
            if (_currentTool != tool)
            {
                _currentTool = tool;
                ToolChanged?.Invoke(this, tool);
            }
        }

        public void SetSelectTool()
        {
            SetTool(ToolType.Select);
        }

        public bool IsDrawingTool()
        {
            switch (_currentTool)
            {
                case ToolType.Rectangle:
                case ToolType.RoundedRect:
                case ToolType.Circle:
                case ToolType.Ellipse:
                case ToolType.Triangle:
                case ToolType.Polygon:
                case ToolType.Pentagon:
                case ToolType.Star:
                case ToolType.Arrow:
                case ToolType.Line:
                case ToolType.BezierCurve:
                case ToolType.Pencil:
                case ToolType.Brush:
                case ToolType.Text:
                    return true;
                default:
                    return false;
            }
        }

        public bool IsSelectionTool()
        {
            return _currentTool == ToolType.Select;
        }

        public bool IsModificationTool()
        {
            return _currentTool == ToolType.Eraser || _currentTool == ToolType.Fill ||
                   _currentTool == ToolType.BoundaryFill || _currentTool == ToolType.FloodFill;
        }

        public bool IsFillTool()
        {
            return _currentTool == ToolType.Fill ||
                   _currentTool == ToolType.BoundaryFill ||
                   _currentTool == ToolType.FloodFill;
        }
    }
}
