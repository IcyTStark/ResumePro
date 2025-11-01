using System;

namespace Nukebox.Games.RemoteConfig
{
    [Serializable]
    public class FloatRange
    {
        #region Variables
        public float min;
        public float max;
        #endregion

        #region Contructor
        public FloatRange(float min, float max)
        {
            this.min = min;
            this.max = max;
        }
        #endregion
    }
}
