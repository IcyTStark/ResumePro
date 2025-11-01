using UnityEngine;
using TMPro;

[CreateAssetMenu(fileName = "FacilityUIConfigSO", menuName = "ScriptableObjects/Facility/FacilityUIConfigSO")]
public class FacilityUIConfigSO : ScriptableObject
{
    [NaughtyAttributes.ShowAssetPreview] [SerializeField] private Sprite facilityIcon;
    [SerializeField] private string facilityName;

    [NaughtyAttributes.ResizableTextArea]
    [SerializeField] private string descriptionText; 

    public Sprite FacilityIcon => facilityIcon;
    public string FacilityName => facilityName;
    public string DescriptionText => descriptionText;
}