using System;

namespace Com_Graphics_Project.Managers
{
    public class StatusManager
    {
        private string _mousePosition = "X: 0  Y: 0";
        private string _canvasSize = "1920 x 1080";
        private string _zoomLevel = "100%";
        private string _currentTool = "Select";
        private string _selectedObject = "None";
        private string _statusText = "Ready";

        public string MousePosition
        {
            get => _mousePosition;
            set { _mousePosition = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string CanvasSizeText
        {
            get => _canvasSize;
            set { _canvasSize = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string ZoomLevel
        {
            get => _zoomLevel;
            set { _zoomLevel = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string CurrentToolName
        {
            get => _currentTool;
            set { _currentTool = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string SelectedObject
        {
            get => _selectedObject;
            set { _selectedObject = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; StatusChanged?.Invoke(this, EventArgs.Empty); }
        }

        public string ObjectWidth { get; set; } = "";
        public string ObjectHeight { get; set; } = "";
        public string ObjectRotation { get; set; } = "";
        public string ObjectScale { get; set; } = "";
        public string FillColorText { get; set; } = "";
        public string BorderColorText { get; set; } = "";

        public event EventHandler StatusChanged;

        public void UpdateMousePosition(float x, float y)
        {
            _mousePosition = $"X: {x:F0}  Y: {y:F0}";
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UpdateZoom(float zoom)
        {
            _zoomLevel = $"{zoom * 100:F0}%";
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UpdateSelectedShapeInfo(Shapes.Shape shape)
        {
            if (shape != null)
            {
                _selectedObject = shape.Type.ToString();
                ObjectWidth = $"W: {shape.Bounds.Width:F0}";
                ObjectHeight = $"H: {shape.Bounds.Height:F0}";
                ObjectRotation = $"R: {shape.Rotation:F0}";
                ObjectScale = $"S: {shape.Scale:F2}";
                FillColorText = $"Fill: {shape.FillColor.Name}";
                BorderColorText = $"Stroke: {shape.StrokeColor.Name}";
            }
            else
            {
                _selectedObject = "None";
                ObjectWidth = "";
                ObjectHeight = "";
                ObjectRotation = "";
                ObjectScale = "";
                FillColorText = "";
                BorderColorText = "";
            }
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetReady()
        {
            _statusText = "Ready";
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetMessage(string message)
        {
            _statusText = message;
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
