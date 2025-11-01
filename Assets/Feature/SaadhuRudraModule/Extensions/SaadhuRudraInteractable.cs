using DG.Tweening;
using Nukebox.Games.Analytics.Core;
using Nukebox.Games.Core;
using Nukebox.Games.CustomYieldInstructions;
using Nukebox.Games.Feature.SaadhuRudraModule.Data;
using Nukebox.Games.GameSaveSystem.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using Utils.ServiceLocator;
using Utils.Signals;

public class SaadhuRudraInteractable : MonoBehaviour {
    [Header("Visual Components")]
    [SerializeField] private SpriteRenderer saadhuSprite;
    [SerializeField] private GameObject holyAura;
    [SerializeField] private ParticleSystem glowEffect;
    [SerializeField] private Animator saadhuAnimator;

    [Header("Interaction Settings")]
    [SerializeField] private float hoverScaleAmount = 1.1f;
    [SerializeField] private float hoverDuration = 0.2f;
    [SerializeField] private AudioClip interactionSFX;

    [Header("Unlock Requirements")]
    [SerializeField] private int unlockDivinityLevel = 1;

    private Vector3 originalScale;
    private ISignalManager signalManager;
    private AudioSource audioSource;
    private bool isUnlocked = false;
    private bool isInteractable = true;

    // Touch/Drag detection
    private Vector3 mouseDownPosition;
    private bool isMouseDown = false;
    private float dragThreshold = 50f; // Pixels - adjust as needed

    private void Awake() {
        Initialize();
    }

    private void Start() {
        CheckUnlockStatus();
        SetupInitialState();
    }

    private void Initialize() {
        signalManager = ServiceLocator.GetService<ISignalManager>();
        audioSource = GetComponent<AudioSource>();
        originalScale = transform.localScale;

        SetupSignalListeners();
    }

    private void SetupSignalListeners() {
        signalManager?.AddListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
    }

    private void OnDestroy() {
        signalManager?.RemoveListener<OnDivinityLevelIncreased>(OnDivinityLevelChanged);
    }

    private void CheckUnlockStatus() {
        var gameData = SaveSystemHelper.GameData.Data;
        isUnlocked = gameData.divinityLevel >= unlockDivinityLevel;
    }

    private void SetupInitialState() {
        if (isUnlocked) {
            ShowSaadhuRudra();
        } else {
            HideSaadhuRudra();
        }
    }

    private void ShowSaadhuRudra() {
        gameObject.SetActive(true);
        saadhuSprite.color = Color.white;
        holyAura?.SetActive(true);

        if (glowEffect != null && !glowEffect.isPlaying)
            glowEffect.Play();

        isInteractable = true;

        // Play appear animation
        transform.localScale = Vector3.zero;
        transform.DOScale(originalScale, 0.5f).SetEase(Ease.OutBack);

        // Start meditation animation
        if (saadhuAnimator != null)
            saadhuAnimator.SetBool("IsMeditating", true);
    }

    private void HideSaadhuRudra() {
        saadhuSprite.color = new Color(1f, 1f, 1f, 0.3f); // Semi-transparent
        holyAura?.SetActive(false);

        if (glowEffect != null && glowEffect.isPlaying)
            glowEffect.Stop();

        isInteractable = false;

        if (saadhuAnimator != null)
            saadhuAnimator.SetBool("IsMeditating", false);
    }

    private void OnDivinityLevelChanged(OnDivinityLevelIncreased signal) {
        CheckUnlockStatus();

        if (isUnlocked) {
            ShowSaadhuRudra();
        }
    }

    private void OnMouseDown() {
        if (!isInteractable || !isUnlocked)
            return;

        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
            return;

        // Record initial touch/mouse position
        mouseDownPosition = Input.mousePosition;
        isMouseDown = true;
    }

    //private void OnMouseUpAsButton()
    //{
    //    if (!isInteractable || !isUnlocked)
    //        return;

    //    if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current))
    //        return;

    //    HandleInteraction();
    //}

    private void OnMouseUp() {
        if (!isInteractable || !isUnlocked || !isMouseDown)
            return;

        if (EventSystemExtension.IsPointerOverUIObject(EventSystem.current)) {
            isMouseDown = false;
            return;
        }

        // Calculate distance moved
        Vector3 currentPosition = Input.mousePosition;
        float dragDistance = Vector3.Distance(mouseDownPosition, currentPosition);

        // Only interact if movement is below threshold (tap, not drag)
        if (dragDistance < dragThreshold) {
            HandleInteraction();
        }

        isMouseDown = false;
    }

