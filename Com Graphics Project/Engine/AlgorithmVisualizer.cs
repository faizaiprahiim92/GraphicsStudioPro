using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Com_Graphics_Project.Engine
{
    public enum VisState
    {
        Idle,
        Recording,
        Playing,
        Paused,
        Completed
    }

    public class AlgorithmVisualizer
    {
        private List<AlgorithmStep> _steps = new List<AlgorithmStep>();
        private int _currentStepIndex = -1;
        private VisState _state = VisState.Idle;
        private System.Windows.Forms.Timer _playbackTimer;
        private float _speed = 1.0f;
        private Stopwatch _execTimer = new Stopwatch();

        public bool ShowSteps = false;
        public bool InstructorMode = false;
        public VisualizationMode Mode = VisualizationMode.None;
        public string ConnectivityLabel = "4 Connected";

        public IReadOnlyList<AlgorithmStep> Steps => _steps;
        public int CurrentStepIndex => _currentStepIndex;
        public VisState State => _state;
        public float Speed { get => _speed; set => _speed = Math.Max(0.1f, Math.Min(10f, value)); }
        public int StepCount => _steps.Count;

        public event EventHandler VisualizationChanged;
        public event EventHandler StateChanged;

        private List<PointF> _polygonVertices = new List<PointF>();
        private PointF _translateFrom;
        private PointF _translateTo;
        private PointF _rotatePivot;
        private float _rotateAngle;
        private SizeF _scaleOriginal;
        private float _scaleFactor;
        private SizeF _scaleFinal;

        public List<PointF> PolygonVertices => _polygonVertices;
        public PointF TranslateFrom => _translateFrom;
        public PointF TranslateTo => _translateTo;
        public PointF RotatePivot => _rotatePivot;
        public float RotateAngle => _rotateAngle;
        public SizeF ScaleOriginal => _scaleOriginal;
        public float ScaleFactor => _scaleFactor;
        public SizeF ScaleFinal => _scaleFinal;

        public AlgorithmVisualizer()
        {
            _playbackTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _playbackTimer.Tick += PlaybackTick;
        }

        public void BeginRecording(VisualizationMode mode, string connectivity = "4 Connected")
        {
            Stop();
            _steps.Clear();
            _currentStepIndex = -1;
            Mode = mode;
            ConnectivityLabel = connectivity;
            _state = VisState.Recording;
            _execTimer.Restart();
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RecordStep(AlgorithmStep step)
        {
            _steps.Add(step);
        }

        public void FinishRecording()
        {
            _execTimer.Stop();
            _state = VisState.Idle;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RecordPolygonVertices(List<PointF> vertices)
        {
            _polygonVertices.Clear();
            if (vertices != null)
                _polygonVertices.AddRange(vertices);
            Mode = VisualizationMode.PolygonDraw;
        }

        public void RecordTranslation(PointF from, PointF to)
        {
            _translateFrom = from;
            _translateTo = to;
            Mode = VisualizationMode.Translation;
        }

        public void RecordRotation(PointF pivot, float angle)
        {
            _rotatePivot = pivot;
            _rotateAngle = angle;
            Mode = VisualizationMode.Rotation;
        }

        public void RecordScaling(SizeF original, float factor, SizeF final)
        {
            _scaleOriginal = original;
            _scaleFactor = factor;
            _scaleFinal = final;
            Mode = VisualizationMode.Scaling;
        }

        public void Play()
        {
            if (_steps.Count == 0) return;
            if (_state == VisState.Completed) _currentStepIndex = -1;
            _state = VisState.Playing;
            _playbackTimer.Interval = Math.Max(10, (int)(50 / _speed));
            _playbackTimer.Start();
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Pause()
        {
            _playbackTimer.Stop();
            _state = VisState.Paused;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Stop()
        {
            _playbackTimer.Stop();
            _state = VisState.Idle;
            _currentStepIndex = -1;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Reset()
        {
            _playbackTimer.Stop();
            _currentStepIndex = -1;
            _state = VisState.Idle;
            _steps.Clear();
            _polygonVertices.Clear();
            Mode = VisualizationMode.None;
            VisualizationChanged?.Invoke(this, EventArgs.Empty);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ShowAll()
        {
            _playbackTimer.Stop();
            if (_steps.Count > 0)
            {
                _currentStepIndex = _steps.Count - 1;
                _state = VisState.Completed;
            }
            else
            {
                _currentStepIndex = -1;
                _state = VisState.Idle;
            }
            VisualizationChanged?.Invoke(this, EventArgs.Empty);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void PlaybackTick(object sender, EventArgs e)
        {
            if (_currentStepIndex < _steps.Count - 1)
            {
                _currentStepIndex++;
                _playbackTimer.Interval = Math.Max(10, (int)(50 / _speed));
                VisualizationChanged?.Invoke(this, EventArgs.Empty);
                if (_currentStepIndex == _steps.Count - 1)
                {
                    _playbackTimer.Stop();
                    _state = VisState.Completed;
                    StateChanged?.Invoke(this, EventArgs.Empty);
                }
            }
            else
            {
                _playbackTimer.Stop();
                _state = VisState.Completed;
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void RenderCanvasOverlay(Graphics g, float zoom, Rectangle canvasRect)
        {
            if (!ShowSteps) return;

            switch (Mode)
            {
                case VisualizationMode.BoundaryFill:
                case VisualizationMode.FloodFill:
                    RenderFillOverlay(g, zoom);
                    break;
                case VisualizationMode.PolygonDraw:
                    RenderPolygonOverlay(g, zoom, canvasRect);
                    break;
                case VisualizationMode.Translation:
                    RenderTranslationOverlay(g, zoom, canvasRect);
                    break;
                case VisualizationMode.Rotation:
                    RenderRotationOverlay(g, zoom, canvasRect);
                    break;
                case VisualizationMode.Scaling:
                    RenderScalingOverlay(g, zoom, canvasRect);
                    break;
            }
        }

        private void RenderFillOverlay(Graphics g, float zoom)
        {
            if (_steps.Count == 0) return;

            using var visitedBrush = new SolidBrush(Color.FromArgb(100, 30, 144, 255));
            using var completedBrush = new SolidBrush(Color.FromArgb(160, 50, 205, 50));
            using var startBrush = new SolidBrush(Color.FromArgb(220, 50, 205, 50));
            using var boundaryBrush = new SolidBrush(Color.FromArgb(160, 255, 140, 0));
            using var labelFont = new Font("Segoe UI", Math.Max(8f, 10f / zoom), FontStyle.Bold);
            using var infoFont = new Font("Segoe UI", Math.Max(7f, 9f / zoom), FontStyle.Regular);
            using var leaderPen = new Pen(Color.FromArgb(180, 50, 205, 50), Math.Max(1f, 1f / zoom));

            int maxIdx = _currentStepIndex >= 0 ? _currentStepIndex : _steps.Count - 1;

            var startStep = _steps[0];
            float sx = startStep.Pixel.X;
            float sy = startStep.Pixel.Y;

            g.FillRectangle(startBrush, sx, sy, 1f, 1f);
            g.DrawLine(leaderPen, sx, sy, sx, sy - 20f / zoom);

            string algoName = Mode == VisualizationMode.BoundaryFill ? "Boundary Fill" : "Flood Fill";
            string info = $"{algoName}\nStart: ({startStep.Pixel.X}, {startStep.Pixel.Y})\nConnectivity: {ConnectivityLabel}";

            string[] lines = info.Split('\n');
            float lineH = 11f / zoom;
            float lx = sx + 6f / zoom;
            float ly = sy - 20f / zoom - lines.Length * lineH;

            using (var bgBrush = new SolidBrush(Color.FromArgb(200, 30, 34, 42)))
            {
                float maxW = 0;
                foreach (var line in lines)
                {
                    SizeF lsz = g.MeasureString(line, infoFont);
                    if (lsz.Width > maxW) maxW = lsz.Width;
                }
                g.FillRectangle(bgBrush, lx - 4f / zoom, ly - 2f / zoom, maxW + 8f / zoom, lines.Length * lineH + 4f / zoom);
            }

            for (int i = 0; i < lines.Length; i++)
            {
                Color clr = i == 0 ? Color.FromArgb(220, 100, 180, 255) : Color.FromArgb(200, 210, 210, 210);
                using var brush = new SolidBrush(clr);
                g.DrawString(lines[i], infoFont, brush, lx, ly + i * lineH);
            }

            for (int i = 0; i <= maxIdx; i++)
            {
                var step = _steps[i];
                float px = step.Pixel.X;
                float py = step.Pixel.Y;

                switch (step.Type)
                {
                    case StepType.Start:
                        continue;
                    case StepType.Boundary:
                        g.FillRectangle(boundaryBrush, px, py, 1f, 1f);
                        continue;
                    case StepType.Completed:
                        g.FillRectangle(completedBrush, px, py, 1f, 1f);
                        break;
                    default:
                        g.FillRectangle(visitedBrush, px, py, 1f, 1f);
                        break;
                }
            }
        }

        private void RenderPolygonOverlay(Graphics g, float zoom, Rectangle canvasRect)
        {
            if (_polygonVertices.Count == 0) return;

            using var vertexBrush = new SolidBrush(Color.FromArgb(220, 50, 205, 50));
            using var labelFont = new Font("Segoe UI", Math.Max(7f, 9f / zoom), FontStyle.Bold);
            using var linePen = new Pen(Color.FromArgb(150, 50, 205, 50), Math.Max(1f, 1.5f / zoom)) { DashStyle = DashStyle.Dash };

            for (int i = 0; i < _polygonVertices.Count; i++)
            {
                float vx = _polygonVertices[i].X;
                float vy = _polygonVertices[i].Y;

                g.FillEllipse(vertexBrush, vx - 3f, vy - 3f, 6f, 6f);

                string label = $"V{i + 1}";
                TextRenderer.DrawText(g, label, labelFont,
                    new Rectangle((int)(vx + 5), (int)(vy - 10), 40, 14),
                    Color.White, TextFormatFlags.Left | TextFormatFlags.Top);

                if (i > 0)
                {
                    float prevX = _polygonVertices[i - 1].X;
                    float prevY = _polygonVertices[i - 1].Y;
                    g.DrawLine(linePen, prevX, prevY, vx, vy);
                }
            }

            if (_polygonVertices.Count >= 3)
            {
                float lastX = _polygonVertices[_polygonVertices.Count - 1].X;
                float lastY = _polygonVertices[_polygonVertices.Count - 1].Y;
                float firstX = _polygonVertices[0].X;
                float firstY = _polygonVertices[0].Y;
                g.DrawLine(linePen, lastX, lastY, firstX, firstY);
            }
        }

        private void RenderTranslationOverlay(Graphics g, float zoom, Rectangle canvasRect)
        {
            float fx = _translateFrom.X;
            float fy = _translateFrom.Y;
            float tx = _translateTo.X;
            float ty = _translateTo.Y;

            using var arrowPen = new Pen(Color.FromArgb(200, 255, 100, 50), Math.Max(2f, 2.5f / zoom)) { EndCap = LineCap.ArrowAnchor };
            using var dotBrush = new SolidBrush(Color.FromArgb(200, 255, 100, 50));
            using var labelFont = new Font("Segoe UI", Math.Max(7f, 9f / zoom), FontStyle.Bold);

            g.FillEllipse(dotBrush, fx - 3f, fy - 3f, 6f, 6f);
            g.FillEllipse(dotBrush, tx - 3f, ty - 3f, 6f, 6f);
            g.DrawLine(arrowPen, fx, fy, tx, ty);

            float midX = (fx + tx) / 2f;
            float midY = (fy + ty) / 2f;
            TextRenderer.DrawText(g, $"({tx - fx:F0}, {ty - fy:F0})", labelFont,
                new Rectangle((int)(midX + 5), (int)(midY - 10), 100, 14),
                Color.White, TextFormatFlags.Left | TextFormatFlags.Top);
        }

        private void RenderRotationOverlay(Graphics g, float zoom, Rectangle canvasRect)
        {
            float px = _rotatePivot.X;
            float py = _rotatePivot.Y;

            using var pivotBrush = new SolidBrush(Color.FromArgb(200, 255, 200, 50));
            using var arcPen = new Pen(Color.FromArgb(180, 255, 200, 50), Math.Max(1.5f, 2f / zoom)) { DashStyle = DashStyle.Dash };
            using var labelFont = new Font("Segoe UI", Math.Max(7f, 9f / zoom), FontStyle.Bold);

            g.FillEllipse(pivotBrush, px - 4f, py - 4f, 8f, 8f);

            float radius = 20f;
            float startAngle = 0f;
            float sweepAngle = Math.Min(_rotateAngle, 359f);
            if (_rotateAngle < 0) { startAngle = sweepAngle; sweepAngle = -sweepAngle; }
            g.DrawArc(arcPen, px - radius, py - radius, radius * 2, radius * 2, startAngle, sweepAngle);

            string label = $"{_rotateAngle:F1}\u00B0";
            TextRenderer.DrawText(g, label, labelFont,
                new Rectangle((int)(px + radius + 4), (int)(py - radius - 4), 60, 14),
                Color.White, TextFormatFlags.Left | TextFormatFlags.Top);
        }

        private void RenderScalingOverlay(Graphics g, float zoom, Rectangle canvasRect)
        {
            using var labelFont = new Font("Segoe UI", Math.Max(7f, 9f / zoom), FontStyle.Bold);
            using var boxPen = new Pen(Color.FromArgb(150, 100, 200, 255), Math.Max(1f, 1.5f / zoom)) { DashStyle = DashStyle.Dash };
            using var finalPen = new Pen(Color.FromArgb(150, 50, 205, 50), Math.Max(1f, 1.5f / zoom));

            float cx = canvasRect.Width / 2f;
            float cy = canvasRect.Height / 2f;

            float ow = _scaleOriginal.Width;
            float oh = _scaleOriginal.Height;
            float nw = _scaleFinal.Width;
            float nh = _scaleFinal.Height;

            g.DrawRectangle(boxPen, cx - ow / 2f, cy - oh / 2f, ow, oh);
            g.DrawRectangle(finalPen, cx - nw / 2f, cy - nh / 2f, nw, nh);

            TextRenderer.DrawText(g, $"Original: {ow:F0}x{oh:F0}", labelFont,
                new Rectangle((int)(cx - ow / 2f), (int)(cy - oh / 2f - 16), 200, 14),
                Color.FromArgb(200, 100, 200, 255), TextFormatFlags.Left | TextFormatFlags.Top);

            TextRenderer.DrawText(g, $"\u2193 {_scaleFactor:F2}x", labelFont,
                new Rectangle((int)(cx - 30), (int)(cy + Math.Max(oh, nh) / 2f + 4), 80, 14),
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

            TextRenderer.DrawText(g, $"Final: {nw:F0}x{nh:F0}", labelFont,
                new Rectangle((int)(cx - nw / 2f), (int)(cy + Math.Max(oh, nh) / 2f + 18), 200, 14),
                Color.FromArgb(200, 50, 205, 50), TextFormatFlags.Left | TextFormatFlags.Top);
        }

        public string GetInstructorText()
        {
            if (!InstructorMode || !ShowSteps) return null;

            switch (Mode)
            {
                case VisualizationMode.BoundaryFill:
                    return "Boundary Fill: Starts at seed point, scans outward using stack. Stops at boundary pixels matching boundary color.";
                case VisualizationMode.FloodFill:
                    return "Flood Fill: Starts at seed point, fills all connected pixels of the same original color using stack.";
                case VisualizationMode.PolygonDraw:
                    return $"Polygon: {_polygonVertices.Count} vertices placed. Click to add vertices, double-click to close.";
                case VisualizationMode.Translation:
                    float dx = _translateTo.X - _translateFrom.X;
                    float dy = _translateTo.Y - _translateFrom.Y;
                    return $"Translation: Moved by ({dx:F0}, {dy:F0}). Shape position updated.";
                case VisualizationMode.Rotation:
                    return $"Rotation: Rotated {_rotateAngle:F1}\u00B0 around pivot ({_rotatePivot.X:F0}, {_rotatePivot.Y:F0}).";
                case VisualizationMode.Scaling:
                    return $"Scaling: {_scaleFactor:F2}x from {_scaleOriginal.Width:F0}x{_scaleOriginal.Height:F0} to {_scaleFinal.Width:F0}x{_scaleFinal.Height:F0}.";
            }
            return null;
        }

        public void Dispose()
        {
            _playbackTimer?.Stop();
            _playbackTimer?.Dispose();
        }
    }
}
