using gamedev.AudioManager;
using Nukebox.Games.CustomYieldInstructions;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager
{
    private AudioSettings audioSettings;
    private HashSet<AudioSource> activeAudioSources = new HashSet<AudioSource>();

    private Dictionary<string, IAudioService> sfxPlayers = new Dictionary<string, IAudioService>();
    private IAudioService aarthiPlayer;
    private IAudioService musicPlayer;
    private IAudioService uiSoundPlayer;
    private IAudioService transitionMusicPlayer;
    private IAudioService transitionAarthiPlayer; // Added for Aarthi crossfading
    private IAudioService voiceoverPlayer;

    // Object Pooling for AudioSources
    private Queue<AudioSource> audioSourcePool = new Queue<AudioSource>();
    private int poolSize = 10;
    private HashSet<string> _currentlyPlayingClips = new();

    // Sound variation mapping
    private Dictionary<string, SoundVariation> variationMap = new Dictionary<string, SoundVariation>();

    // Priority system
    private List<KeyValuePair<AudioSource, AudioPriority>> activeSources = new List<KeyValuePair<AudioSource, AudioPriority>>();

    // Store original volumes for proper fade restoration
    private Dictionary<IAudioService, float> originalVolumes = new Dictionary<IAudioService, float>();

    public AudioManager()
    {

    }

    public AudioManager(AudioSettings inAudioSettings)
    {
        audioSettings = inAudioSettings;
        aarthiPlayer = CreateAudioService("Aarthi", true);
        musicPlayer = CreateAudioService("MusicPlayer", true);
        uiSoundPlayer = CreateAudioService("UISoundPlayer", false);
        transitionMusicPlayer = CreateAudioService("TransitionMusicPlayer", true);
        transitionAarthiPlayer = CreateAudioService("TransitionAarthiPlayer", true); // Added for Aarthi crossfading
        voiceoverPlayer = CreateAudioService("VoiceoverPlayer");

        if (audioSettings.sfxClips.Length > 0)
        {
            foreach (AudioClip clip in audioSettings.sfxClips)
            {
                if (!sfxPlayers.ContainsKey(clip.name))
                    sfxPlayers[clip.name] = CreateAudioService(clip.name, false);
            }
        }

        // Initialize sound variations
        foreach (var variation in audioSettings.soundVariations)
        {
            variationMap[variation.baseClipName] = variation;
        }

        InitializeAudioPool();
        ApplyVolumeSettings();
    }

    private void InitializeAudioPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = new GameObject($"PooledAudioSource_{i}");
            obj.transform.SetParent(audioSettings.audioHolder);
            AudioSource audioSource = obj.AddComponent<AudioSource>();
            audioSource.outputAudioMixerGroup = audioSettings.sfxMixerGroup;
            obj.SetActive(false);
            audioSourcePool.Enqueue(audioSource);
        }
    }

    private IAudioService CreateAudioService(string name, bool loop = false, bool spatial = false)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(audioSettings.audioHolder);
        AudioSource audioSource = obj.AddComponent<AudioSource>();
        audioSource.loop = loop;

        if (spatial && audioSettings.enableSpatialAudio)
        {
            audioSource.spatialBlend = audioSettings.spatialBlend;
            audioSource.minDistance = audioSettings.minDistance;
            audioSource.maxDistance = audioSettings.maxDistance;
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        // Assign audio mixer group if available
        if (audioSettings.audioMixer != null)
        {
            if (name.Contains("Music"))
                audioSource.outputAudioMixerGroup = audioSettings.musicMixerGroup;
            else if (name.Contains("UI"))
                audioSource.outputAudioMixerGroup = audioSettings.uiMixerGroup;
            else if (name.Contains("Aarthi"))
                audioSource.outputAudioMixerGroup = audioSettings.aarthiMixerGroup;
            else
                audioSource.outputAudioMixerGroup = audioSettings.sfxMixerGroup;
        }

        return new AudioSourceWrapper(audioSource);
    }

    private AudioSource GetPooledAudioSource()
    {
        if (audioSourcePool.Count > 0)
        {
            AudioSource source = audioSourcePool.Dequeue();
            source.gameObject.SetActive(true);
            source.playOnAwake = false;
            return source;
        }
        else
        {
            // Expand the pool if needed
            GameObject obj = new GameObject($"PooledAudioSource_Extra");
            obj.transform.SetParent(audioSettings.audioHolder);
            AudioSource source = obj.AddComponent<AudioSource>();

            // Assign to SFX mixer group by default
            if (audioSettings.audioMixer != null && audioSettings.sfxMixerGroup != null)
                source.outputAudioMixerGroup = audioSettings.sfxMixerGroup;

            source.playOnAwake = false;
            return source;
        }
    }

    private void ReturnToPool(AudioSource source)
    {
        source.Stop();
        source.clip = null;
        source.pitch = 1.0f; // Reset pitch
        source.spatialBlend = 0f; // Reset to 2D
        source.gameObject.SetActive(false);
        audioSourcePool.Enqueue(source);
    }

    public void StopAndRemoveSpatialSound(AudioSource audioSource)
    {
        ReturnToPool(audioSource);
        var idx = activeSources.FindIndex(x => x.Key == audioSource);
        if (idx > 0)
            activeSources.RemoveAt(idx);
    }

    #region UI Sound Methods
    public void PlayUIButtonSound(bool isCloseButton)
    {
        PlayUISound(isCloseButton ? audioSettings.uiClose : audioSettings.uiOpen);
    }

    public void PlayUISound(AudioClip clip, bool waitIfPlaying = false)
    {
        if (clip == null)
        {
            LogWarning("Attempted to play null UI sound clip");
            return;
        }

        if (waitIfPlaying)
        {
            foreach (var src in activeAudioSources)
            {
                if (src.isPlaying && src.clip == clip)
                {
                    // Same clip already playing, skip
                    return;
                }
            }
        }

        AudioSource source = GetPooledAudioSource();
        activeAudioSources.Add(source);

        // Set UI mixer group if available
        if (audioSettings.audioMixer != null && audioSettings.uiMixerGroup != null)
            source.outputAudioMixerGroup = audioSettings.uiMixerGroup;

        source.volume = audioSettings.uiSoundVolume;
        source.PlayOneShot(clip);
        FeedbackManager.Instance.StartCoroutine(ReturnToPoolAfterPlayback(source));
    }
    #endregion

    #region SFX Methods
    public void PlayAudioClip(string audioClipName, AudioPriority priority = AudioPriority.Medium)
    {
        // First try to find in regular SFX clips
        AudioClip clip = System.Array.Find(audioSettings.sfxClips, x => x.name == audioClipName);

        // If not found, look in categories
        if (clip == null)
        {
            foreach (var category in audioSettings.categories)
            {
                clip = System.Array.Find(category.clips, x => x.name == audioClipName);
                if (clip != null) break;
            }
        }

        if (clip == null)
        {
            LogWarning($"Sound effect '{audioClipName}' not found!");
            return;
        }

        // Check if we need to stop a lower priority sound
        if (activeSources.Count >= audioSettings.maxConcurrentSounds)
        {
            // Find lowest priority sound to replace
            KeyValuePair<AudioSource, AudioPriority> lowest = activeSources[0];
            int lowestIndex = 0;

            for (int i = 1; i < activeSources.Count; i++)
            {
                if (activeSources[i].Value < lowest.Value)
                {
                    lowest = activeSources[i];
                    lowestIndex = i;
                }
            }

            // If we found a lower priority sound, stop it
            if (lowest.Value < priority)
            {
                LogInfo($"Stopping lower priority sound to play '{audioClipName}'");
                ReturnToPool(lowest.Key);
                activeSources.RemoveAt(lowestIndex);
            }
            else
            {
                // Can't play this sound, no lower priority sounds to replace
                LogInfo($"Cannot play '{audioClipName}': maximum concurrent sounds reached with higher priorities");
                return;
            }
        }

        AudioSource sfxPlayer = GetPooledAudioSource();
        sfxPlayer.clip = clip;
        sfxPlayer.volume = audioSettings.sfxVolume;
        sfxPlayer.Play();

        activeSources.Add(new KeyValuePair<AudioSource, AudioPriority>(sfxPlayer, priority));
        FeedbackManager.Instance.StartCoroutine(RemoveFromActiveAfterPlayback(sfxPlayer));
    }

    private IEnumerator RemoveFromActiveAfterPlayback(AudioSource source)
    {
        yield return new WaitUntil(() => !source.isPlaying);

        // Remove from active sources
        for (int i = 0; i < activeSources.Count; i++)
        {
            if (activeSources[i].Key == source)
            {
                activeSources.RemoveAt(i);
                break;
            }
        }

        ReturnToPool(source);
    }

    public AudioClip GetSfxAudioClip(string clipName)
    {
        return System.Array.Find(audioSettings.sfxClips, x => x.name == clipName);
    }

    public void PlayAudioClipAtOneShot(string clipName)
    {
        AudioClip clip = System.Array.Find(audioSettings.sfxClips, x => x.name == clipName);
        if (!sfxPlayers.ContainsKey(clipName))
        {
            // Try to find in categories
            foreach (var category in audioSettings.categories)
            {
                clip = System.Array.Find(category.clips, x => x.name == clipName);
                if (clip != null) break;
            }

            if (clip == null)
            {
                LogWarning($"Sound effect '{clipName}' not found!");
                return;
            }
        }

        if (_currentlyPlayingClips.Contains(clipName))
        {
            // Already playing this clip, skip to prevent spam
            LogInfo($"Skipping '{clipName}' as it's already playing");
            return;
        }

        _currentlyPlayingClips.Add(clipName);

        AudioSource source = GetPooledAudioSource();
        source.volume = audioSettings.sfxVolume;

        // Use the `PlayOneShot` method from AudioSourceWrapper
        (sfxPlayers[clipName] as AudioSourceWrapper)?.PlayOneShot(clip);
        FeedbackManager.Instance.StartCoroutine(RemoveAfterPlayback(clipName, clip.length));
        FeedbackManager.Instance.StartCoroutine(ReturnToPoolAfterPlayback(source));
    }

    public void PlayRandomVariation(string baseClipName, AudioPriority priority = AudioPriority.Medium)
    {
        if (!variationMap.ContainsKey(baseClipName))
        {
            LogInfo($"No variations found for '{baseClipName}', falling back to regular clip");
            PlayAudioClip(baseClipName, priority); // Fall back to normal clip
            return;
        }

        SoundVariation variation = variationMap[baseClipName];
        if (variation.variations.Length == 0)
        {
            LogWarning($"Variation '{baseClipName}' has no clips");
            return;
        }

        int index = UnityEngine.Random.Range(0, variation.variations.Length);
        AudioClip clip = variation.variations[index];

        // Check priority system similar to PlayAudioClip
        if (activeSources.Count >= audioSettings.maxConcurrentSounds)
        {
            // Similar priority check as in PlayAudioClip
            KeyValuePair<AudioSource, AudioPriority> lowest = activeSources[0];
            int lowestIndex = 0;

            for (int i = 1; i < activeSources.Count; i++)
            {
                if (activeSources[i].Value < lowest.Value)
                {
                    lowest = activeSources[i];
                    lowestIndex = i;
                }
            }

            if (lowest.Value < priority)
            {
                ReturnToPool(lowest.Key);
                activeSources.RemoveAt(lowestIndex);
            }
            else
            {
                return; // Cannot play this sound
            }
        }

        AudioSource source = GetPooledAudioSource();
        source.pitch = UnityEngine.Random.Range(variation.minPitch, variation.maxPitch);
        source.clip = clip;
        source.volume = audioSettings.sfxVolume;
        source.Play();

        activeSources.Add(new KeyValuePair<AudioSource, AudioPriority>(source, priority));
        FeedbackManager.Instance.StartCoroutine(RemoveFromActiveAfterPlayback(source));
    }

    public AudioSource SetupSpacialSoundSettings(string clipName, Vector3 position, Sound3DSettingConfig sound3DSettingConfig, GameObject attachTo = null, bool shouldAudioLoop = false, AudioPriority priority = AudioPriority.Medium, bool shouldPlayAudiopostSetup = false)
    {
        if (!audioSettings.enableSpatialAudio)
        {
            LogInfo("Spatial audio is disabled. Playing regular audio instead.");
            PlayAudioClip(clipName, priority);
            return null;
        }
        AudioClip clip = System.Array.Find(audioSettings.sfxClips, x => x.name == clipName);
        // Try to find in categories if not found
        if (clip == null)
        {
            foreach (var category in audioSettings.categories)
            {
                clip = System.Array.Find(category.clips, x => x.name == clipName);
                if (clip != null) break;
            }
        }
        if (clip == null)
        {
            LogWarning($"Sound effect '{clipName}' not found!");
            return null;
        }
        // Priority check similar to PlayAudioClip
        if (activeSources.Count >= audioSettings.maxConcurrentSounds)
        {
            // Similar priority check code as in PlayAudioClip...
            KeyValuePair<AudioSource, AudioPriority> lowest = activeSources[0];
            int lowestIndex = 0;
            for (int i = 1; i < activeSources.Count; i++)
            {
                if (activeSources[i].Value < lowest.Value)
                {
                    lowest = activeSources[i];
                    lowestIndex = i;
                }
            }
            if (lowest.Value < priority)
            {
                ReturnToPool(lowest.Key);
                activeSources.RemoveAt(lowestIndex);
            }
            else
            {
                return null; // Cannot play
            }
        }
        AudioSource source = GetPooledAudioSource();
        source.spatialBlend = audioSettings.spatialBlend;
        //3D Settings
        source.dopplerLevel = sound3DSettingConfig?.DopplerLevel ?? audioSettings.dopplerLevel;
        source.spread = sound3DSettingConfig?.Spread ?? audioSettings.spread;
        source.minDistance = sound3DSettingConfig?.MinDistance ?? audioSettings.minDistance;
        source.maxDistance = sound3DSettingConfig?.MaxDistance ?? audioSettings.maxDistance;
        source.rolloffMode = sound3DSettingConfig?.RolloffMode ?? AudioRolloffMode.Logarithmic;

        //Basic Music Settings
        if (attachTo != null)
        {
            // Attach the audio source to the GameObject
            source.transform.SetParent(attachTo.transform, false);
            source.transform.localPosition = Vector3.zero; // Position relative to parent
        }
        else
        {
            // Use the provided position for a non-attached audio source
            source.transform.position = position;
        }

        source.clip = clip;
        source.loop = shouldAudioLoop;
        source.volume = audioSettings.sfxVolume;
        source.outputAudioMixerGroup = audioSettings.proximityMixerGroup;
        activeSources.Add(new KeyValuePair<AudioSource, AudioPriority>(source, priority));
        //FeedbackManager.Instance.StartCoroutine(RemoveFromActiveAfterPlayback(source));

        if (shouldPlayAudiopostSetup)
            PlaySpacialMusic(source);

        return source;
    }

    public void PlaySpacialMusic(AudioSource source)
    {
        source.outputAudioMixerGroup = audioSettings.proximityMixerGroup;
        source.Play();
    }
    #endregion

    #region Fade Methods - Improved Implementation

    /// <summary>
    /// Fade in music player
    /// </summary>
    public void FadeInMusic(float duration = 1.0f)
    {
        FadeAudioService(musicPlayer, 0f, audioSettings.musicVolume, duration);
    }

    /// <summary>
    /// Fade out music player
    /// </summary>
    public void FadeOutMusic(float duration = 1.0f, bool stopAfter = false)
    {
        FadeAudioService(musicPlayer, musicPlayer.Volume, 0f, duration, stopAfter);
    }

    /// <summary>
    /// Fade in Aarthi player
    /// </summary>
    public void FadeInAarthi(float duration = 1.0f)
    {
        FadeAudioService(aarthiPlayer, 0f, audioSettings.aarthiVolume, duration);
    }

    /// <summary>
    /// Fade out Aarthi player
    /// </summary>
    public void FadeOutAarthi(float duration = 1.0f, bool stopAfter = false)
    {
        FadeAudioService(aarthiPlayer, aarthiPlayer.Volume, 0f, duration, stopAfter);
    }

    /// <summary>
    /// Fade in SFX by clip name
    /// </summary>
    public void FadeInSFX(string clipName, float duration = 1.0f)
    {
        if (!sfxPlayers.ContainsKey(clipName))
        {
            LogWarning($"SFX player for '{clipName}' not found");
            return;
        }

        IAudioService sfxPlayer = sfxPlayers[clipName];
        FadeAudioService(sfxPlayer, 0f, audioSettings.sfxVolume, duration);
    }

    /// <summary>
    /// Fade out SFX by clip name
    /// </summary>
    public void FadeOutSFX(string clipName, float duration = 1.0f, bool stopAfter = false)
    {
        if (!sfxPlayers.ContainsKey(clipName))
        {
            LogWarning($"SFX player for '{clipName}' not found");
            return;
        }

        IAudioService sfxPlayer = sfxPlayers[clipName];
        FadeAudioService(sfxPlayer, sfxPlayer.Volume, 0f, duration, stopAfter);
    }

    /// <summary>
    /// Universal fade method for any audio service
    /// </summary>
    private void FadeAudioService(IAudioService audioService, float startVolume, float endVolume, float duration, bool stopAfter = false)
    {
        if (audioService == null)
        {
            LogWarning("Cannot fade null audio service");
            return;
        }

        // Store original volume for potential restoration
        if (!originalVolumes.ContainsKey(audioService))
        {
            originalVolumes[audioService] = audioService.Volume;
        }

        // Start the fade coroutine
        FeedbackManager.Instance.StartCoroutine(FadeCoroutine(audioService, startVolume, endVolume, duration, stopAfter));
    }

    /// <summary>
    /// Improved fade coroutine with better error handling
    /// </summary>
    private IEnumerator FadeCoroutine(IAudioService audioService, float startVolume, float endVolume, float duration, bool stopAfter = false)
    {
        if (audioService == null || duration <= 0f)
        {
            yield break;
        }

        // Set initial volume
        audioService.SetVolume(startVolume);

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;

            // Use smooth step for more natural feeling fade
            progress = Mathf.SmoothStep(0f, 1f, progress);

            float currentVolume = Mathf.Lerp(startVolume, endVolume, progress);
            audioService.SetVolume(currentVolume);

            yield return null;
        }

        // Ensure final volume is set exactly
        audioService.SetVolume(endVolume);

        if (stopAfter)
        {
            audioService.Stop();
            // Remove from original volumes since it's stopped
            originalVolumes.Remove(audioService);
        }
    }

    /// <summary>
    /// Restore original volume for an audio service
    /// </summary>
    public void RestoreOriginalVolume(IAudioService audioService)
    {
        if (audioService != null && originalVolumes.ContainsKey(audioService))
        {
            audioService.SetVolume(originalVolumes[audioService]);
            originalVolumes.Remove(audioService);
        }
    }

    // Legacy fade methods for backward compatibility
    public void FadeIn(string clipName, float duration = 1.0f)
    {
        FadeInSFX(clipName, duration);
    }

    public void FadeOut(string clipName, float duration = 1.0f)
    {
        FadeOutSFX(clipName, duration, true);
    }

    #endregion

    private IEnumerator RemoveAfterPlayback(string clipName, float duration)
    {
        yield return YieldInstructionPool.WaitForSecondsPooled(duration);
        _currentlyPlayingClips.Remove(clipName);
    }

    private IEnumerator ReturnToPoolAfterPlayback(AudioSource source)
    {
        yield return new WaitUntil(() => !source.isPlaying);
        ReturnToPool(source);
    }

    #region Music Methods

    public void AssignAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            LogWarning("Attempted to play null music clip");
            return;
        }

        if ((musicPlayer as AudioSourceWrapper)?.CurrentClip == clip)
        {
            LogInfo("Music clip is already playing");
            return;
        }

        var audioSource = musicPlayer.GetAudioSource();
        if (audioSource != null)
            audioSource.clip = clip;
        else
            Debug.LogError("[Audio] not able to retrieve audio source");
    }

    private float lastMusicCallTime = 0f;
    private float musicCallCooldown = 0.3f; // Prevent calls within 300ms
    private Coroutine currentCrossfadeCoroutine;

    public void PlayMusic(AudioClip clip, bool fadeIn = false, float fadeDuration = 1.0f)
    {
        if (clip == null)
        {
            LogWarning("Attempted to play null music clip");
            return;
        }

        // QUICK FIX 1: Cooldown to prevent rapid calls
        float currentTime = Time.time;
        if (currentTime - lastMusicCallTime < musicCallCooldown)
        {
            LogInfo($"Music call blocked - too soon ({currentTime - lastMusicCallTime:F2}s)");
            return;
        }
        lastMusicCallTime = currentTime;

        // QUICK FIX 2: Check if same clip is already playing
        if ((musicPlayer as AudioSourceWrapper)?.CurrentClip == clip &&
            musicPlayer.IsPlaying &&
            currentCrossfadeCoroutine == null)
        {
            LogInfo($"Music clip '{clip.name}' already playing, ignoring request");
            return;
        }

        // QUICK FIX 3: Stop any ongoing crossfade before starting new one
        if (currentCrossfadeCoroutine != null)
        {
            FeedbackManager.Instance.StopCoroutine(currentCrossfadeCoroutine);
            currentCrossfadeCoroutine = null;
            LogInfo("Stopped ongoing crossfade for new music request");
        }

        if (fadeIn)
        {
            // Simple fade-in: stop current, assign new clip, start with fade
            musicPlayer.Stop();

            var audioSource = musicPlayer.GetAudioSource();
            if (audioSource != null)
            {
                audioSource.clip = clip;
            }

            musicPlayer.Play(clip);
            FadeInMusic(fadeDuration);
        }
        else
        {
            // Use crossfade but track the coroutine
            LogInfo($"Crossfading to music: {clip.name}");
            currentCrossfadeCoroutine = FeedbackManager.Instance.StartCoroutine(CrossfadeMusic(clip, audioSettings.crossfadeDuration));
        }
    }

    // Legacy method for backward compatibility
    public void PlayMusic(AudioClip clip)
    {
        PlayMusic(clip, false, 1.0f);
    }

    private IEnumerator CrossfadeMusic(AudioClip newClip, float duration)
    {
        // Use the existing transition player instead of creating a new one
        transitionMusicPlayer.Play(newClip);

        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            musicPlayer.SetVolume(Mathf.Lerp(audioSettings.musicVolume, 0f, time / duration));
            transitionMusicPlayer.SetVolume(Mathf.Lerp(0f, audioSettings.musicVolume, time / duration));
            yield return null;
        }

        musicPlayer.Stop();

        // Swap the references
        IAudioService temp = musicPlayer;
        musicPlayer = transitionMusicPlayer;
        transitionMusicPlayer = temp;

        // Reset the transition player for future use
        transitionMusicPlayer.Stop();
        transitionMusicPlayer.SetVolume(0);

        // QUICK FIX: Clear the crossfade reference when done
        currentCrossfadeCoroutine = null;
        LogInfo($"Crossfade to {newClip.name} completed");
    }
    #endregion

    #region Aarthi Player Methods

    public void AssignAarthiAudioClip(AudioClip clip)
    {
        if (clip == null)
        {
            LogWarning("Attempted to assign null Aarthi audio clip");
            return;
        }

        if ((aarthiPlayer as AudioSourceWrapper)?.CurrentClip == clip)
        {
            LogInfo("Aarthi audio clip is already assigned");
            return;
        }

        var audioSource = aarthiPlayer.GetAudioSource();
        if (audioSource != null)
            audioSource.clip = clip;
        else
            Debug.LogError("[Audio] not able to retrieve Aarthi audio source");
    }

    /// <summary>
    /// Enhanced PlayAarthi with optional fade-in
    /// </summary>
    public void PlayAarthi(AudioClip clip, bool fadeIn = false, float fadeDuration = 1.0f)
    {
        if (clip == null)
        {
            LogWarning("Attempted to play null Aarthi audio clip");
            return;
        }

        if ((aarthiPlayer as AudioSourceWrapper)?.CurrentClip == clip && aarthiPlayer.IsPlaying)
        {
            LogInfo("Aarthi audio clip is already playing");
            return;
        }

        if (fadeIn)
        {
            // Simple fade-in: stop current, assign new clip, start with fade
            aarthiPlayer.Stop();

            var audioSource = aarthiPlayer.GetAudioSource();
            if (audioSource != null)
            {
                audioSource.clip = clip;
            }

            aarthiPlayer.Play(clip);
            FadeInAarthi(fadeDuration);
        }
        else
        {
            // Use existing crossfade logic
            LogInfo($"Crossfading to Aarthi audio: {clip.name}");
            FeedbackManager.Instance.StartCoroutine(CrossfadeAarthi(clip, audioSettings.crossfadeDuration));
        }
    }

    // Legacy method for backward compatibility
    public void PlayAarthi(AudioClip clip)
    {
        PlayAarthi(clip, false, 1.0f);
    }

    private IEnumerator CrossfadeAarthi(AudioClip newClip, float duration)
    {
        // Use the existing transition player instead of creating a new one
        transitionAarthiPlayer.Play(newClip);

        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float aarthiVolume = audioSettings.aarthiVolume;
            aarthiPlayer.SetVolume(Mathf.Lerp(aarthiVolume, 0f, time / duration));
            transitionAarthiPlayer.SetVolume(Mathf.Lerp(0f, aarthiVolume, time / duration));
            yield return null;
        }

        aarthiPlayer.Stop();

        // Swap the references
        IAudioService temp = aarthiPlayer;
        aarthiPlayer = transitionAarthiPlayer;
        transitionAarthiPlayer = temp;

        // Reset the transition player for future use
        transitionAarthiPlayer.Stop();
        transitionAarthiPlayer.SetVolume(0);
    }

    /// <summary>
    /// Updated StopAarthi method with optional fade
    /// </summary>
    public void StopAarthi(float fadeDuration = 0f)
    {
        if (fadeDuration > 0f)
        {
            FadeOutAarthi(fadeDuration, true);
        }
        else
        {
            aarthiPlayer.Stop();
            originalVolumes.Remove(aarthiPlayer); // Clean up stored volume
        }
    }

    public void PauseAarthi()
    {
        aarthiPlayer.Pause();
    }

    public void ResumeAarthi()
    {
        if (aarthiPlayer.GetAudioSource().clip == null)
        {
            var clip = audioSettings.aarthiClips[Random.Range(0, audioSettings.aarthiClips.Length)];
            AssignAarthiAudioClip(clip);
        }
        if (aarthiPlayer.Volume == 0)
            FadeInAarthi();
        aarthiPlayer.Resume();
    }
    #endregion

    #region VoiceOver
    public void PlayVoiceover(AudioClip clip, GameObject attachTo = null)
    {
        if (clip == null)
        {
            LogWarning("Attempted to play null voiceover clip");
            return;
        }

        if (attachTo == null)
        {
            voiceoverPlayer.Stop(); // Stop any currently playing voiceover
            (voiceoverPlayer as AudioSourceWrapper).GetAudioSource().outputAudioMixerGroup = audioSettings.voiceoverMixerGroup;
            voiceoverPlayer.SetVolume(audioSettings.voiceoverVolume);
            voiceoverPlayer.Play(clip);
            return;
        }

        AudioSource source = attachTo.GetComponent<AudioSource>();
        if (source == null)
        {
            source = attachTo.AddComponent<AudioSource>();
        }

        // Configure the source
        source.clip = clip;
        source.volume = audioSettings.voiceoverVolume;
        if (audioSettings.audioMixer != null && audioSettings.voiceoverMixerGroup != null)
        {
            source.outputAudioMixerGroup = audioSettings.voiceoverMixerGroup;
        }

        source.Play();
    }

    public void StopVoiceover()
    {
        voiceoverPlayer.Stop();
    }
    #endregion

    #region Global Control Methods
    public void StopAll()
    {
        LogInfo("Stopping all audio");
        musicPlayer.Stop();
        aarthiPlayer.Stop(); // Added Aarthi player
        foreach (var player in sfxPlayers.Values)
            player.Stop();

        uiSoundPlayer.Stop();

        // Also clear any pooled active sources
        foreach (var sourcePair in activeSources)
        {
            ReturnToPool(sourcePair.Key);
        }
        activeSources.Clear();

        // Clear volume tracking
        originalVolumes.Clear();
    }

    public void PauseAll()
    {
        LogInfo("Pausing all audio");
        musicPlayer.Pause();
        aarthiPlayer.Pause(); // Added Aarthi player
        foreach (var player in sfxPlayers.Values)
            player.Pause();

        uiSoundPlayer.Pause();

        // Also pause any active pooled sources
        foreach (var sourcePair in activeSources)
        {
            sourcePair.Key.Pause();
        }
    }

    public void ResumeAll()
    {
        LogInfo("Resuming all audio");
        musicPlayer.Resume();
        aarthiPlayer.Resume(); // Added Aarthi player
        foreach (var player in sfxPlayers.Values)
            player.Resume();

        uiSoundPlayer.Resume();

        // Also resume any active pooled sources
        foreach (var sourcePair in activeSources)
        {
            sourcePair.Key.UnPause();
        }
    }

    // Enhanced Music Player Methods
    public void StopMusic(float fadeDuration = 0f)
    {
        if (fadeDuration > 0f)
        {
            FadeOutMusic(fadeDuration, true);
        }
        else
        {
            musicPlayer.Stop();
            originalVolumes.Remove(musicPlayer); // Clean up stored volume
        }
    }

    public void PauseMusic()
    {
        musicPlayer.Pause();
    }

    public void ResumeMusic()
    {
        if (musicPlayer.GetAudioSource().clip == null)
            AssignAudioClip(audioSettings.bgMusic);
        musicPlayer.Resume();
    }

    // SFX Players Methods
    public void StopSFX()
    {
        foreach (var player in sfxPlayers.Values)
            player.Stop();

        // Also stop any pooled active sources
        foreach (var sourcePair in activeSources)
        {
            ReturnToPool(sourcePair.Key);
        }
        activeSources.Clear();
    }

    public void PauseSFX()
    {
        foreach (var player in sfxPlayers.Values)
            player.Pause();

        // Also pause any active pooled sources
        foreach (var sourcePair in activeSources)
        {
            sourcePair.Key.Pause();
        }
    }

    public void ResumeSFX()
    {
        foreach (var player in sfxPlayers.Values)
            player.Resume();

        // Also resume any active pooled sources
        foreach (var sourcePair in activeSources)
        {
            sourcePair.Key.Play();
        }
    }

    // UI Sound Player Methods
    public void StopUISound()
    {
        uiSoundPlayer.Stop();
    }

    public void PauseUISound()
    {
        uiSoundPlayer.Pause();
    }

    public void ResumeUISound()
    {
        uiSoundPlayer.Resume();
    }
    #endregion

    #region Volume Control Methods
    private void ApplyVolumeSettings()
    {
        if (audioSettings.audioMixer != null)
        {
            // Convert linear volume to decibels for the mixer
            audioSettings.audioMixer.SetFloat(audioSettings.masterVolumeParam, ConvertToDecibel(audioSettings.masterVolume));
            audioSettings.audioMixer.SetFloat(audioSettings.musicVolumeParam, ConvertToDecibel(audioSettings.musicVolume));
            audioSettings.audioMixer.SetFloat(audioSettings.sfxVolumeParam, ConvertToDecibel(audioSettings.sfxVolume));
            audioSettings.audioMixer.SetFloat(audioSettings.uiVolumeParam, ConvertToDecibel(audioSettings.uiSoundVolume));
            audioSettings.audioMixer.SetFloat(audioSettings.aarthiVolumeParam, ConvertToDecibel(audioSettings.aarthiVolume));

            // Apply category volumes if available
            foreach (var category in audioSettings.categories)
            {
                if (!string.IsNullOrEmpty(category.mixerParameter))
                {
                    audioSettings.audioMixer.SetFloat(category.mixerParameter, ConvertToDecibel(category.volume));
                }
            }
        }
        else
        {
            // Fall back to the old system
            AudioListener.volume = audioSettings.masterVolume;
            musicPlayer.SetVolume(audioSettings.musicVolume);
            aarthiPlayer.SetVolume(audioSettings.aarthiVolume);
            uiSoundPlayer.SetVolume(audioSettings.uiSoundVolume);

            foreach (var player in sfxPlayers.Values)
                player.SetVolume(audioSettings.sfxVolume);
        }
    }

    private float ConvertToDecibel(float linear)
    {
        return linear > 0.0001f ? 20f * Mathf.Log10(linear) : -80f;
    }

    public void SetMasterVolume(float volume)
    {
        audioSettings.masterVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    public void SetMusicVolume(float volume)
    {
        audioSettings.musicVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    public void SetSFXVolume(float volume)
    {
        audioSettings.sfxVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    public void SetUIVolume(float volume)
    {
        audioSettings.uiSoundVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    // Added Aarthi volume control
    public void SetAarthiVolume(float volume)
    {
        audioSettings.aarthiVolume = Mathf.Clamp01(volume);
        ApplyVolumeSettings();
    }

    public void SetCategoryVolume(string categoryName, float volume)
    {
        foreach (var category in audioSettings.categories)
        {
            if (category.name == categoryName)
            {
                category.volume = Mathf.Clamp01(volume);
                ApplyVolumeSettings();
                return;
            }
        }

        LogWarning($"Category '{categoryName}' not found");
    }
    #endregion

    #region Cleanup and Resource Management
    public void Cleanup()
    {
        LogInfo("Cleaning up audio resources");
        StopAll();

        // Clear volume tracking
        originalVolumes.Clear();

        // Clean up pooled audio sources
        while (audioSourcePool.Count > 0)
        {
            AudioSource source = audioSourcePool.Dequeue();
            if (source != null && source.gameObject != null)
                UnityEngine.Object.Destroy(source.gameObject);
        }

        // Clean up audio services
        UnityEngine.Object.Destroy((musicPlayer as AudioSourceWrapper)?.GameObjectReference);
        UnityEngine.Object.Destroy((aarthiPlayer as AudioSourceWrapper)?.GameObjectReference); // Added Aarthi cleanup
        UnityEngine.Object.Destroy((transitionMusicPlayer as AudioSourceWrapper)?.GameObjectReference);
        UnityEngine.Object.Destroy((transitionAarthiPlayer as AudioSourceWrapper)?.GameObjectReference); // Added Aarthi transition cleanup
        UnityEngine.Object.Destroy((uiSoundPlayer as AudioSourceWrapper)?.GameObjectReference);

        foreach (var player in sfxPlayers.Values)
        {
            UnityEngine.Object.Destroy((player as AudioSourceWrapper)?.GameObjectReference);
        }

        sfxPlayers.Clear();
        variationMap.Clear();
        activeSources.Clear();
        _currentlyPlayingClips.Clear();
    }
    #endregion

    #region Logging
    private void LogError(string message)
    {
        if (audioSettings.logLevel >= LogLevel.Errors)
            Debug.LogError($"[AudioManager] {message}");
    }

    private void LogWarning(string message)
    {
        if (audioSettings.logLevel >= LogLevel.Warnings)
            Debug.LogWarning($"[AudioManager] {message}");
    }

    private void LogInfo(string message)
    {
        if (audioSettings.logLevel >= LogLevel.Info)
            Debug.Log($"[AudioManager] {message}");
    }
    #endregion
}