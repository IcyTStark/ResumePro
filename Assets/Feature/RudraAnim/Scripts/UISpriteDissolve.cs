using DG.Tweening;
using NaughtyAttributes;
using System;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;
using static UnityEngine.Rendering.DebugUI;

public class UISpriteDissolve : MonoBehaviour
{
    [SerializeField] private float dissolveDuration = 1f;
    [SerializeField] private float dissolveDelay = 0.3f;
    [SerializeField] private Image _image;
    [SerializeField] private Material _sharedMaterial;

    [SerializeField] private ParticleSystem sparkSystem;
    [SerializeField] private ParticleSystem shineSystem;

    [SerializeField] private AudioClip dissolveSfx;
    [SerializeField] private float audioDelay = 0f;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 1f;
    private AudioSource _audioSource;

    private ISignalManager _signalManager;

    [SerializeField] private Material dissolveMaterial;

    private void Awake()
    {
        TryGetComponent(out _image);

        if (_image)
            _sharedMaterial = _image.material;

        _signalManager = ServiceLocator.GetService<ISignalManager>();

        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        _signalManager.AddListener<DissolveSignal>(UnDissolve);
    }

    private void OnDisable()
    {
        _signalManager.AddListener<DissolveSignal>(UnDissolve);
    }

    private void UnDissolve(DissolveSignal signal)
    {
        _image.material = dissolveMaterial;

        _sharedMaterial = _image.material;

        _sharedMaterial.SetFloat("_Fade", 0);

        _sharedMaterial.DOFloat(1f, "_Fade", dissolveDuration).SetDelay(dissolveDelay);

        sparkSystem.Play();

        shineSystem.Play();

        if (dissolveSfx != null)
        {
            DOVirtual.DelayedCall(audioDelay, () =>
            {
                _audioSource.volume = audioVolume;
                _audioSource.PlayOneShot(dissolveSfx);
            });
        }
    }

    [Button]
    private void TestDissolve()
    {
        _image.material = dissolveMaterial;

        _sharedMaterial = _image.material;

        _sharedMaterial.SetFloat("_Fade", 0);

        _sharedMaterial.DOFloat(1f, "_Fade", dissolveDuration).SetDelay(dissolveDelay);

        sparkSystem.Play();

        shineSystem.Play();

        if (dissolveSfx != null)
        {
            DOVirtual.DelayedCall(audioDelay, () =>
            {
                _audioSource.volume = audioVolume;
                _audioSource.PlayOneShot(dissolveSfx);
            });
        }
    }
}

public class DissolveSignal
{

}
