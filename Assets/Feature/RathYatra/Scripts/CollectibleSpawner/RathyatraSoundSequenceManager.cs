using System.Collections;
using Nukebox.Games.CustomYieldInstructions;
using UnityEngine;
using Utils.ServiceLocator;

public class RathyatraSoundSequenceManager : MonoBehaviour
{
    [Header("Rath Sound Players")]
    [SerializeField] private ProximitySoundPlayer rathStartPlayer;
    [SerializeField] private ProximitySoundPlayer rathLoopPlayer;
    [SerializeField] private ProximitySoundPlayer rathEndPlayer;

    [Header("Settings")]
    [SerializeField] private float startToLoopDelay = 0.1f; // Small delay between start and loop if needed

    private bool isRathSequenceActive = false;
    private bool isLoopPlaying = false;
    private Coroutine loopStartCoroutine;
    private FeedbackManager feedbackManager;


    // Public properties for checking state
    public bool IsRathSequenceActive => isRathSequenceActive;
    public bool IsLoopPlaying => isLoopPlaying;

    private void Awake()
    {
        feedbackManager = ServiceLocator.GetService<FeedbackManager>();

        // Ensure all sound players have dontPlayOnStart set to true
        ValidateSoundPlayers();
    }

    private void ValidateSoundPlayers()
    {
        if (rathStartPlayer == null || rathLoopPlayer == null || rathEndPlayer == null)
        {
            Debug.LogError("RathSoundSequenceManager: Missing ProximitySoundPlayer references!", this);
        }
    }

    /// <summary>
    /// Call this method from animation events to start the rath sequence
    /// </summary>
    public void StartRathSequence()
    {
        if (isRathSequenceActive)
        {
            Debug.LogWarning("Rath sequence is already active!");
            return;
        }

        isRathSequenceActive = true;
        isLoopPlaying = false;

        // Stop any existing loop coroutine
        if (loopStartCoroutine != null)
        {
            StopCoroutine(loopStartCoroutine);
        }

        // Start the rath start sound
        if (rathStartPlayer != null)
        {
            rathStartPlayer.StartProximitySound();

            // Start coroutine to begin loop after start sound duration
            loopStartCoroutine = StartCoroutine(WaitForStartToFinishThenLoop());
        }
    }

    /// <summary>
    /// Call this method from animation events to end the rath sequence
    /// </summary>
    public void EndRathSequence()
    {
        if (!isRathSequenceActive)
        {
            Debug.LogWarning("No rath sequence is currently active!");
            return;
        }

        // Stop the loop coroutine if it's running
        if (loopStartCoroutine != null)
        {
            StopCoroutine(loopStartCoroutine);
            loopStartCoroutine = null;
        }

        // Stop the loop sound if it's playing
        if (isLoopPlaying)
        {
            StopLoopSound();
        }

        // Play the end sound
        if (rathEndPlayer != null)
        {
            rathEndPlayer.StartProximitySound();
        }

        isRathSequenceActive = false;
        isLoopPlaying = false;
    }

    /// <summary>
    /// Force stop the entire rath sequence without playing the end sound
    /// </summary>
    public void ForceStopRathSequence()
    {
        if (loopStartCoroutine != null)
        {
            StopCoroutine(loopStartCoroutine);
            loopStartCoroutine = null;
        }

        if (isLoopPlaying)
        {
            StopLoopSound();
        }

        isRathSequenceActive = false;
        isLoopPlaying = false;
    }

    private IEnumerator WaitForStartToFinishThenLoop()
    {
        // Get the audio clip duration from the FeedbackManager or estimate
        float startSoundDuration = GetAudioClipDuration(rathStartPlayer.AudioClipName);

        if (startSoundDuration > 0)
        {
            yield return YieldInstructionPool.WaitForSecondsPooled(startSoundDuration + startToLoopDelay);
        }
        else
        {
            // Fallback: wait a default duration if we can't get the clip length
            yield return YieldInstructionPool.WaitForSecondsPooled(2.0f + startToLoopDelay);
        }

        // Start the loop if the sequence is still active
        if (isRathSequenceActive && !isLoopPlaying)
        {
            StartLoopSound();
        }
    }

    private void StartLoopSound()
    {
        if (rathLoopPlayer != null && !isLoopPlaying)
        {
            rathLoopPlayer.StartProximitySound();
            isLoopPlaying = true;
        }
    }

    private void StopLoopSound()
    {
        if (rathLoopPlayer != null && isLoopPlaying)
        {
            rathLoopPlayer.StopAndRemoveSpatialSound();
            isLoopPlaying = false;
        }
    }

    private float GetAudioClipDuration(string clipName)
    {
        feedbackManager ??= ServiceLocator.GetService<FeedbackManager>();
        return feedbackManager != null ? feedbackManager.GetSfxAudioClip(clipName).length : 0;
    }

    private void OnDisable()
    {
        ForceStopRathSequence();
    }
}
