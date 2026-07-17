using System;
using System.Drawing;

namespace Com_Graphics_Project.Managers
{
    public class ColorManager
    {
        private Color _primaryColor = Color.FromArgb(255, Color.DodgerBlue);
        private Color _secondaryColor = Color.White;
        private Color _borderColor = Color.White;

        public Color PrimaryColor
        {
            get => _primaryColor;
            set { _primaryColor = value; PrimaryColorChanged?.Invoke(this, value); }
        }

        public Color SecondaryColor
        {
            get => _secondaryColor;
            set { _secondaryColor = value; SecondaryColorChanged?.Invoke(this, value); }
        }

        public Color BorderColor
        {
            get => _borderColor;
            set { _borderColor = value; BorderColorChanged?.Invoke(this, value); }
        }

        public event EventHandler<Color> PrimaryColorChanged;
        public event EventHandler<Color> SecondaryColorChanged;
        public event EventHandler<Color> BorderColorChanged;

        public void SwapColors()
        {
            var temp = _primaryColor;
            _primaryColor = _secondaryColor;
            _secondaryColor = temp;
            PrimaryColorChanged?.Invoke(this, _primaryColor);
            SecondaryColorChanged?.Invoke(this, _secondaryColor);
        }

        public void SetColors(Color primary, Color secondary)
        {
            _primaryColor = primary;
            _secondaryColor = secondary;
            PrimaryColorChanged?.Invoke(this, _primaryColor);
            SecondaryColorChanged?.Invoke(this, _secondaryColor);
        }
    }
}
