using System;
using System.Collections.Generic;
using System.Linq;
using Com_Graphics_Project.Models;

namespace Com_Graphics_Project.Managers
{
    public class LayerManager
    {
        private List<Layer> _layers = new List<Layer>();
        private int _activeLayerIndex = 0;

        public IReadOnlyList<Layer> Layers => _layers.AsReadOnly();
        public int ActiveLayerIndex => _activeLayerIndex;
        public Layer ActiveLayer => _activeLayerIndex >= 0 && _activeLayerIndex < _layers.Count ? _layers[_activeLayerIndex] : null;
        public int Count => _layers.Count;

        public event EventHandler LayerAdded;
        public event EventHandler LayerRemoved;
        public event EventHandler LayerReordered;
        public event EventHandler ActiveLayerChanged;

        public LayerManager()
        {
            _layers.Add(new Layer("Background"));
        }

        public void AddLayer(string name = null)
        {
            var layer = new Layer(name ?? "Layer " + (_layers.Count + 1));
            layer.Id = _layers.Count;
            _layers.Add(layer);
            _activeLayerIndex = _layers.Count - 1;
            LayerAdded?.Invoke(this, EventArgs.Empty);
            ActiveLayerChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveLayer(int index)
        {
            if (index >= 0 && index < _layers.Count && _layers.Count > 1)
            {
                _layers.RemoveAt(index);
                _activeLayerIndex = Math.Min(_activeLayerIndex, _layers.Count - 1);
                LayerRemoved?.Invoke(this, EventArgs.Empty);
                ActiveLayerChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void RemoveActiveLayer()
        {
            RemoveLayer(_activeLayerIndex);
        }

        public void SetActiveLayer(int index)
        {
            if (index >= 0 && index < _layers.Count)
            {
                _activeLayerIndex = index;
                ActiveLayerChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void ToggleVisibility(int index)
        {
            if (index >= 0 && index < _layers.Count)
            {
                _layers[index].IsVisible = !_layers[index].IsVisible;
            }
        }

        public void ToggleLock(int index)
        {
            if (index >= 0 && index < _layers.Count)
            {
                _layers[index].IsLocked = !_layers[index].IsLocked;
            }
        }

        public void RenameLayer(int index, string name)
        {
            if (index >= 0 && index < _layers.Count)
            {
                _layers[index].Name = name;
            }
        }

        public void MoveLayerUp(int index)
        {
            if (index > 0 && index < _layers.Count)
            {
                var temp = _layers[index];
                _layers[index] = _layers[index - 1];
                _layers[index - 1] = temp;
                LayerReordered?.Invoke(this, EventArgs.Empty);
            }
        }

        public void MoveLayerDown(int index)
        {
            if (index >= 0 && index < _layers.Count - 1)
            {
                var temp = _layers[index];
                _layers[index] = _layers[index + 1];
                _layers[index + 1] = temp;
                LayerReordered?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetOpacity(int index, float opacity)
        {
            if (index >= 0 && index < _layers.Count)
            {
                _layers[index].Opacity = Math.Max(0, Math.Min(1, opacity));
            }
        }

        public Layer GetLayer(int index)
        {
            if (index >= 0 && index < _layers.Count)
                return _layers[index];
            return null;
        }
    }
}
