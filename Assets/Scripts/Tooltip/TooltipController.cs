using System.Collections;
using NaughtyAttributes;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Localization.Mono;
using TMPro;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Tooltip
{
    public class TooltipController :  MonoBehaviour
    {
        #region Variables
        [SerializeField][ReadOnly] protected TempleBoosterManager templeBoosterManager;

        [SerializeField] private BoosterTypes boosterType;
        [Header("UI References")]
        public GameObject tooltipPanel;   
        public TextMeshProUGUI tooltipText;

        [Header("Settings")]
        public float showDuration = 2f;

        private Coroutine hideCoroutine;
        #endregion

        #region Methods
        private void Awake()
        {
            templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>() ?? FindFirstObjectByType<TempleBoosterManager>();
        }

        private void Start()
        {
            if (tooltipPanel != null)
                tooltipPanel.SetActive(false);  // Make sure tooltip is hidden initially
        }

        // Call this method on button click
        public void ShowTooltip(string message)
        {
            templeBoosterManager ??= ServiceLocator.GetService<TempleBoosterManager>() ?? FindFirstObjectByType<TempleBoosterManager>();

            if (tooltipPanel == null || tooltipText == null)
            {
                Debug.LogWarning("Tooltip UI references not assigned.");
                return;
            }

            var progressText = LocalizationManager.Instance.Service.Get(message, tooltipText);
            if(boosterType == BoosterTypes.Aarthi)
            progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{templeBoosterManager.AartiConfigSO.PunyaMultiplier}</font>");
            else if(boosterType == BoosterTypes.Bhajan)
                progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{templeBoosterManager.BhajanConfigSO.DevoteeSpawnIntervalReductionPercentage}</font>");
            else if(boosterType == BoosterTypes.VipDarashan)
                progressText = SafeFormatter.TryFormat(progressText, $@"<font=""English"">x{templeBoosterManager.VipDarshanConfigSO.PrayerTimeReductionPercentage}</font>");

            tooltipText.text = progressText;
            tooltipPanel.SetActive(true);

            if (hideCoroutine != null)
                StopCoroutine(hideCoroutine);

            hideCoroutine = StartCoroutine(HideTooltipAfterDelay(showDuration));
        }

        private IEnumerator HideTooltipAfterDelay(float delay)
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(delay);
            tooltipPanel.SetActive(false);
        }
        #endregion
    }
}
