using System;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Utils.Timer;

namespace Nukebox.Games.Facilities.Facilities
{
    public class RenovationTimerView :  MonoBehaviour
    {
        #region Variables
        private TextMeshProUGUI timerText;
        private UtcTimerUtility timerUtility;
        private ISignalManager signalManager;
        private bool isTimerRunning;

        [SerializeField] private bool isMissionCard = false;
        #endregion

        [SerializeField] private FacilityTypes facility;

        #region Methods
        private void Awake()
        {
            if (!TryGetComponent(out timerText))
            {
                Debug.Log("");
            }

            signalManager = ServiceLocator.GetService<ISignalManager>();

            signalManager?.AddListener<OnRenovationProgress>(UpdateText);
            signalManager?.AddListener<OnGaneshaRenovationProgress>(UpdateGaneshaText);
        }

        private void OnDestroy()
        {
            signalManager?.RemoveListener<OnRenovationProgress>(UpdateText);
            signalManager?.RemoveListener<OnGaneshaRenovationProgress>(UpdateGaneshaText);
        }

        //private void StartTimer(OnTempleRenovationStartedSignal signal)
        //{
        //    if (isTimerRunning)
        //        return;
        //    var endTimeString = SaveManager.Instance.SaveData.facilitiesMasterSaveData.templeData.endRenovationTime;
        //    if (DateTime.TryParse(endTimeString, out var endTime))
        //    {
        //        if (endTime < DateTime.UtcNow)
        //            return;
        //        isTimerRunning = true;
        //        timerUtility = UtcTimerUtility.CreateTimer(endTime, OnTick, OnTimerEnd, true);
        //    }
        //}

        public void Start() 
        {
            //StartTimer(null);
        }

        private void OnTimerEnd()
        {
            signalManager?.SendSignal<OnRenovationEnded>();
        }

        private void UpdateText(OnRenovationProgress onRenovationProgress)
        {
            if (!isMissionCard)
            {
                if (onRenovationProgress.facility != facility)
                    return;
            }

            TimeSpan span = onRenovationProgress.span;

            if (!isMissionCard)
            {
                if (span.TotalHours >= 1)
                    timerText.text = $@"<font=""English"">{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}</font>";
                else
                    timerText.text = $@"<font=""English"">{span.Minutes:00}:{span.Seconds:00}</font>";
            }
            else
            {
                var renovationText = LocalizationManager.Instance.Service.Get("TIme_Remaining", timerText);
                if (span.TotalHours >= 1)
                {
                    timerText.text = renovationText.Replace("{0}", $@"<font=""English"">{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}</font>");
                }
                else
                {
                    timerText.text = renovationText.Replace("{0}", $@"<font=""English"">{span.Minutes:00}:{span.Seconds:00}</font>");
                }
            }
        }

        private void UpdateGaneshaText(OnGaneshaRenovationProgress onGaneshaRenovationProgress)
        {
            if (facility != FacilityTypes.GANESHTEMPLE)
                return;

            TimeSpan span = onGaneshaRenovationProgress.span;

            if (!isMissionCard)
            {
                if (span.TotalHours >= 1)
                    timerText.text = $@"<font=""English"">{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}</font>";
                else
                    timerText.text = $@"<font=""English"">{span.Minutes:00}:{span.Seconds:00}</font>";
            }
            else
            {

                var renovationText = LocalizationManager.Instance.Service.Get("TIme_Remaining", timerText);
                if (span.TotalHours >= 1)
                {
                    timerText.text = renovationText.Replace("{0}", $@"<font=""English"">{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}</font>");
                }
                else
                {
                    timerText.text = renovationText.Replace("{0}", $@"<font=""English"">{span.Minutes:00}:{span.Seconds:00}</font>");
                }
            }
        }

        //private void OnTick(TimeSpan span, float progress)
        //{

        //    signalManager?.SendSignal<OnRenovationProgress>(new OnRenovationProgress { progress=progress});
        //}
        #endregion
    }

    public class OnRenovationEnded { }
    public class OnRenovationProgress {
        public FacilityTypes facility;
        public TimeSpan span;
        public float progress;
    }
}