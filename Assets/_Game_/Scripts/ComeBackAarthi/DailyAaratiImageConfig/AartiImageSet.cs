using System;
using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi.DailyAaratiImageConfig
{
    [Serializable]
    public class AartiImageSet
    {
        [Header("Background Images")]
        public Sprite backgroundImage;

        [Header("Kalash Images")]
        public Sprite kalashImages;

        [Header("Table Images")]
        public Sprite tableImages;

        [Header("Object Transform Settings")]
        public AartiObjectTransform[] objectTransforms;
    }
}
