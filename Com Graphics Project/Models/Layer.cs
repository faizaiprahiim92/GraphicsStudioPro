using System;
using System.Drawing;
using System.Collections.Generic;

namespace Com_Graphics_Project.Models
{
    public class Layer
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool IsVisible { get; set; }
        public bool IsLocked { get; set; }
        public float Opacity { get; set; }
        public List<Shapes.Shape> Shapes { get; set; }
        public Guid? ShapeId { get; set; }

        public Layer()
        {
            Name = "Layer 1";
            IsVisible = true;
            IsLocked = false;
            Opacity = 1.0f;
            Shapes = new List<Shapes.Shape>();
        }

        public Layer(string name)
        {
            Name = name;
            IsVisible = true;
            IsLocked = false;
            Opacity = 1.0f;
            Shapes = new List<Shapes.Shape>();
        }
    }
}
