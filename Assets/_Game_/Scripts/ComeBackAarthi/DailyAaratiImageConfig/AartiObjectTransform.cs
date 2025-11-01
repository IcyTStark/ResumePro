using System;
using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi.DailyAaratiImageConfig
{
    [Serializable]
    public class AartiObjectTransform
    {
        [Header("Transform Properties")]
        public bool enableObject = true;
        public string id;
        public Vector3 position = Vector3.zero;
        public Vector3 rotation = Vector3.zero;
        public Vector3 scale = Vector3.one;

        [Header("Transform Modes")]
        public bool useLocalPosition = true;
        public bool useLocalRotation = true;

        [Header("UI Anchors (For RectTransform)")]
        public Vector2 anchorMin = new Vector2(0.5f, 0.5f); // Default center
        public Vector2 anchorMax = new Vector2(0.5f, 0.5f); // Default center
    }
}
