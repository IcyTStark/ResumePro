using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Utils.Signals;
using Utils.ServiceLocator;

public class PlaneAssigner : MonoBehaviour
{
    [SerializeField] private ParticleSystem particleSystem;

    private void Awake()
    {
        TryGetComponent(out particleSystem);
    }

    private void Start()
    {
        var planeTransform = ServiceLocator.GetService<ParticleCollision>();

        if (particleSystem != null && planeTransform != null)
        {
            particleSystem.collision.SetPlane(0, planeTransform.transform);
        }
    }
}