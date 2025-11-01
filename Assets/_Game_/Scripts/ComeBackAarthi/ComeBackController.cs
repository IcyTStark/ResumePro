using System;
using Nukebox.Games.Aarathi;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.ComeBackAarthi
{
    public class ComeBackController : MonoBehaviour
    {
        [SerializeField] private ComeBackAarthiFirebaseData firebaseData;
        [SerializeField] private PreComeBackPopup preComeBackPopup;
        private ComeBackTimerManager _timerManager;
        private float _awakeTime;
        private ISignalManager signalManager;

        private ComeBackAarthiData currentActiveEvent;

        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        void Start()
        {
            int currentDivinityLevel = SaveSystemHelper.GameData.Data.divinityLevel;
            StaticCoroutineScheduler.StaticCoroutineScheduler.Schedule(() =>
            {
                if (firebaseData.IsEnabled(currentDivinityLevel))
                {
                    _timerManager = ComeBackTimerManager.CreateManager(
                        firebaseData,
                        OnEventStarted,
                        OnEventEnded
                    );
                    _timerManager.StartNextEvent();
                }
            }, 1);
        }

        private void OnEnable()
        {
            signalManager.AddListener<ComeBackAarthiEvent>(OnComeBackAarthiEvent);
        }

        private void OnDisable()
        {
            signalManager.RemoveListener<ComeBackAarthiEvent>(OnComeBackAarthiEvent);
        }

        private void OnComeBackAarthiEvent(ComeBackAarthiEvent aarthievent)
        {
            CheckAndTriggerEvent();
        }

        private void CheckAndTriggerEvent()
        {
            if (ComeBackAarthiScreen.Instance == null)
                return;

            if (currentActiveEvent == null)
                return;

            var isActivated = _timerManager.IsEventActivatedToday(currentActiveEvent.aarthiName);
            var isRunning = IsEventRunning();

            if (isActivated || !isRunning)
                return;

            if (AratiButtonController.DoingAarti || GenericAartiScreenController.DoingAarti)
                return;
            TriggerEvent(currentActiveEvent);
        }

        private void OnEventStarted(ComeBackAarthiData eventData)
        {
            if (ComeBackAarthiScreen.Instance == null)
                return;
            currentActiveEvent = eventData;
            Debug.Log($"Event {eventData.aarthiName} is now active!");

            CheckAndTriggerEvent();
        }

        private void TriggerEvent(ComeBackAarthiData eventData)
        {
            float elapsedTime = Time.time - _awakeTime;
            if (elapsedTime < firebaseData.WaitTimeForPreAarthiPopup)
            {                
                ComeBackAarthiScreen.Instance.InitializeSequence(eventData,()=>SaveEvent(eventData.aarthiName));
            }
            else
            {
                preComeBackPopup.ShowPopup(eventData, () => SaveEvent(eventData.aarthiName));
            }
        }

        private void SaveEvent(string val)
        {
            _timerManager.SaveEventActivation(val);
        }

        private void OnEventEnded(ComeBackAarthiData eventData)
        {
            Debug.Log($"Event {eventData.aarthiName} has ended!");
        }

        public void ResetTodaysEvents()
        {
            _timerManager?.ResetAllEventsForToday();
        }

        private DateTime ConvertToDateTime(TimeFormat timeFormat)
        {
            DateTime today = DateTime.Today;
            int hour = timeFormat.hour;

            return new DateTime(today.Year, today.Month, today.Day, hour, timeFormat.min, 0);
        }

        private bool IsEventRunning()
        {
            if (currentActiveEvent == null)
                return false;

            DateTime endTime = ConvertToDateTime(currentActiveEvent.endTime);
            DateTime startTime = ConvertToDateTime(currentActiveEvent.startTime);

            return (DateTime.Now > startTime && DateTime.Now <= endTime);
        }
    }
}

public class ComeBackAarthiEvent
{

}
