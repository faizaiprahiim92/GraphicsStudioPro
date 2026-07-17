using System.Drawing;

namespace Com_Graphics_Project.Engine
{
    public enum StepType
    {
        Start,
        Visited,
        Boundary,
        Current,
        Completed
    }

    public enum VisualizationMode
    {
        None,
        BoundaryFill,
        FloodFill,
        PolygonDraw,
        Translation,
        Rotation,
        Scaling
    }

    public enum VisualizationTarget
    {
        SelectedShape,
        SelectedLayer,
        AllShapes
    }

    public class AlgorithmStep
    {
        public int StepNumber { get; set; }
        public Point Pixel { get; set; }
        public Color OriginalColor { get; set; }
        public Color FillColor { get; set; }
        public string Direction { get; set; }
        public Point? FromPixel { get; set; }
        public StepType Type { get; set; }
    }

    public class TransformStep
    {
        public int StepNumber { get; set; }
        public string Label { get; set; }
        public PointF Position { get; set; }
        public float Value { get; set; }
        public string Description { get; set; }
    }

    public class PolygonStep
    {
        public int StepNumber { get; set; }
        public PointF Vertex { get; set; }
        public bool IsComplete { get; set; }
    }

    public class VisualizationSummary
    {
        public string AlgorithmName { get; set; }
        public string ConnectivityMode { get; set; }
        public int TotalSteps { get; set; }
        public int VisitedPixels { get; set; }
        public int BoundaryPixels { get; set; }
        public long ExecutionTimeMs { get; set; }
        public string MemoryUsed { get; set; }
        public bool CompletedSuccessfully { get; set; }
    }
}
