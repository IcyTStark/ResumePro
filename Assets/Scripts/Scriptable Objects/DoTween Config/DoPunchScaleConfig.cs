using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(fileName = "DoPunchScaleConfig", menuName = "ScriptableObjects/DoTween/ScaleSettings")]
public class DoPunchScaleConfig : DoTweenBasicConfig
{
    [Header("Punch Scale Settings")]
    [SerializeField] private Vector3 punchSettings = Vector3.one * 0.1f;
    [SerializeField] [Range(0,10)] private int vibrato = 1;
    [SerializeField] [Range(0, 1)] private float elasticity = 0f;

    public Vector3 PunchSettings => punchSettings;
    public int Vibrato => vibrato;
    public float Elasticity => elasticity;
}