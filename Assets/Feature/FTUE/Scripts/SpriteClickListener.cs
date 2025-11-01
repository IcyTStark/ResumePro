using System;
using UnityEngine;

namespace Nukebox.Games
{
    public class SpriteClickListener : MonoBehaviour
    {
        #region Variables
        public Action OnClick;
        #endregion

        #region Methods
        private void OnMouseUpAsButton()
        {
            OnClick?.Invoke();
        }
        #endregion
    }
}
