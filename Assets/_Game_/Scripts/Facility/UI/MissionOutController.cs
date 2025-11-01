using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;

public class MissionOutController : MonoBehaviour
{
    [SerializeField][NaughtyAttributes.ReadOnly] private Animator animator;

    private ISignalManager signalManager;

    private void Awake()
    {
        TryGetComponent(out animator);

        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<MoveOutMissionCardSignal>(EnableOrDisableHUD);
    }

    private void OnDisable()
    {
        signalManager.RemoveListener<MoveOutMissionCardSignal>(EnableOrDisableHUD);
    }

    private void EnableOrDisableHUD(MoveOutMissionCardSignal signal)
    {
        if (animator != null)
        {
            animator.SetBool("moveOut", signal.moveOut);
        }
    }
}

public class MoveOutMissionCardSignal
{
    public bool moveOut;
}
