using System;
using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi.DailyAaratiImageConfig
{
    [Serializable]
    public class DivinityLevelImageConfig
    {
        [Header("Divinity Level Configuration")]
        public int divinityLevel;
        public AartiImageSet imageSet;
    }
}
