using UnityEngine;

using NaughtyAttributes;

[CreateAssetMenu(fileName = "UpgradablePropsSO", menuName = "ScriptableObjects/PropFacilities/UpgradablePropsSO")]
public class UpgradablePropsSO : ScriptableObject
{
    [SerializeField] [ShowAssetPreview] private Sprite[] propSprites;

    public Sprite GetSpriteBasedOnDivinityLevel(int divinityLevel)
    {
        return propSprites[divinityLevel];
    }
}