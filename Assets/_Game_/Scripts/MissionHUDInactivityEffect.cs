using UnityEngine;
using UnityEngine.UI;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Core;
using Utils.ServiceLocator;
using Nukebox.Games.MissionSystem.UI;

namespace Nukebox.Games
{
    public class MissionHUDInactivityEffect : MonoBehaviour
    {
        #region Variables
        [Header("Inactivity Settings")]
        [SerializeField] private float inactivityTime = 10f;

        [Header("Animator Settings")]
        [SerializeField] private Animator hudAnimator;
        [SerializeField] private string bounceAnimTrigger = "In";

        [Header("Finger Tap Settings")]
        [SerializeField] private GameObject fingerTapObject;
        [SerializeField] private Animator fingerTapAnimator;
        [SerializeField] private string fingerTapTrigger = "ClickOrTap";

        private float inactivityTimer;
        private bool effectActive;
        private float animationRepeatDelay = 2f;
        private float lastAnimationTime;
        private FTUEManager ftueManager;
        private FacilityUpgradeHandler facility;
        private MissionItemUI missionItemUI;
        #endregion

        #region Unity Methods
        private void Start()
        {
            ResetInactivityTimer();
            ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();
            facility = ServiceLocator.GetService<FacilityUpgradeHandler>() ?? FindFirstObjectByType<FacilityUpgradeHandler>();
            missionItemUI = GetComponent<MissionItemUI>();
        }

        private void Update()
        {
            if (HasUserInput())
            {
                if (effectActive)
                    StopEffect();

                ResetInactivityTimer();
            }
            else
            {
                inactivityTimer += Time.deltaTime;
                missionItemUI ??= GetComponent<MissionItemUI>();
                facility ??= ServiceLocator.GetService<FacilityUpgradeHandler>() ?? FindFirstObjectByType<FacilityUpgradeHandler>();

                if (inactivityTimer >= inactivityTime && !effectActive && !ftueManager.IsRunning && facility!=null && !facility.gameObject.activeSelf && missionItemUI != null && missionItemUI.isMissionEnabled)
                    StartEffect();

                if (effectActive && Time.time - lastAnimationTime >= animationRepeatDelay)
                {
                    hudAnimator.SetBool(bounceAnimTrigger, true);

                    if (fingerTapAnimator != null)
                        fingerTapAnimator.SetTrigger(fingerTapTrigger);

                    lastAnimationTime = Time.time;
                }
            }
        }
        #endregion

        #region Inactivity Logic
        private bool HasUserInput()
        {
#if UNITY_EDITOR
            if (UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.GetMouseButton(1) || UnityEngine.Input.GetMouseButton(2) ||
                Mathf.Abs(UnityEngine.Input.GetAxis("Mouse X")) > 0.01f || Mathf.Abs(UnityEngine.Input.GetAxis("Mouse Y")) > 0.01f)
                return true;
#endif

            if (UnityEngine.Input.touchCount > 0)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    var touch = UnityEngine.Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                        return true;
                }
            }

            return false;
        }

        private void ResetInactivityTimer()
        {
            if (SaveSystemHelper.GameData.Data.divinityLevel == 0)
                inactivityTime = 1;
            else
                inactivityTime = 10;

            inactivityTimer = 0f;
        }

        private void StartEffect()
        {
            effectActive = true;

            hudAnimator.SetBool(bounceAnimTrigger, true);

            if (fingerTapObject != null)
                fingerTapObject.SetActive(true);

            if (fingerTapAnimator != null)
                fingerTapAnimator.SetTrigger(fingerTapTrigger);

            lastAnimationTime = Time.time;
        }

        private void StopEffect()
        {
            effectActive = false;

            if (fingerTapObject != null)
                fingerTapObject.SetActive(false);

            hudAnimator.SetBool(bounceAnimTrigger, false);
        }

        public void RegisterUserAction()
        {
            if (effectActive)
                StopEffect();

            ResetInactivityTimer();
        }

        public void SetAnimationRepeatDelay(float delay)
        {
            animationRepeatDelay = Mathf.Max(0.1f, delay);
        }
        #endregion
    }
}
