using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using Com_Graphics_Project.Engine;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public enum FillConnectivity
    {
        FourConnected = 4,
        EightConnected = 8
    }

    public class FillManager
    {
        private Bitmap _fillLayer;
        private int _canvasWidth;
        private int _canvasHeight;
        private int _tolerance = 0;
        private FillConnectivity _connectivity = FillConnectivity.FourConnected;
        private AlgorithmVisualizer _visualizer;

        public Bitmap FillLayer => _fillLayer;
        public bool HasFillLayer => _fillLayer != null;

        public int Tolerance
        {
            get => _tolerance;
            set => _tolerance = Math.Max(0, Math.Min(255, value));
        }

        public FillConnectivity Connectivity
        {
            get => _connectivity;
            set => _connectivity = value;
        }

        public AlgorithmVisualizer Visualizer
        {
            get => _visualizer;
            set => _visualizer = value;
        }

        public event EventHandler FillApplied;
        public event EventHandler FillLayerChanged;

        public FillManager()
        {
        }

        public void InitializeLayer(int width, int height)
        {
            if (_fillLayer != null && _fillLayer.Width == width && _fillLayer.Height == height)
                return;

            _fillLayer?.Dispose();
            _fillLayer = new Bitmap(width, height);
            using (var g = Graphics.FromImage(_fillLayer))
                g.Clear(Color.Transparent);
            _canvasWidth = width;
            _canvasHeight = height;
            FillLayerChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RenderShapesForFill(List<Shape> shapes)
        {
            if (_fillLayer == null || shapes == null) return;
            using (var g = Graphics.FromImage(_fillLayer))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.None;
                foreach (var shape in shapes)
                {
                    if (!shape.IsVisible) continue;
                    shape.DrawOutline(g);
                }
            }
        }

        public void ApplyBoundaryFill(int canvasX, int canvasY, Color fillColor, Color boundaryColor)
        {
            if (_fillLayer == null) return;
            canvasX = Math.Max(0, Math.Min(_canvasWidth - 1, canvasX));
            canvasY = Math.Max(0, Math.Min(_canvasHeight - 1, canvasY));

            if (_visualizer != null && _visualizer.Mode != VisualizationMode.None)
            {
                var steps = new List<AlgorithmStep>();
                var sw = Stopwatch.StartNew();
                BoundaryFillAlgorithm.FillWithRecording(_fillLayer, canvasX, canvasY, fillColor, boundaryColor, _tolerance, _connectivity, steps);
                sw.Stop();
                foreach (var s in steps) _visualizer.RecordStep(s);
                _visualizer.FinishRecording();
            }
            else
            {
                BoundaryFillAlgorithm.Fill(_fillLayer, canvasX, canvasY, fillColor, boundaryColor, _tolerance, _connectivity);
            }
            FillApplied?.Invoke(this, EventArgs.Empty);
        }

        public void ApplyFloodFill(int canvasX, int canvasY, Color fillColor)
        {
            if (_fillLayer == null) return;
            canvasX = Math.Max(0, Math.Min(_canvasWidth - 1, canvasX));
            canvasY = Math.Max(0, Math.Min(_canvasHeight - 1, canvasY));

            if (_visualizer != null && _visualizer.Mode != VisualizationMode.None)
            {
                var steps = new List<AlgorithmStep>();
                var sw = Stopwatch.StartNew();
                FloodFillAlgorithm.FillWithRecording(_fillLayer, canvasX, canvasY, fillColor, _tolerance, _connectivity, steps);
                sw.Stop();
                foreach (var s in steps) _visualizer.RecordStep(s);
                _visualizer.FinishRecording();
            }
            else
            {
                FloodFillAlgorithm.Fill(_fillLayer, canvasX, canvasY, fillColor, _tolerance, _connectivity);
            }
            FillApplied?.Invoke(this, EventArgs.Empty);
        }

        public void RenderFillLayer(Graphics g, Rectangle canvasRect, float zoom)
        {
            if (_fillLayer == null) return;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_fillLayer, canvasRect);
        }

        public void ClearFillLayer()
        {
            if (_fillLayer == null) return;
            using (var g = Graphics.FromImage(_fillLayer))
                g.Clear(Color.Transparent);
            FillApplied?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            _fillLayer?.Dispose();
            _fillLayer = null;
        }
    }
}
