using System;
using DG.Tweening;
using Nukebox.Games.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games
{
    public class DutiesPopupUI : MonoBehaviour
    {
        #region Variables

        [SerializeField] private GameObject iconPrefab;
        [SerializeField] private Button tapToContinue;
        [SerializeField] private Vector3 startWorldPosition;
        [SerializeField] private Transform targetTransform;
        #endregion

        #region Methods
        private void OnEnable()
        {
            tapToContinue.onClick.AddListener(OnClickTapToContinue);
            FTUEManager.SignalBus += OnSignalReceived;

        }

        private void OnSignalReceived(string obj)
        {
            if (obj == "FTUE_NarrationClickContinue")
            {
                FTUEManager.SignalBus -= OnSignalReceived;
                TweenIconToTarget(iconPrefab.transform.position, targetTransform, 1.5f);
            }
        }

        private void OnDisable()
        {
            tapToContinue.onClick.RemoveListener(OnClickTapToContinue);
            FTUEManager.SignalBus -= OnSignalReceived;
        }

        private void OnClickTapToContinue()
        {
            //TweenIconToTarget(iconPrefab.transform.position, targetTransform,1.5f);
        }

        public void TweenIconToTarget(Vector3 startWorldPosition, Transform targetTransform, float duration = 0.5f)
        {
            // Instantiate the icon
            GameObject icon = Instantiate(iconPrefab, startWorldPosition, Quaternion.identity, transform);

            // Optionally match the scale of the prefab
            icon.transform.localScale = Vector3.one;
            iconPrefab.SetActive(false);

            // Tween the icon to the target's world position
            icon.transform.DOMove(targetTransform.position, duration)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() =>
                {
                    FTUEManager.SignalBus?.Invoke("dutiesicontween");
                    gameObject.SetActive(false);
                });
        }
        #endregion
    }
}
