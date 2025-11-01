using Nukebox.Games.MissionSystem.Interfaces;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using Nukebox.Games.Core;
using Utils.ServiceLocator;
using Utils.Signals;

using DG.Tweening;
using System;

namespace Nukebox.Games.MissionSystem.UI
{
    public class MissionManagerUI : MonoBehaviour
    {
        [SerializeField] private MissionItemUI singleMissionUI;

        private const string PHASE1_SIGNAL = "Phase1";
        private const string PHASE2_SIGNAL = "Phase2";
        private const string PHASE3_SIGNAL = "Phase3";

        private GameMissionListener missionListener;

        private bool isInPhase3;
        private ISignalManager signalManager;
        private Vector2 defaultTransform;

        private void Awake()
        {
            signalManager ??= ServiceLocator.GetService<ISignalManager>();
            missionListener = GameMissionListener.Instance;
        }

        private void OnEnable()
        {
            missionListener.MissionManagerLong.OnActiveMissionsChanged += UpdateMissionUI;
            FTUEManager.SignalBus += OnPhaseActivated;
            singleMissionUI.claimReward.onClick.AddListener(OnMissionCardClicked);
            singleMissionUI.tasksIconButton.onClick.AddListener(OnTaskIconClicked);
            UpdateMissionUI(missionListener.MissionManagerLong.ActiveMissions);
            signalManager.AddListener<OnOpenFacilityPopup>(OnFacilityPopupOpen);
            signalManager.AddListener<OnCloseFacilityPopup>(OnFacilityPopupClose);
            defaultTransform = singleMissionUI.GetComponent<RectTransform>().anchoredPosition;
        }

        private void OnDisable()
        {
            FTUEManager.SignalBus -= OnPhaseActivated;
            missionListener.MissionManagerLong.OnActiveMissionsChanged -= UpdateMissionUI;
            singleMissionUI.claimReward.onClick.RemoveListener(OnMissionCardClicked);
            singleMissionUI.tasksIconButton.onClick.RemoveListener(OnTaskIconClicked);
            signalManager.RemoveListener<OnOpenFacilityPopup>(OnFacilityPopupOpen);
            signalManager.RemoveListener<OnCloseFacilityPopup>(OnFacilityPopupClose);
        }

        private void OnFacilityPopupClose(OnCloseFacilityPopup popup)
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (!ftueManager.IsSequenceCompleted("sequence3"))
                return;
            singleMissionUI.GetComponent<RectTransform>().anchoredPosition = defaultTransform;
        }

        private void OnFacilityPopupOpen(OnOpenFacilityPopup popup)
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            if (!ftueManager.IsSequenceCompleted("sequence3"))
                return;

            //defaultTransform = singleMissionUI.GetComponent<RectTransform>().anchoredPosition;

            singleMissionUI.transform.position = popup.cardTransform.position;
        }

        private void OnPhaseActivated(string signalId)
        {
            IMission<long> missionToShow = null;

            switch (signalId)
            {
                case PHASE1_SIGNAL:
                    Debug.Log("FTUE: Received Phase 1 Mission signal");
                    missionToShow = missionListener.MissionManagerLong.GetMission("M027");
                    break;

                case PHASE2_SIGNAL:
                    Debug.Log("FTUE: Received Phase 2 Mission signal");
                    missionToShow = missionListener.MissionManagerLong.GetMission("M008");
                    isInPhase3 = true;
                    break;

                case PHASE3_SIGNAL:
                    Debug.Log("FTUE: Received Phase 3 Mission signal");
                    missionToShow = missionListener.MissionManagerLong.GetMission("M078");
                    break;
            }

            if (missionToShow != null && !missionToShow.IsCompleted && !missionToShow.IsClaimed)
            {
                ShowSingleMission(missionToShow);
            }
        }

        private void UpdateMissionUI(List<IMission<long>> activeMissions)
        {
            var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

            bool isAllMissionsCompleted = missionListener.MissionManagerLong.DidClaimAllMissionFromCurrentPool();

            if (isAllMissionsCompleted)
            {
                Debug.Log("[MissionManagerUI] All missions completed - Hiding mission card permanently");
                HideMissionCard();
                return;
            }

            if (activeMissions == null || activeMissions.Count == 0)
            {
                MoveOutMissionCardSignal bringInHUDSignal = new MoveOutMissionCardSignal
                {
                    moveOut = true
                };
                var signalManager = ServiceLocator.GetService<ISignalManager>();
                signalManager?.SendSignal(bringInHUDSignal);

                return;
            }

            if (!ftueManager.IsSequenceCompleted("sequence4"))
            {
                HideMissionCard();
                return;
            }

            var topMission = activeMissions[0];
            ShowSingleMission(topMission);

            bool showAlert = false;
            for (int i = 1; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].IsCompleted)
                {
                    showAlert = true;
                    break;
                }
            }
            singleMissionUI.SetAlertIndicator(showAlert);
        }

        private void ShowSingleMission(IMission<long> mission)
        {
            UpdateMissionUIElement(singleMissionUI, mission);
            //singleMissionUI.gameObject.SetActive(true);
        }

        private void HideMissionCard()
        {
            singleMissionUI.gameObject.SetActive(false);
        }

        private void UpdateMissionUIElement(MissionItemUI uiElement, IMission<long> mission)
        {
            uiElement.SetMissionData(mission);
            uiElement.Init();
        }

        private void OnMissionCardClicked()
        {
            var mission = singleMissionUI.Mission;
            if (mission == null) return;
            if (mission.IsCompleted)
            {
                // Claim reward logic is handled in MissionItemUI, but you can add extra effects here if needed
            }
            else
            {
                NavigateToMission(mission);
            }
        }

        private void OnTaskIconClicked()
        {
            // Open Mandir Duties popup
            // MandirDutiesPopup.Show(); // Implement this if available
        }

        private void NavigateToMission(IMission<long> mission)
        {
            // Example navigation logic based on mission type or id
            // You may need to expand this based on your mission types
            if (mission.Name.Contains("Unlock Facility") || mission.Name.Contains("Upgrade Facility"))
            {
                // Move camera to facility and open popup
                // FacilityNavigator.GoToFacility(mission.TargetFacilityId); // Implement this if available
            }
            else if (mission.Name.Contains("Serve Devotee"))
            {
                // DevoteeInfoPopup.Show(); // Implement this if available
            }
            else if (mission.Name.Contains("Punya"))
            {
                // PunyaInfoPopup.Show(); // Implement this if available
            }
            else if (mission.Name.Contains("Booster"))
            {
                // FacilityNavigator.GoToShivTemple(); // Implement this if available
            }
        }
    }

    public class OnOpenFacilityPopup
    {
        public Transform cardTransform;
    }
    public class OnCloseFacilityPopup { }
}