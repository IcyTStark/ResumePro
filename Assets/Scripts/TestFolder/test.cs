using System;
using UnityEngine;
using System.Collections.Generic;

using NaughtyAttributes;

using TMPro;
using System.Collections;

public class test : MonoBehaviour
{
    private float update;

    void Awake()
    {
        Debug.LogError("Awake");
        update = 0.0f;
    }

    IEnumerator Start()
    {
        Debug.LogError("Start1");
        yield return new WaitForSeconds(2.5f);
        Debug.LogError("Start2");
    }

    void Update()
    {
        //update += Time.deltaTime;
        //if (update > 1.0f)
        //{
        //    update = 0.0f;
            Debug.LogError($" {Time.time} Update");
        //}
    }

    void LateUpdate()
    {
        //update += Time.deltaTime;
        //if (update > 1.0f)
        //{
        //    update = 0.0f;
            Debug.LogError($" {Time.time} LateUpdate");
        //}
    }

    void FixedUpdate()
    {
        //update += Time.deltaTime;
        //if (update > 1.0f)
        //{
        //    update = 0.0f;
            Debug.LogError($" {Time.time} FixedUpdate");
        //}
    }
}