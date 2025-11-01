using System.Collections.Generic;
using UnityEngine.EventSystems;

using Input = UnityEngine.Input;

public static class EventSystemExtension
{
    private static readonly List<RaycastResult> tempResults = new List<RaycastResult>();

    public static bool IsPointerOverUIObject(this EventSystem eventSystem)
    {
        tempResults.Clear();
        var eventData = new PointerEventData(eventSystem);
        eventData.position = Input.mousePosition;
        eventSystem.RaycastAll(eventData, tempResults);
        return tempResults.Count > 0;
    }
}