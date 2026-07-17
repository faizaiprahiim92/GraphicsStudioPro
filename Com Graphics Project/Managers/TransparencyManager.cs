using System;

namespace Com_Graphics_Project.Managers
{
    public class TransparencyManager
    {
        private float _currentOpacity = 1.0f;

        public float CurrentOpacity
        {
            get => _currentOpacity;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(clamped - _currentOpacity) > 0.001f)
                {
                    _currentOpacity = clamped;
                    OpacityChanged?.Invoke(this, _currentOpacity);
                }
            }
        }

        public int CurrentOpacityPercent
        {
            get => (int)(_currentOpacity * 100);
            set => CurrentOpacity = value / 100f;
        }

        public event EventHandler<float> OpacityChanged;

        public TransparencyManager()
        {
            _currentOpacity = 1.0f;
        }

        public TransparencyManager(float initialOpacity)
        {
            _currentOpacity = Math.Max(0f, Math.Min(1f, initialOpacity));
        }
    }
}
