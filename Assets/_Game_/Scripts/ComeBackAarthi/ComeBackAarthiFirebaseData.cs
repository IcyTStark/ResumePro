using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi
{
	[CreateAssetMenu(fileName = "ComeBackAarthiConfig", menuName = "ScriptableObjects/Parameters/ComeBackAarthiConfig")]
	public class ComeBackAarthiFirebaseData : FirebaseAsset
	{
        [SerializeField] private bool isEnabled;
        [SerializeField] private int unlockAtDivinity;
        [SerializeField] private List<ComeBackAarthiData> comeBackAarthiData;
        [SerializeField] private int sequenceWaitTimeInSec;
        [SerializeField] private int sequenceExitTimeInSec;
        [SerializeField] private int autoSequenceWaitTimeInSec;
        [SerializeField] private int thaliRotationCount;
        [SerializeField] private int waitTimeForPreAarthiPopup;
        [SerializeField] private int countDownForPreAarthi;
        [SerializeField] private int potTravelTimeInSec;

        public List<ComeBackAarthiData> ComeBackAarthiData => comeBackAarthiData;
        public int SequenceWaitTimeInSec => sequenceWaitTimeInSec;
        public int SequenceExitTimeInSec => sequenceExitTimeInSec;
        public int AutoSequenceWaitTimeInSec => autoSequenceWaitTimeInSec;
        public int ThaliRotationCount => thaliRotationCount;
        public int WaitTimeForPreAarthiPopup => waitTimeForPreAarthiPopup;
        public int CountDownForPreAarthi => countDownForPreAarthi;
        public int PotTravelTimeInSec => potTravelTimeInSec;

        public bool IsEnabled(int currentDivinitLevel)
        {
            return isEnabled && currentDivinitLevel >= unlockAtDivinity;
        }
    }

	[System.Serializable]
	public class ComeBackAarthiData
	{
        public string aarthiName;
        public string aarthiDesckey;
        public TimeFormat startTime;
        public TimeFormat endTime;
        public bool fullSequence;
    }

    [System.Serializable]
    public class TimeFormat
    {
        public int hour;
        public int min;
    }
}
