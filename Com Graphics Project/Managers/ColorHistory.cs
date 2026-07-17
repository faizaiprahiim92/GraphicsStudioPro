using System;
using System.Collections.Generic;
using System.Drawing;

namespace Com_Graphics_Project.Managers
{
    public class ColorHistory
    {
        private readonly List<Color> _history = new List<Color>();
        private const int MaxHistorySize = 20;

        public IReadOnlyList<Color> Colors => _history.AsReadOnly();
        public int Count => _history.Count;

        public event EventHandler ColorHistoryChanged;

        public void AddColor(Color color)
        {
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].ToArgb() == color.ToArgb())
                {
                    _history.RemoveAt(i);
                    break;
                }
            }

            _history.Insert(0, color);

            if (_history.Count > MaxHistorySize)
                _history.RemoveAt(_history.Count - 1);

            ColorHistoryChanged?.Invoke(this, EventArgs.Empty);
        }

        public Color GetMostRecent()
        {
            return _history.Count > 0 ? _history[0] : Color.White;
        }

        public void Clear()
        {
            _history.Clear();
            ColorHistoryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
