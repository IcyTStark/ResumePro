using System;
using UnityEngine;
using UnityEngine.Events;

namespace Nukebox.Games
{
    public class ToggleBetweenObjects :  MonoBehaviour
    {
        public GameObject objectA;
        public GameObject objectB;

        public Action<bool> onToggleChanged;
        public UnityEvent<bool> onToggleChangedEvent;

        private bool isAActive = false;

        private void Start()
        {
            UpdateObjects();
        }

        public void Toggle()
        {
            isAActive = !isAActive;
            UpdateObjects();
            onToggleChanged?.Invoke(isAActive);
            onToggleChangedEvent?.Invoke(isAActive);
        }

        private void UpdateObjects()
        {
            if (objectA != null) objectA.SetActive(isAActive);
            if (objectB != null) objectB.SetActive(!isAActive);
        }

        public void SetState(bool val)
        {
            isAActive = val;
            UpdateObjects();
        }
    }
}
