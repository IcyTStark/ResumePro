using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class AnimationTriggerFxListener : MonoBehaviour
{
    private ParticleSystem _particleSystem;
    [SerializeField] private VFXType _type;

    void ValidateRefs()
    {
        if (!_particleSystem)
        {
            _particleSystem = GetComponent<ParticleSystem>();
        }
    }

    private void OnEnable()
    {
        switch (_type)
        {
            case VFXType.UPGRADE:
                AnimationTriggerFx.OnUpgradeFx += TriggerFx;
                break;
            case VFXType.UNLOCK:
                AnimationTriggerFx.OnUnlockFx += TriggerFx;
                break;
            case VFXType.SMALLUPGRADE:
                AnimationTriggerFx.OnSmallUpgradeFx += EmitOne;
                break;
            case VFXType.MINORUPGRADE:
                AnimationTriggerFx.OnMinorUpgradeCompleteFx += EmitOne;
                break;
        }
    }
    private void OnDisable()
    {
        switch (_type)
        {
            case VFXType.UPGRADE:
                AnimationTriggerFx.OnUpgradeFx -= TriggerFx;
                break;
            case VFXType.UNLOCK:
                AnimationTriggerFx.OnUnlockFx -= TriggerFx;
                break;
            case VFXType.SMALLUPGRADE:
                AnimationTriggerFx.OnSmallUpgradeFx -= EmitOne;
                break;
            case VFXType.MINORUPGRADE:
                AnimationTriggerFx.OnMinorUpgradeCompleteFx -= EmitOne;
                break;
        }
    }

    void TriggerFx()
    {
        ValidateRefs();
        _particleSystem.Stop();
        _particleSystem.Clear();
        _particleSystem.Play();

        //Debug.Log("HUD Fx Played :" +  _type);
    }

    void EmitOne()
    {
        ValidateRefs();
        _particleSystem.Emit(1);
    }

    enum VFXType
    {
        UPGRADE,
        UNLOCK,
        SMALLUPGRADE,
        MINORUPGRADE
    }
}
