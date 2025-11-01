using Cysharp.Threading.Tasks;
using DG.Tweening;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using Nukebox.Games.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "DoTweenIconTrailAction", menuName = "FTUE/Actions/DoTweenIconTrail")]
    public class DoTweenIconTrailActionSO : FTUEActionDataSO
    {
        #region Variables
        [Header("Source & Target")]
        [SerializeField] private PositionSource _sourceType = PositionSource.ElementById;
        [SerializeField] private string _sourceElementId;
        [SerializeField] private Vector3 _customSourcePosition;

        [SerializeField] private PositionSource _targetType = PositionSource.ElementById;
        [SerializeField] private string _targetElementId;
        [SerializeField] private Vector3 _customTargetPosition;

        [Header("Icon Settings")]
        [SerializeField] private IconSource _iconSource = IconSource.Prefab;
        [SerializeField] private GameObject _iconPrefab;
        [SerializeField] private string _existingIconId;
        [SerializeField] private Sprite _iconSprite;
        [SerializeField] private Vector2 _iconSize = Vector2.one * 50f;

        [Header("Animation Settings")]
        [SerializeField] private float _duration = 1f;
        [SerializeField] private Ease _easeType = Ease.OutQuad;
        [SerializeField] private AnimationCurve _customCurve;
        [SerializeField] private bool _useCustomCurve = false;

        [Header("Movement Type")]
        [SerializeField] private MovementType _movementType = MovementType.StraightLine;
        [SerializeField] private float _arcHeight = 100f;
        [SerializeField] private Vector3 _bounceStrength = Vector3.one * 50f;
        [SerializeField] private int _bounceCount = 3;

        [Header("Trail Effects")]
        [SerializeField] private bool _enableTrail = false;
        [SerializeField] private int _trailCount = 5;
        [SerializeField] private float _trailDelay = 0.1f;
        [SerializeField] private float _trailAlphaMultiplier = 0.7f;
        [SerializeField] private float _trailScaleMultiplier = 0.8f;

        [Header("Scale Animation")]
        [SerializeField] private bool _animateScale = false;
        [SerializeField] private Vector3 _startScale = Vector3.one;
        [SerializeField] private Vector3 _endScale = Vector3.one;
        [SerializeField] private AnimationCurve _scaleCurve = AnimationCurve.Linear(0, 1, 1, 1);

        [Header("Rotation Animation")]
        [SerializeField] private bool _animateRotation = false;
        [SerializeField] private Vector3 _rotationAmount = Vector3.forward * 360f;
        [SerializeField] private RotateMode _rotateMode = RotateMode.Fast;

        [Header("Effects")]
        [SerializeField] private bool _punchScaleOnStart = false;
        [SerializeField] private Vector3 _punchScaleStrength = Vector3.one * 0.3f;
        [SerializeField] private bool _punchScaleOnEnd = false;
        [SerializeField] private bool _destroyOnComplete = true;
        [SerializeField] private bool _playAudioOnComplete = false;
        [SerializeField] private string _completionAudioClip;

        [Header("Multiple Icons")]
        [SerializeField] private bool _spawnMultiple = false;
        [SerializeField] private int _iconCount = 3;
        [SerializeField] private float _spawnInterval = 0.2f;
        [SerializeField] private Vector2 _randomOffset = Vector2.zero;

        // Runtime variables
        private List<GameObject> _spawnedIcons = new List<GameObject>();
        private List<Sequence> _activeSequences = new List<Sequence>();
        private Transform _canvasTransform;
        #endregion

        #region Enums
        public enum PositionSource
        {
            ElementById,
            CustomWorldPosition,
            CustomScreenPosition,
            MousePosition,
            CameraCenter
        }

        public enum IconSource
        {
            Prefab,
            ExistingElement,
            SpriteOnly
        }

        public enum MovementType
        {
            StraightLine,
            Arc,
            Bounce,
            Spiral,
            ZigZag
        }
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {
            // Get canvas for UI space calculations
            _canvasTransform = FindCanvasTransform();

            Vector3 sourcePos = GetPosition(_sourceType, _sourceElementId, _customSourcePosition, context);
            Vector3 targetPos = GetPosition(_targetType, _targetElementId, _customTargetPosition, context);

            if (_spawnMultiple)
            {
                await SpawnMultipleIcons(sourcePos, targetPos, context);
            }
            else
            {
                await SpawnSingleIcon(sourcePos, targetPos, context);
            }

            // Apply delay if specified
            if (Delay > 0)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
            }
        }

        private async UniTask SpawnSingleIcon(Vector3 sourcePos, Vector3 targetPos, FTUEContext context)
        {
            GameObject icon = CreateIcon(sourcePos);
            if (icon != null)
            {
                await AnimateIcon(icon, sourcePos, targetPos, context.Manager.GetCancellationToken());
            }
        }

        private async UniTask SpawnMultipleIcons(Vector3 sourcePos, Vector3 targetPos, FTUEContext context)
        {
            List<UniTask> animationTasks = new List<UniTask>();

            for (int i = 0; i < _iconCount; i++)
            {
                // Add random offset to source position
                Vector3 randomizedSource = sourcePos + new Vector3(
                    UnityEngine.Random.Range(-_randomOffset.x, _randomOffset.x),
                    UnityEngine.Random.Range(-_randomOffset.y, _randomOffset.y),
                    0
                );

                GameObject icon = CreateIcon(randomizedSource);
                if (icon != null)
                {
                    // Create trail effect if enabled
                    if (_enableTrail)
                    {
                        await CreateTrailEffect(icon, randomizedSource, targetPos, context.Manager.GetCancellationToken());
                    }

                    // Start animation task
                    animationTasks.Add(AnimateIcon(icon, randomizedSource, targetPos, context.Manager.GetCancellationToken()));
                }

                // Wait between spawns
                if (i < _iconCount - 1 && _spawnInterval > 0)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(_spawnInterval), cancellationToken: context.Manager.GetCancellationToken());
                }
            }

            // Wait for all animations to complete
            await UniTask.WhenAll(animationTasks);
        }

        private GameObject CreateIcon(Vector3 position)
        {
            GameObject icon = null;

            switch (_iconSource)
            {
                case IconSource.Prefab:
                    if (_iconPrefab != null)
                    {
                        icon = Instantiate(_iconPrefab, position, Quaternion.identity, _canvasTransform);
                    }
                    break;

                case IconSource.ExistingElement:
                    if (!string.IsNullOrEmpty(_existingIconId))
                    {
                        GameObject existing = GameObject.Find(_existingIconId);
                        if (existing != null)
                        {
                            icon = Instantiate(existing, position, Quaternion.identity, _canvasTransform);
                        }
                    }
                    break;

                case IconSource.SpriteOnly:
                    icon = CreateSpriteIcon(position);
                    break;
            }

            if (icon != null)
            {
                _spawnedIcons.Add(icon);

                // Set initial scale
                if (_animateScale)
                {
                    icon.transform.localScale = _startScale;
                }

                // Punch scale on start
                if (_punchScaleOnStart)
                {
                    icon.transform.DOPunchScale(_punchScaleStrength, 0.3f, 5);
                }
            }

            return icon;
        }

        private GameObject CreateSpriteIcon(Vector3 position)
        {
            GameObject iconObj = new GameObject("FTUE_TrailIcon");
            iconObj.transform.SetParent(_canvasTransform);
            iconObj.transform.position = position;

            // Add Image component for UI
            if (_canvasTransform != null)
            {
                Image image = iconObj.AddComponent<Image>();
                image.sprite = _iconSprite;
                image.SetNativeSize();

                RectTransform rect = iconObj.GetComponent<RectTransform>();
                rect.sizeDelta = _iconSize;
            }
            else
            {
                // Add SpriteRenderer for world space
                SpriteRenderer spriteRenderer = iconObj.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = _iconSprite;
            }

            return iconObj;
        }

        private async UniTask CreateTrailEffect(GameObject leadIcon, Vector3 sourcePos, Vector3 targetPos, System.Threading.CancellationToken token)
        {
            for (int i = 0; i < _trailCount; i++)
            {
                GameObject trailIcon = CreateIcon(sourcePos);
                if (trailIcon != null)
                {
                    // Make trail icon smaller and more transparent
                    float trailMultiplier = Mathf.Pow(_trailAlphaMultiplier, i + 1);
                    float scaleMultiplier = Mathf.Pow(_trailScaleMultiplier, i + 1);

                    trailIcon.transform.localScale *= scaleMultiplier;

                    // Adjust alpha
                    var image = trailIcon.GetComponent<Image>();
                    var spriteRenderer = trailIcon.GetComponent<SpriteRenderer>();

                    if (image != null)
                    {
                        Color color = image.color;
                        color.a *= trailMultiplier;
                        image.color = color;
                    }
                    else if (spriteRenderer != null)
                    {
                        Color color = spriteRenderer.color;
                        color.a *= trailMultiplier;
                        spriteRenderer.color = color;
                    }

                    // Delay trail start
                    await UniTask.Delay(TimeSpan.FromSeconds(_trailDelay * (i + 1)), cancellationToken: token);

                    // Animate trail icon
                    AnimateIcon(trailIcon, sourcePos, targetPos, token).Forget();
                }
            }
        }

        private async UniTask AnimateIcon(GameObject icon, Vector3 sourcePos, Vector3 targetPos, System.Threading.CancellationToken token)
        {
            if (icon == null) return;

            Sequence sequence = DOTween.Sequence();
            _activeSequences.Add(sequence);

            // Create movement tween based on type
            Tween moveTween = CreateMovementTween(icon, sourcePos, targetPos);
            sequence.Append(moveTween);

            // Add scale animation
            if (_animateScale)
            {
                Tween scaleTween = icon.transform.DOScale(_endScale, _duration);
                if (_useCustomCurve)
                {
                    scaleTween.SetEase(_scaleCurve);
                }
                sequence.Join(scaleTween);
            }

            // Add rotation animation
            if (_animateRotation)
            {
                Tween rotateTween = icon.transform.DORotate(_rotationAmount, _duration, _rotateMode);
                sequence.Join(rotateTween);
            }

            // Set easing
            if (_useCustomCurve)
            {
                sequence.SetEase(_customCurve);
            }
            else
            {
                sequence.SetEase(_easeType);
            }

            // Add completion callback
            sequence.OnComplete(() => OnAnimationComplete(icon));

            // Wait for completion or cancellation
            try
            {
                // NEW (working solution)
                var tcs = new UniTaskCompletionSource();

                sequence.OnComplete(() => tcs.TrySetResult());
                sequence.OnKill(() => tcs.TrySetResult());

                if (token.CanBeCanceled)
                {
                    token.Register(() =>
                    {
                        sequence?.Kill();
                        tcs.TrySetCanceled();
                    });
                }

                await tcs.Task;
            }
            catch (OperationCanceledException)
            {
                sequence?.Kill();
            }
        }

        private Tween CreateMovementTween(GameObject icon, Vector3 sourcePos, Vector3 targetPos)
        {
            switch (_movementType)
            {
                case MovementType.StraightLine:
                    return icon.transform.DOMove(targetPos, _duration);

                case MovementType.Arc:
                    Vector3[] arcPath = CreateArcPath(sourcePos, targetPos);
                    return icon.transform.DOPath(arcPath, _duration, PathType.CatmullRom);

                case MovementType.Bounce:
                    Vector3[] bouncePath = CreateBouncePath(sourcePos, targetPos);
                    return icon.transform.DOPath(bouncePath, _duration, PathType.Linear);

                case MovementType.Spiral:
                    Vector3[] spiralPath = CreateSpiralPath(sourcePos, targetPos);
                    return icon.transform.DOPath(spiralPath, _duration, PathType.CatmullRom);

                case MovementType.ZigZag:
                    Vector3[] zigzagPath = CreateZigZagPath(sourcePos, targetPos);
                    return icon.transform.DOPath(zigzagPath, _duration, PathType.Linear);

                default:
                    return icon.transform.DOMove(targetPos, _duration);
            }
        }

        private Vector3[] CreateArcPath(Vector3 start, Vector3 end)
        {
            Vector3 midPoint = Vector3.Lerp(start, end, 0.5f) + Vector3.up * _arcHeight;
            return new Vector3[] { start, midPoint, end };
        }

        private Vector3[] CreateBouncePath(Vector3 start, Vector3 end)
        {
            List<Vector3> path = new List<Vector3> { start };

            for (int i = 1; i <= _bounceCount; i++)
            {
                float t = (float)i / (_bounceCount + 1);
                Vector3 bouncePos = Vector3.Lerp(start, end, t);
                bouncePos.y += _bounceStrength.y * Mathf.Sin(t * Mathf.PI);
                path.Add(bouncePos);
            }

            path.Add(end);
            return path.ToArray();
        }

        private Vector3[] CreateSpiralPath(Vector3 start, Vector3 end)
        {
            List<Vector3> path = new List<Vector3>();
            int segments = 20;

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector3 pos = Vector3.Lerp(start, end, t);

                // Add spiral offset
                float spiralRadius = Mathf.Lerp(50f, 0f, t);
                float angle = t * 720f * Mathf.Deg2Rad; // 2 full rotations

                pos.x += Mathf.Cos(angle) * spiralRadius;
                pos.y += Mathf.Sin(angle) * spiralRadius;

                path.Add(pos);
            }

            return path.ToArray();
        }

        private Vector3[] CreateZigZagPath(Vector3 start, Vector3 end)
        {
            List<Vector3> path = new List<Vector3> { start };
            int zigzagCount = 4;

            for (int i = 1; i < zigzagCount; i++)
            {
                float t = (float)i / zigzagCount;
                Vector3 zigzagPos = Vector3.Lerp(start, end, t);

                // Alternate left and right
                float offset = (i % 2 == 0 ? -1 : 1) * 50f;
                Vector3 perpendicular = Vector3.Cross((end - start).normalized, Vector3.forward).normalized;
                zigzagPos += perpendicular * offset;

                path.Add(zigzagPos);
            }

            path.Add(end);
            return path.ToArray();
        }

        private void OnAnimationComplete(GameObject icon)
        {
            // Punch scale on end
            if (_punchScaleOnEnd && icon != null)
            {
                icon.transform.DOPunchScale(_punchScaleStrength, 0.3f, 5);
            }

            // Play completion audio
            if (_playAudioOnComplete && !string.IsNullOrEmpty(_completionAudioClip))
            {
                FeedbackManager.Instance?.PlayAudioClip(_completionAudioClip);
            }

            // Destroy icon
            if (_destroyOnComplete && icon != null)
            {
                Destroy(icon);
            }
        }

        private Vector3 GetPosition(PositionSource sourceType, string elementId, Vector3 customPos, FTUEContext context)
        {
            switch (sourceType)
            {
                case PositionSource.ElementById:
                    GameObject element = context.GetCachedUIElement(elementId);
                    if (element == null)
                    {
                        element = context.Manager.Utilities.FindElementById(elementId);
                    }
                    return element != null ? element.transform.position : Vector3.zero;

                case PositionSource.CustomWorldPosition:
                    return customPos;

                case PositionSource.CustomScreenPosition:
                    return Camera.main != null ? Camera.main.ScreenToWorldPoint(customPos) : customPos;

                case PositionSource.MousePosition:
                    return Camera.main != null ? Camera.main.ScreenToWorldPoint(UnityEngine.Input.mousePosition) : UnityEngine.Input.mousePosition;

                case PositionSource.CameraCenter:
                    return Camera.main != null ? Camera.main.transform.position : Vector3.zero;

                default:
                    return Vector3.zero;
            }
        }

        private Transform FindCanvasTransform()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            return canvas != null ? canvas.transform : null;
        }

        public override UniTask Cleanup(FTUEContext context)
        {
            // Kill all active sequences
            foreach (var sequence in _activeSequences)
            {
                sequence?.Kill();
            }
            _activeSequences.Clear();

            // Destroy all spawned icons
            foreach (var icon in _spawnedIcons)
            {
                if (icon != null)
                {
                    Destroy(icon);
                }
            }
            _spawnedIcons.Clear();

            return UniTask.CompletedTask;
        }

        #region Editor Helpers
        [NaughtyAttributes.Button("Test Animation")]
        private void TestAnimation()
        {
            if (Application.isPlaying)
            {
                Debug.Log("Testing trail animation...");
                // Could implement a test here
            }
        }

        [NaughtyAttributes.Button("Quick Setup: Coin Trail")]
        private void SetupCoinTrail()
        {
            _duration = 1f;
            _easeType = Ease.OutQuad;
            _movementType = MovementType.Arc;
            _arcHeight = 100f;
            _animateScale = true;
            _startScale = Vector3.one * 0.5f;
            _endScale = Vector3.one * 1.2f;
            _punchScaleOnEnd = true;
            _destroyOnComplete = true;
        }

        [NaughtyAttributes.Button("Quick Setup: Multiple Icons")]
        private void SetupMultipleIcons()
        {
            _spawnMultiple = true;
            _iconCount = 5;
            _spawnInterval = 0.1f;
            _enableTrail = true;
            _trailCount = 3;
            _randomOffset = Vector2.one * 20f;
        }
        #endregion
        #endregion
    }
}