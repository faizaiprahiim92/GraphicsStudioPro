using System;
using System.Collections.Generic;
using System.Drawing;
using Com_Graphics_Project.Managers;

namespace Com_Graphics_Project.Engine
{
    public static class BoundaryFillAlgorithm
    {
        public static void Fill(Bitmap bitmap, int startX, int startY, Color fillColor, Color boundaryColor, int tolerance = 0, FillConnectivity connectivity = FillConnectivity.FourConnected)
        {
            FillWithRecording(bitmap, startX, startY, fillColor, boundaryColor, tolerance, connectivity, null);
        }

        public static void FillWithRecording(Bitmap bitmap, int startX, int startY, Color fillColor, Color boundaryColor, int tolerance, FillConnectivity connectivity, List<AlgorithmStep> steps)
        {
            if (bitmap == null) return;
            int w = bitmap.Width;
            int h = bitmap.Height;

            startX = Math.Max(0, Math.Min(w - 1, startX));
            startY = Math.Max(0, Math.Min(h - 1, startY));

            Color startColor = bitmap.GetPixel(startX, startY);
            if (ColorsMatch(startColor, boundaryColor, tolerance)) return;
            if (ColorsMatch(startColor, fillColor, tolerance)) return;

            if (steps != null)
            {
                steps.Add(new AlgorithmStep
                {
                    StepNumber = steps.Count,
                    Pixel = new Point(startX, startY),
                    OriginalColor = startColor,
                    FillColor = fillColor,
                    Direction = null,
                    FromPixel = null,
                    Type = StepType.Start
                });
            }

            var stack = new Stack<Point>();
            var visited = new HashSet<int>();
            stack.Push(new Point(startX, startY));

            string[] dirNames = { null, "Right", "Left", "Down", "Up", "DR", "DL", "UR", "UL" };
            Point[] dirOffsets = {
                Point.Empty,
                new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1),
                new Point(1, 1), new Point(-1, 1), new Point(1, -1), new Point(-1, -1)
            };

            while (stack.Count > 0)
            {
                if (stack.Count > 500000) break;

                Point p = stack.Pop();
                int key = p.Y * w + p.X;
                if (!visited.Add(key)) continue;

                if (p.X < 0 || p.X >= w || p.Y < 0 || p.Y >= h) continue;

                Color current = bitmap.GetPixel(p.X, p.Y);
                if (ColorsMatch(current, boundaryColor, tolerance))
                {
                    if (steps != null)
                    {
                        steps.Add(new AlgorithmStep
                        {
                            StepNumber = steps.Count,
                            Pixel = p,
                            OriginalColor = current,
                            FillColor = boundaryColor,
                            Direction = null,
                            FromPixel = null,
                            Type = StepType.Boundary
                        });
                    }
                    continue;
                }
                if (ColorsMatch(current, fillColor, tolerance)) continue;

                bitmap.SetPixel(p.X, p.Y, fillColor);

                if (steps != null)
                {
                    steps.Add(new AlgorithmStep
                    {
                        StepNumber = steps.Count,
                        Pixel = p,
                        OriginalColor = current,
                        FillColor = fillColor,
                        Direction = null,
                        FromPixel = null,
                        Type = StepType.Visited
                    });
                }

                stack.Push(new Point(p.X + 1, p.Y));
                stack.Push(new Point(p.X - 1, p.Y));
                stack.Push(new Point(p.X, p.Y + 1));
                stack.Push(new Point(p.X, p.Y - 1));

                if (connectivity == FillConnectivity.EightConnected)
                {
                    stack.Push(new Point(p.X + 1, p.Y + 1));
                    stack.Push(new Point(p.X - 1, p.Y + 1));
                    stack.Push(new Point(p.X + 1, p.Y - 1));
                    stack.Push(new Point(p.X - 1, p.Y - 1));
                }
            }

            if (steps != null && steps.Count > 0)
            {
                foreach (var s in steps)
                    if (s.Type == StepType.Visited) s.Type = StepType.Completed;
                if (steps.Count > 0) steps[0].Type = StepType.Start;
            }
        }

        private static bool ColorsMatch(Color a, Color b, int tolerance)
        {
            if (tolerance == 0)
                return a.ToArgb() == b.ToArgb();

            return Math.Abs(a.R - b.R) <= tolerance &&
                   Math.Abs(a.G - b.G) <= tolerance &&
                   Math.Abs(a.B - b.B) <= tolerance &&
                   Math.Abs(a.A - b.A) <= tolerance;
        }
    }
}
