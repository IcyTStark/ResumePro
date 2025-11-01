using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

//[RequireComponent(typeof(Collider2D), typeof(ParticleSystemForceField), typeof(Animator))]
public class ParticleCollision : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    private const string HIT_TRIGGER = "Hit";
    private const string HIT_CLIP_NAME = "Hit_HUDIcon";
    private int hitHash;

    private void Awake()
    {
        ServiceLocator.RegisterService(this);
    }

    private void OnEnable()
    {
        if (!_animator)
            _animator = GetComponent<Animator>();
        hitHash = Animator.StringToHash(HIT_TRIGGER);
    }

    private void OnParticleCollision(GameObject other)
    {
        // Trigger animation only if not already playing Hit animation
        if (_animator.GetCurrentAnimatorClipInfo(0)[0].clip.name != HIT_CLIP_NAME)
        {
            _animator.SetTrigger(hitHash); //for optimization purposes
        }

        // Always process the particle collision, regardless of animation state
        OnParticleReached(other);
    }

    private void OnParticleReached(GameObject other)
    {
        var signalManager = ServiceLocator.GetService<ISignalManager>();

        OnMissionCompletePunyaRewardClaimedSignal signal = new()
        {
            instanceID = other.GetInstanceID()
        };

        signalManager.SendSignal(signal);
    }
}
