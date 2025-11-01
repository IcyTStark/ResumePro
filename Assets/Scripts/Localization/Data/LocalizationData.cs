using System.Collections.Generic;
using System;

namespace Nukebox.Games.Localization.Data
{
    [Serializable]
    public class LocalizationData
    {
        #region Variables
        public List<LocalizationEntry> entries;
        #endregion

        #region Contructor
        public LocalizationData()
        {

        }
        #endregion

        #region Methods
        public Dictionary<string, string> ToDictionary()
        {
            var dict = new Dictionary<string, string>();
            foreach (var entry in entries)
            {
                dict[entry.key] = entry.value;
            }
            return dict;
        }
        #endregion
    }
}
