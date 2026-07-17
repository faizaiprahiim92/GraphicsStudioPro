using System;
using System.Collections.Generic;
using System.Drawing;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    [Flags]
    public enum SnapMode
    {
        None = 0,
        Grid = 1,
        Object = 2,
        Center = 4,
        All = Grid | Object | Center
    }

    public class GuideLine
    {
        public PointF Start { get; set; }
        public PointF End { get; set; }
        public Color LineColor { get; set; }

        public GuideLine(PointF start, PointF end, Color color)
        {
            Start = start;
            End = end;
            LineColor = color;
        }
    }

    public class SnapResult
    {
        public PointF SnappedPoint { get; set; }
        public List<GuideLine> GuideLines { get; set; }
        public bool WasSnapped { get; set; }

        public SnapResult()
        {
            GuideLines = new List<GuideLine>();
            WasSnapped = false;
        }

        public SnapResult(PointF snappedPoint, bool wasSnapped)
        {
            SnappedPoint = snappedPoint;
            WasSnapped = wasSnapped;
            GuideLines = new List<GuideLine>();
        }

        public SnapResult(PointF snappedPoint, List<GuideLine> guideLines, bool wasSnapped)
        {
            SnappedPoint = snappedPoint;
            GuideLines = guideLines;
            WasSnapped = wasSnapped;
        }
    }

    public class SnapManager
    {
        public bool IsGridSnapEnabled { get; set; } = true;
        public bool IsObjectSnapEnabled { get; set; } = true;
        public bool IsCenterSnapEnabled { get; set; } = true;
        public bool IsAlignmentGuidesEnabled { get; set; } = true;

        public int GridSize { get; set; } = 20;
        public float SnapThreshold { get; set; } = 8f;

        private static readonly Color GuideColor = Color.DodgerBlue;

        public SnapResult SnapPoint(PointF point, List<Shape> shapes, Size canvasSize)
        {
            PointF current = point;
            bool snapped = false;
            List<GuideLine> guides = new List<GuideLine>();

            if (IsGridSnapEnabled)
            {
                PointF gridSnapped = SnapToGrid(current, GridSize);
                if (gridSnapped != current)
                {
                    current = gridSnapped;
                    snapped = true;
                }
            }

            if (IsObjectSnapEnabled && shapes != null && shapes.Count > 0)
            {
                SnapResult objResult = SnapToObjects(current, shapes, SnapThreshold);
                if (objResult.WasSnapped)
                {
                    current = objResult.SnappedPoint;
                    snapped = true;
                    guides.AddRange(objResult.GuideLines);
                }
            }

            if (IsCenterSnapEnabled)
            {
                PointF centerSnapped = SnapToCenter(current, canvasSize);
                if (centerSnapped != current)
                {
                    current = centerSnapped;
                    snapped = true;
                }
            }

            return new SnapResult(current, guides, snapped);
        }

        public PointF SnapToGrid(PointF point, int gridSize)
        {
            float snappedX = (float)Math.Round(point.X / gridSize) * gridSize;
            float snappedY = (float)Math.Round(point.Y / gridSize) * gridSize;
            return new PointF(snappedX, snappedY);
        }

        public SnapResult SnapToObjects(PointF point, List<Shape> shapes, float threshold)
        {
            SnapResult result = new SnapResult(point, false);
            float nearestDistance = float.MaxValue;
            PointF nearestPoint = point;
            GuideLine nearestGuide = null;

            for (int i = 0; i < shapes.Count; i++)
            {
                RectangleF bounds = shapes[i].Bounds;
                float cx = bounds.Left + bounds.Width / 2f;
                float cy = bounds.Top + bounds.Height / 2f;

                PointF[] snapPoints = new PointF[]
                {
                    new PointF(bounds.Left, bounds.Top),
                    new PointF(bounds.Right, bounds.Top),
                    new PointF(bounds.Left, bounds.Bottom),
                    new PointF(bounds.Right, bounds.Bottom),
                    new PointF(cx, bounds.Top),
                    new PointF(cx, bounds.Bottom),
                    new PointF(bounds.Left, cy),
                    new PointF(bounds.Right, cy),
                    new PointF(cx, cy)
                };

                for (int j = 0; j < snapPoints.Length; j++)
                {
                    float dist = Distance(point, snapPoints[j]);
                    if (dist < nearestDistance && dist <= threshold)
                    {
                        nearestDistance = dist;
                        nearestPoint = snapPoints[j];

                        bool isHorizontalEdge = j < 4 || j == 4 || j == 5;
                        if (isHorizontalEdge && snapPoints[j].Y == nearestPoint.Y)
                        {
                            nearestGuide = new GuideLine(
                                new PointF(Math.Min(point.X, nearestPoint.X) - 50, nearestPoint.Y),
                                new PointF(Math.Max(point.X, nearestPoint.X) + 50, nearestPoint.Y),
                                GuideColor);
                        }
                        else
                        {
                            nearestGuide = new GuideLine(
                                new PointF(nearestPoint.X, Math.Min(point.Y, nearestPoint.Y) - 50),
                                new PointF(nearestPoint.X, Math.Max(point.Y, nearestPoint.Y) + 50),
                                GuideColor);
                        }
                    }
                }
            }

            if (nearestDistance <= threshold && nearestDistance < float.MaxValue)
            {
                result.SnappedPoint = nearestPoint;
                result.WasSnapped = true;
                if (nearestGuide != null)
                {
                    result.GuideLines.Add(nearestGuide);
                }
            }

            return result;
        }

        public PointF SnapToCenter(PointF point, Size canvasSize)
        {
            float centerX = canvasSize.Width / 2f;
            float centerY = canvasSize.Height / 2f;
            float resultX = point.X;
            float resultY = point.Y;

            if (Math.Abs(point.X - centerX) <= SnapThreshold)
                resultX = centerX;

            if (Math.Abs(point.Y - centerY) <= SnapThreshold)
                resultY = centerY;

            return new PointF(resultX, resultY);
        }

        public List<GuideLine> GetAlignmentGuides(Shape movingShape, List<Shape> shapes)
        {
            List<GuideLine> guides = new List<GuideLine>();

            if (!IsAlignmentGuidesEnabled || movingShape == null || shapes == null)
                return guides;

            RectangleF movingBounds = movingShape.Bounds;
            float mLeft = movingBounds.Left;
            float mRight = movingBounds.Right;
            float mTop = movingBounds.Top;
            float mBottom = movingBounds.Bottom;
            float mCenterX = mLeft + movingBounds.Width / 2f;
            float mCenterY = mTop + movingBounds.Height / 2f;

            float overallMinX = mLeft;
            float overallMaxX = mRight;
            float overallMinY = mTop;
            float overallMaxY = mBottom;

            for (int i = 0; i < shapes.Count; i++)
            {
                Shape other = shapes[i];
                if (other == movingShape)
                    continue;

                RectangleF otherBounds = other.Bounds;
                if (otherBounds.Width == 0 && otherBounds.Height == 0)
                    continue;

                float oLeft = otherBounds.Left;
                float oRight = otherBounds.Right;
                float oTop = otherBounds.Top;
                float oBottom = otherBounds.Bottom;
                float oCenterX = oLeft + otherBounds.Width / 2f;
                float oCenterY = oTop + otherBounds.Height / 2f;

                overallMinX = Math.Min(overallMinX, Math.Min(mLeft, oLeft));
                overallMaxX = Math.Max(overallMaxX, Math.Max(mRight, oRight));
                overallMinY = Math.Min(overallMinY, Math.Min(mTop, oTop));
                overallMaxY = Math.Max(overallMaxY, Math.Max(mBottom, oBottom));

                float rangePadding = 50f;

                if (Math.Abs(mLeft - oLeft) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(oLeft, overallMinY - rangePadding, overallMaxY + rangePadding));

                if (Math.Abs(mRight - oRight) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(oRight, overallMinY - rangePadding, overallMaxY + rangePadding));

                if (Math.Abs(mLeft - oRight) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(oRight, overallMinY - rangePadding, overallMaxY + rangePadding));

                if (Math.Abs(mRight - oLeft) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(oLeft, overallMinY - rangePadding, overallMaxY + rangePadding));

                if (Math.Abs(mCenterX - oCenterX) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(oCenterX, overallMinY - rangePadding, overallMaxY + rangePadding));

                if (Math.Abs(mTop - oTop) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(oTop, overallMinX - rangePadding, overallMaxX + rangePadding));

                if (Math.Abs(mBottom - oBottom) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(oBottom, overallMinX - rangePadding, overallMaxX + rangePadding));

                if (Math.Abs(mTop - oBottom) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(oBottom, overallMinX - rangePadding, overallMaxX + rangePadding));

                if (Math.Abs(mBottom - oTop) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(oTop, overallMinX - rangePadding, overallMaxX + rangePadding));

                if (Math.Abs(mCenterY - oCenterY) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(oCenterY, overallMinX - rangePadding, overallMaxX + rangePadding));
            }

            if (IsCenterSnapEnabled)
            {
                float canvasCenterX = overallMaxX / 2f;
                float canvasCenterY = overallMaxY / 2f;

                if (Math.Abs(mCenterX - canvasCenterX) < SnapThreshold)
                    guides.Add(MakeVerticalGuide(canvasCenterX, 0, overallMaxY + 100));

                if (Math.Abs(mCenterY - canvasCenterY) < SnapThreshold)
                    guides.Add(MakeHorizontalGuide(canvasCenterY, 0, overallMaxX + 100));
            }

            return guides;
        }

        private static GuideLine MakeVerticalGuide(float x, float yStart, float yEnd)
        {
            return new GuideLine(new PointF(x, yStart), new PointF(x, yEnd), GuideColor);
        }

        private static GuideLine MakeHorizontalGuide(float y, float xStart, float xEnd)
        {
            return new GuideLine(new PointF(xStart, y), new PointF(xEnd, y), GuideColor);
        }

        private static float Distance(PointF a, PointF b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
