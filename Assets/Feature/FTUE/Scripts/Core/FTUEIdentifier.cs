using UnityEngine;

namespace Nukebox.Games.Core
{
    [AddComponentMenu("FTUE/Element Identifier")]
    public class FTUEIdentifier :  MonoBehaviour
    {
        #region Variables
        [SerializeField] private string _elementId;
        #endregion

        #region Methods
        public string ElementId
        {
            get => _elementId;
            set => _elementId = value;
        }
        #endregion
    }
}
