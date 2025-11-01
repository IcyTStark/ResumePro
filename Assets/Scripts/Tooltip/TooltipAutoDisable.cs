using System.Collections;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;

namespace Nukebox.Games.Tooltip
{
    public class TooltipAutoDisable :  MonoBehaviour
    {
        public float duration = 5f;
        private Coroutine disableCoroutine;

        void OnEnable()
        {
            disableCoroutine = StartCoroutine(DisableAfterTime());
        }

        void OnDisable()
        {
            if (disableCoroutine != null)
            {
                StopCoroutine(disableCoroutine);
            }
        }

        IEnumerator DisableAfterTime()
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(duration);
            gameObject.SetActive(false);
        }
    }
}
