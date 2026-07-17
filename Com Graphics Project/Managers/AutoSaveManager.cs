using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Com_Graphics_Project.Shapes;

namespace Com_Graphics_Project.Managers
{
    public class AutoSaveCompletedEventArgs : EventArgs
    {
        public DateTime Timestamp { get; }

        public AutoSaveCompletedEventArgs(DateTime timestamp)
        {
            Timestamp = timestamp;
        }
    }

    public class AutoSaveManager
    {
        private readonly System.Windows.Forms.Timer _autoSaveTimer;
        private readonly string _recoveryPath;
        private Func<List<Shape>> _shapeProvider;

        public event EventHandler<AutoSaveCompletedEventArgs> AutoSaveCompleted;

        public AutoSaveManager()
        {
            _autoSaveTimer = new System.Windows.Forms.Timer { Interval = 5 * 60 * 1000 };
            _autoSaveTimer.Tick += OnTimerTick;
            _recoveryPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                + "\\GraphicsStudioPro\\autosave.dat";
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            AutoSave();
        }

        public void StartAutoSave(Func<List<Shape>> shapeProvider)
        {
            _shapeProvider = shapeProvider ?? throw new ArgumentNullException(nameof(shapeProvider));
            _autoSaveTimer.Start();
        }

        public void StopAutoSave()
        {
            _autoSaveTimer.Stop();
        }

        public void AutoSave()
        {
            if (_shapeProvider == null) return;

            try
            {
                var shapes = _shapeProvider();
                string dir = Path.GetDirectoryName(_recoveryPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                SaveToFile(_recoveryPath, shapes);
                AutoSaveCompleted?.Invoke(this, new AutoSaveCompletedEventArgs(DateTime.Now));
            }
            catch
            {
            }
        }

        public bool CheckForRecovery()
        {
            return File.Exists(_recoveryPath);
        }

        public List<Shape> RecoverShapes()
        {
            if (!File.Exists(_recoveryPath))
                return new List<Shape>();
            return LoadFromFile(_recoveryPath);
        }

        public void ClearRecovery()
        {
            if (File.Exists(_recoveryPath))
                File.Delete(_recoveryPath);
        }

        public void SaveToFile(string path, List<Shape> shapes)
        {
            using var writer = new BinaryWriter(File.Create(path));
            writer.Write(shapes.Count);

            foreach (var shape in shapes)
            {
                writer.Write((int)shape.Type);
                writer.Write(shape.Bounds.X);
                writer.Write(shape.Bounds.Y);
                writer.Write(shape.Bounds.Width);
                writer.Write(shape.Bounds.Height);
                writer.Write(shape.FillColor.ToArgb());
                writer.Write(shape.StrokeColor.ToArgb());
                writer.Write(shape.StrokeWidth);
                writer.Write(shape.Rotation);
                writer.Write(shape.Opacity);
                writer.Write(shape.Scale);
                writer.Write(shape.IsFilled);
                writer.Write(shape.IsVisible);

                if (shape is TextShape ts)
                {
                    writer.Write(true);
                    writer.Write(ts.Content ?? "");
                    writer.Write(ts.FontFamily ?? "Segoe UI");
                    writer.Write(ts.FontSize);
                    writer.Write((int)ts.FontStyle);
                    writer.Write(ts.TextColor.ToArgb());
                }
                else
                {
                    writer.Write(false);
                }
            }
        }

        public List<Shape> LoadFromFile(string path)
        {
            var shapes = new List<Shape>();

            using var reader = new BinaryReader(File.OpenRead(path));
            int count = reader.ReadInt32();

            for (int i = 0; i < count; i++)
            {
                var type = (ShapeType)reader.ReadInt32();
                float x = reader.ReadSingle();
                float y = reader.ReadSingle();
                float w = reader.ReadSingle();
                float h = reader.ReadSingle();
                var bounds = new RectangleF(x, y, w, h);
                var fillColor = Color.FromArgb(reader.ReadInt32());
                var strokeColor = Color.FromArgb(reader.ReadInt32());
                float strokeWidth = reader.ReadSingle();
                float rotation = reader.ReadSingle();
                float opacity = reader.ReadSingle();
                float scale = reader.ReadSingle();
                bool isFilled = reader.ReadBoolean();
                bool isVisible = reader.ReadBoolean();

                var shape = CreateShapeFromType(type, bounds);
                shape.FillColor = fillColor;
                shape.StrokeColor = strokeColor;
                shape.StrokeWidth = strokeWidth;
                shape.Rotation = rotation;
                shape.Opacity = opacity;
                shape.Scale = scale;
                shape.IsFilled = isFilled;
                shape.IsVisible = isVisible;

                if (reader.BaseStream.Position < reader.BaseStream.Length - 1)
                {
                    bool hasTextData = reader.ReadBoolean();
                    if (hasTextData && shape is TextShape ts)
                    {
                        ts.Content = reader.ReadString();
                        ts.FontFamily = reader.ReadString();
                        ts.FontSize = reader.ReadSingle();
                        ts.FontStyle = (System.Drawing.FontStyle)reader.ReadInt32();
                        ts.TextColor = Color.FromArgb(reader.ReadInt32());
                        ts.RecalculateBoundsFromContent();
                    }
                }

                shapes.Add(shape);
            }

            return shapes;
        }

        private static Shape CreateShapeFromType(ShapeType type, RectangleF bounds)
        {
            var start = new PointF(bounds.X, bounds.Y);
            var end = new PointF(bounds.X + bounds.Width, bounds.Y + bounds.Height);

            Shape shape = type switch
            {
                ShapeType.Rectangle => new RectangleShape(start, end),
                ShapeType.Circle => new CircleShape(start, end),
                ShapeType.Ellipse => new EllipseShape(start, end),
                ShapeType.Triangle => new TriangleShape(start, end),
                ShapeType.Pentagon => new PentagonShape(start, end),
                ShapeType.Star => new StarShape(start, end),
                ShapeType.Arrow => new ArrowShape(start, end),
                ShapeType.Line => new LineShape(start, end),
                ShapeType.Pencil => new PencilShape(),
                ShapeType.Polygon => new PolygonShape(),
                ShapeType.Text => new TextShape(start, "Text"),
                ShapeType.RoundedRect => new RoundedRectShape(start, end),
                _ => new RectangleShape(start, end),
            };

            shape.Type = type;
            return shape;
        }
    }
}