    private void OnMouseEnter() {
        if (!isInteractable || !isUnlocked)
            return;

        // Hover effect
        // transform.DOScale(originalScale * hoverScaleAmount, hoverDuration).SetEase(Ease.OutQuart);

        // Enhance glow effect
        if (holyAura != null) {
            // holyAura.transform.DOScale(1.2f, hoverDuration);
        }
    }

    private void OnMouseExit() {
        if (!isInteractable || !isUnlocked)
            return;

        // Return to normal
        //  transform.DOScale(originalScale, hoverDuration).SetEase(Ease.OutQuart);

        // Reset glow effect
        if (holyAura != null) {
            //  holyAura.transform.DOScale(1f, hoverDuration);
        }
    }

    private void HandleInteraction() {
        var ftueManager = ServiceLocator.GetService<FTUEManager>() ?? FindFirstObjectByType<FTUEManager>();

        if (!ftueManager.IsSequenceCompleted("sequence3"))
            return;

        // Play interaction sound
        if (interactionSFX != null) {
            FeedbackManager.Instance.PlayUISound(interactionSFX, true);
        }

        // Play interaction animation
        if (saadhuAnimator != null) {
            saadhuAnimator.SetTrigger("OnInteracted");
        }

        // Open Saadhu Rudra popup
        var signal = new OpenSaadhuRudraPopupSignal();
        signalManager?.SendSignal(signal);

        // Analytics
        AnalyticsManager.Instance?.LogEvent(AnalyticsEventNames.UiButtonClick, AnalyticsProviders.Firebase,
            new AnalyticsParameter("interaction_type", "saadhu_rudra"),
            new AnalyticsParameter("divinity_level", SaveSystemHelper.GameData.Data.divinityLevel));
    }

    // Public methods for external control
    public void SetInteractable(bool interactable) {
        isInteractable = interactable;
    }

    public void PlayMiracleActivationEffect(MiracleType miracleType) {
        // Play special effect when a miracle is activated
        if (saadhuAnimator != null) {
            saadhuAnimator.SetTrigger("MiracleActivated");
        }

        // Enhanced glow effect based on miracle type
        StartCoroutine(PlayMiracleGlow(miracleType));
    }

    private System.Collections.IEnumerator PlayMiracleGlow(MiracleType miracleType) {
        if (holyAura == null) yield break;

        Color glowColor = GetMiracleColor(miracleType);
        SpriteRenderer auraRenderer = holyAura.GetComponent<SpriteRenderer>();

        if (auraRenderer != null) {
            Color originalColor = auraRenderer.color;

            // Pulse effect with miracle color
            auraRenderer.DOColor(glowColor, 0.3f).SetLoops(6, LoopType.Yoyo).OnComplete(() => {
                auraRenderer.color = originalColor;
            });
        }

        yield return YieldInstructionPool.WaitForSecondsPooled(2f);
    }

    private Color GetMiracleColor(MiracleType miracleType) {
        return miracleType switch {
            MiracleType.RudraAarti => new Color(1f, 0.5f, 0f),      // Orange for Punya
            MiracleType.BhaktAakarshan => Color.yellow,     // Yellow for Devotees
            MiracleType.SevaShakti => Color.red,          // Red for Service
            _ => Color.white
        };
    }

    // Debug methods
    [ContextMenu("Test Unlock")]
    private void TestUnlock() {
        isUnlocked = true;
        ShowSaadhuRudra();
    }

    [ContextMenu("Test Lock")]
    private void TestLock() {
        isUnlocked = false;
        HideSaadhuRudra();
    }

    [ContextMenu("Test Interaction")]
    private void TestInteraction() {
        HandleInteraction();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected() {
        // Show interaction area in editor
        Gizmos.color = isUnlocked ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 1f);

        // Show unlock status
        if (!isUnlocked) {
            Gizmos.color = Color.yellow;
            Gizmos.DrawIcon(transform.position + Vector3.up * 2f, "console.warnicon", true);
        }
    }
#endif
}
