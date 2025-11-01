using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DevoteeAppearanceConfig", menuName = "ScriptableObjects/Parameters/DevoteeAppearanceConfig")]
public class DevoteeAppearanceConfig : ScriptableObject
{
    [System.Serializable]
    private struct DevoteeSpriteSet
    {
        public GameObject[] characterPrefabs;
    }

    [Header("Appearance Settings")]
    [SerializeField] private DevoteeSpriteSet kidsSprites;
    [SerializeField] private DevoteeSpriteSet youngAdultSprites;
    [SerializeField] private DevoteeSpriteSet adultSprites;

    private readonly Dictionary<DevoteeType, DevoteeSpriteSet> devoteeSpriteMap = new Dictionary<DevoteeType, DevoteeSpriteSet>();

    private void OnEnable()
    {
        devoteeSpriteMap[DevoteeType.KIDS] = kidsSprites;
        devoteeSpriteMap[DevoteeType.YOUNG_ADULTS] = youngAdultSprites;
        devoteeSpriteMap[DevoteeType.ADULTS] = adultSprites;
    }

    public GameObject GetRandomSprite(DevoteeType devoteeType)
    {
        if (devoteeSpriteMap.TryGetValue(devoteeType, out DevoteeSpriteSet spriteSet) && spriteSet.characterPrefabs.Length > 0)
        {
            return spriteSet.characterPrefabs[Random.Range(0, spriteSet.characterPrefabs.Length)];
        }
        return null;
    }
}