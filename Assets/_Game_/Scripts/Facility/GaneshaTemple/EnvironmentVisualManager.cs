using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.ServiceLocator;
using Utils.Signals;

public class EnvironmentVisualManager : MonoBehaviour
{
	private ISignalManager signalManager;

    [SerializeField] private GameObject environmentVisualObject;

    private void Awake()
    {
        signalManager = ServiceLocator.GetService<ISignalManager>();
    }

    private void OnEnable()
    {
        signalManager.AddListener<TempleTransition>(HandleEnvironmentVisual);
    }

	private void OnDisable()
    {
        signalManager.RemoveListener<TempleTransition>(HandleEnvironmentVisual);
    }

    private void HandleEnvironmentVisual(TempleTransition templeTransition)
    {
        environmentVisualObject.SetActive(!templeTransition.isEntered);
    }
}