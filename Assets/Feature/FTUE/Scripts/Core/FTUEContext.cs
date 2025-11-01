using Nukebox.Games.Data;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Core
{
    public class FTUEContext
    {
        #region Variables
        public FTUEManager Manager { get; private set; }

        public FTUESequenceDataSO CurrentSequence { get; private set; }
        public FTUEStepDataSO CurrentStep { get; private set; }

        private Dictionary<string, object> _customData = new Dictionary<string, object>();

        private Dictionary<string, GameObject> _cachedUIElements = new Dictionary<string, GameObject>();
        #endregion

        #region Contructor
        public FTUEContext(FTUEManager manager, FTUESequenceDataSO sequence)
        {
            Manager = manager;
            CurrentSequence = sequence;
        }
        #endregion

        #region Methods
        public void SetCurrentStep(FTUEStepDataSO step)
        {
            CurrentStep = step;
        }

        public void SetData(string key, object value)
        {
            _customData[key] = value;
        }

        public T GetData<T>(string key, T defaultValue = default)
        {
            if (_customData.TryGetValue(key, out var value) && value is T typedValue)
            {
                return typedValue;
            }
            return defaultValue;
        }

        public void CacheUIElement(string id, GameObject element)
        {
            _cachedUIElements[id] = element;
        }

        public GameObject GetCachedUIElement(string id)
        {
            if (_cachedUIElements.TryGetValue(id, out var element))
            {
                return element;
            }
            return null;
        }

        public void ClearCache()
        {
            _cachedUIElements.Clear();
        }
        #endregion
    }
}
