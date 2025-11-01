using UnityEngine;
using System;

namespace Nukebox.Games.FTUE.Model
{
    [Serializable]
    public class NarrationModel
    {
        #region Variables
        public string text; 
        public AudioClip voiceOver;
        public float delayAfter = 1f;
        #endregion
    }
}
