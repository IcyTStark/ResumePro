using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class testInstantiate : MonoBehaviour
{
    [SerializeField] private GameObject gameObjectRef;

    private void Awake()
    {
        var obj = Instantiate(gameObjectRef);
        obj.SetActive(false);
    }
}