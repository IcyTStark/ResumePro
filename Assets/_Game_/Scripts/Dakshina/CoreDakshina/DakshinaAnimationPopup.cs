using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Dakshina.CoreDakshina
{
    public class DakshinaAnimationPopup : BaseAnimationPopup
    {
        [Header("Dakshina Hand Animation")]
        [SerializeField] private Image handImage;
        [SerializeField] private Image rightHandImage;
        [SerializeField] private Image leftHandImage;

        private Vector3 originalRightHandPosition;
        private Vector3 originalLeftHandPosition;

        public override void Initialize(IBaseVFXService vfxService)
        {
            base.Initialize(vfxService);

            if (rightHandImage != null)
                originalRightHandPosition = rightHandImage.transform.localPosition;

            if (leftHandImage != null)
                originalLeftHandPosition = leftHandImage.transform.localPosition;
        }

        protected override System.Collections.IEnumerator AnimateElements()
        {
            float elapsedTime = 0f;
            Vector3 rightStartPos = originalRightHandPosition;
            Vector3 leftStartPos = originalLeftHandPosition;

            Vector3 rightTargetPos = new Vector3(0, rightStartPos.y, rightStartPos.z);
            Vector3 leftTargetPos = new Vector3(0, leftStartPos.y, leftStartPos.z);

            // Phase 1: Move hands together
            while (elapsedTime < animationDuration * 0.5f)
            {
                float progress = elapsedTime / (animationDuration * 0.5f);
                float curveValue = animationCurve.Evaluate(progress);

                if (rightHandImage != null)
                    rightHandImage.transform.localPosition = Vector3.Lerp(rightStartPos, rightTargetPos, curveValue);

                if (leftHandImage != null)
                    leftHandImage.transform.localPosition = Vector3.Lerp(leftStartPos, leftTargetPos, curveValue);

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);

            // Phase 2: Move hands back
            elapsedTime = 0f;
            while (elapsedTime < animationDuration * 0.5f)
            {
                float progress = elapsedTime / (animationDuration * 0.5f);
                float curveValue = animationCurve.Evaluate(progress);

                if (rightHandImage != null)
                    rightHandImage.transform.localPosition = Vector3.Lerp(rightTargetPos, rightStartPos, curveValue);

                if (leftHandImage != null)
                    leftHandImage.transform.localPosition = Vector3.Lerp(leftTargetPos, leftStartPos, curveValue);

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            if (rightHandImage != null)
                rightHandImage.transform.localPosition = originalRightHandPosition;

            if (leftHandImage != null)
                leftHandImage.transform.localPosition = originalLeftHandPosition;

            CompleteAnimation();
        }
    }
}
