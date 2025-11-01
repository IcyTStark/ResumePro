using System.Collections.Generic;
using Nukebox.Games.Core;
using Nukebox.Input;
using UnityEngine;
using Utils.ServiceLocator;

namespace Nukebox.Games.UI
{
    public class BackButtonDispatcher : Singleton<BackButtonDispatcher>, IAndroidBackButtonDispatcher
    {
        private List<IAndroidBackButtonReceiver> receivers = new List<IAndroidBackButtonReceiver>();

        [SerializeField] private float cooldownTimer = 0.5f;

        private float lastRegisteredTime;

        public void AddReceiver(IAndroidBackButtonReceiver receiver) => receivers.Add(receiver);

        public void OnBackButtonPressed()
        {
            foreach (var receiver in receivers)
            {
                receiver.OnBackKeyPressed();
            }
        }

        public void RemoveReceiver(IAndroidBackButtonReceiver receiver)
        {
            if (receivers != null && receiver != null)
            {
                receivers.Remove(receiver);
            }
        }

        private void Update()
        {
            //Disable the back key if interaction blocker is on
            var backButtonBlocked = GameUIInteractionBlockManager.Instance.IsUiBlockerOn;
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (backButtonBlocked || (ftueManager!=null && (!ftueManager.IsSequenceCompleted("sequence5") || ftueManager.IsRunning)))
                return;

#if !UNITY_EDITOR
            if (Application.platform == RuntimePlatform.Android)
#endif
            {
                if (UnityEngine.Input.GetKey(KeyCode.Escape))
                {
                    if (Time.time - lastRegisteredTime > cooldownTimer)
                    {
                        OnBackButtonPressed();
                    }

                    lastRegisteredTime = Time.time;
                }
            }
        }
    }

    internal interface IAndroidBackButtonDispatcher
    {
        void AddReceiver(IAndroidBackButtonReceiver receiver);
        void OnBackButtonPressed();
        void RemoveReceiver(IAndroidBackButtonReceiver receiver);
    }

    public interface IAndroidBackButtonReceiver
    {
        void OnBackKeyPressed();
    }
}
