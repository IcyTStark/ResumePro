using System;
using UnityEngine;

namespace Nukebox.Games.FTUE.Model
{
    [System.Serializable]
    public class FTUEStepInfo
    {
        public string ftueID;
        public NarrationDataSO narrationSteps;
        public string highlightItemTag;
        public Vector2 handTapPositionOffset;
        public bool highlightItem;
        public bool handTap;
        public bool action;
        public ActionType actionType = ActionType.None;
        public string sortingLayerName = "UIPopup";
        public int sortingOrder = 20000;
        public string cameraPanItemTag;
        public bool conditionToShow;
        public bool needActionToMoveNext;
    }

    public enum ActionType
    {
        None,
        MoveCamera,
    }
}
