using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

using NaughtyAttributes;

public class UpgradableProps : MonoBehaviour
{
    [Header("Configs: ")]
    [SerializeField] private UpgradablePropsSO buildingUpgradeSprites;

    [Header("Component References: ")]
    [SerializeField] private SpriteRenderer buildingSprite;

    private ISignalManager signalManager;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(UpdateBuildingSprite);
    }

    private void OnDisable()
    {
        signalManager.AddListener<OnDivinityLevelIncreased>(UpdateBuildingSprite);
    }

    private void UpdateBuildingSprite(OnDivinityLevelIncreased signal)
    {
        buildingSprite.sprite = buildingUpgradeSprites.GetSpriteBasedOnDivinityLevel(signal.divinityLevel);
    }
}