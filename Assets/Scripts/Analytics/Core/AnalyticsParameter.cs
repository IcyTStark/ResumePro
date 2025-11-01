namespace Nukebox.Games.Analytics.Core
{
    public class AnalyticsParameter
    {
        #region Variables
        public string Name { get; private set; }
        public object Value { get; private set; }
        #endregion

        #region Contructor
        public AnalyticsParameter(string name, string value)
        {
            Name = name;
            Value = value;
        }

        public AnalyticsParameter(string name, int value)
        {
            Name = name;
            Value = value;
        }

        public AnalyticsParameter(string name, long value)
        {
            Name = name;
            Value = value;
        }

        public AnalyticsParameter(string name, double value)
        {
            Name = name;
            Value = value;
        }

        public AnalyticsParameter(string name, float value)
        {
            Name = name;
            Value = value;
        }

        public AnalyticsParameter(string name, bool value)
        {
            Name = name;
            Value = value;
        }
        #endregion

        #region Methods
        #endregion
    }
}
