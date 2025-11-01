using System;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games
{
    public class PunyaTrailManager : MonoBehaviour
    {
        #region Variables
        private ISignalManager signalManager;
        [SerializeField] private GameObject particle;
        [SerializeField] private GameObject doubleMultiplierParticle;

        private Action regularParticleCallback;
        private Action multiplierParticleCallback;
        #endregion

        #region Methods
        private void Awake()
        {
            signalManager = ServiceLocator.GetService<ISignalManager>();
        }

        private void Start()
        {
            signalManager.AddListener<ShowTrailEvent>(ShowTrail);
            signalManager.AddListener<Show2XMultiplierTrainEvent>(Show2XTrail);
        }

        private void OnDestroy()
        {
            signalManager.RemoveListener<ShowTrailEvent>(ShowTrail);
            signalManager.RemoveListener<Show2XMultiplierTrainEvent>(Show2XTrail);
        }

        private void ShowTrail(ShowTrailEvent showTrailEvent)
        {
            regularParticleCallback = showTrailEvent.callback;
            signalManager.AddListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);
            particle.SetActive(true);
        }

        private void Show2XTrail(Show2XMultiplierTrainEvent showTrailEvent)
        {
            multiplierParticleCallback = showTrailEvent.callback;
            signalManager.AddListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);
            doubleMultiplierParticle.SetActive(true);
        }

        private void OnMissionRewardClaimed(OnMissionCompletePunyaRewardClaimedSignal signal)
        {
            //if (signal.instanceID != particle.GetInstanceID())
            //    return;

            //signalManager.RemoveListener<OnMissionCompletePunyaRewardClaimedSignal>(OnMissionRewardClaimed);
            //callback?.Invoke();

            //if (particle.activeInHierarchy)
            //{
            //    particle.SetActive(false);
            //}

            //if (doubleMultiplierParticle.activeInHierarchy)
            //{
            //    doubleMultiplierParticle.SetActive(false);
            //    signalManager.SendSignal(new TriggerDoubleMultiplierTimerSignal()
            //    {
            //        turnOnTimer = true
            //    });
            //}

            if (signal.instanceID == particle.GetInstanceID())
            {
                // Handle regular particle collision
                regularParticleCallback?.Invoke();
                if (particle.activeInHierarchy)
                {
                    particle.SetActive(false);
                }
                regularParticleCallback = null; // Clear callback
            }
            else if (signal.instanceID == doubleMultiplierParticle.GetInstanceID())
            {
                // Handle multiplier particle collision
                multiplierParticleCallback?.Invoke();
                if (doubleMultiplierParticle.activeInHierarchy)
                {
                    doubleMultiplierParticle.SetActive(false);
                    signalManager.SendSignal(new TriggerDoubleMultiplierTimerSignal()
                    {
                        turnOnTimer = true
                    });
                }
                multiplierParticleCallback = null; // Clear callback
            }
        }
        #endregion
    }

    public class ShowTrailEvent
    {
        public Action callback;
    }

    public class Show2XMultiplierTrainEvent
    {
        public Action callback;
    }
}

public class TriggerDoubleMultiplierTimerSignal
{
    public bool turnOnTimer;
}