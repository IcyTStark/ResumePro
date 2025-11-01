using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MouseClickVisualizer2D : MonoBehaviour
{
    private Vector3 mouseDownPos;
    private bool wasPressedOnThis = false;

    void OnMouseDown()
    {
        mouseDownPos = Input.mousePosition;
        wasPressedOnThis = true;

        Debug.LogError("OnMouseDown (2D): Pressed on this object.");
        Debug.DrawLine(Camera.main.ScreenToWorldPoint(new Vector3(mouseDownPos.x, mouseDownPos.y, 10)), transform.position, Color.green, 1f);
    }

    void OnMouseUp()
    {
        Debug.LogError("OnMouseUp (2D): Released on this object.");
        Debug.DrawLine(Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10)), transform.position, Color.yellow, 1f);
    }

    void OnMouseUpAsButton()
    {
        if (wasPressedOnThis)
        {
            Debug.LogError("OnMouseUpAsButton (2D): Clicked on this object (pressed and released on it).");
            Debug.DrawRay(transform.position + Vector3.up * 0.5f, Vector3.down, Color.red, 1.5f);
        }

        wasPressedOnThis = false;
    }
}