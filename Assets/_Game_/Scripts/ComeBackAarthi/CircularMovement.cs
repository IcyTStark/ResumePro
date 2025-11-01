using System.Collections;
using NaughtyAttributes;
using UnityEngine;
using DG.Tweening;
using static DebugMenu;
using System;

namespace Nukebox.Games.ComeBackAarthi
{
    public class CircularMovement : MonoBehaviour
    {
        [Header("Circle Settings")]
        public float radius = 2f;
        public float speed = 1f;
        public int repeatCount = 5;

        [Header("Circle Center")]
        public Vector3 centerPosition = Vector3.zero;

        private Vector3 startPosition;

        void Start()
        {
            centerPosition = transform.position + Vector3.up * radius;
            startPosition = transform.position;
        }

        public void MoveInCircle(int cnt,Action action)
        {
            repeatCount = cnt;
            // Kill any existing tweens on this transform
            transform.DOKill();
            StartCircularMovement(action);
        }

        void StartCircularMovement(Action action)
        {
            // Calculate duration for one full circle
            float duration = 2f * Mathf.PI / speed;

            // Create the circular movement sequence
            Sequence circleSequence = DOTween.Sequence();
            circleSequence.SetDelay(1f);
            for (int i = 0; i < repeatCount; i++)
            {
                // Manual circular movement using DOTween
                circleSequence.Append(
                    DOTween.To(() => 0f, angle => {
                        // Convert angle to radians, starting from -90° (bottom) going counter-clockwise
                        float radianAngle = -Mathf.PI / 2f - (angle * Mathf.Deg2Rad);
                        float x = centerPosition.x + Mathf.Cos(radianAngle) * radius;
                        float y = centerPosition.y + Mathf.Sin(radianAngle) * radius;
                        transform.position = new Vector3(x, y, transform.position.z);
                    }, 360f, duration)
                    .SetEase(Ease.Linear)
                );
            }

            // Ensure we end at exact start position
            circleSequence.AppendCallback(() => {
                transform.position = startPosition;
                Debug.Log($"Circular movement completed {repeatCount} times!");
            });
            circleSequence.onComplete = () => action?.Invoke();
            // Start the sequence
            circleSequence.Play();
        }

        void OnDestroy()
        {
            // Clean up tweens when object is destroyed
            transform.DOKill();
        }
    }
}