using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TempleIconSetter : MonoBehaviour
{
    [SerializeField] private TempleDivinityImagesSO templeDivinityImages;

    [SerializeField] private bool setIcons = false;

    [SerializeField] private bool isOnRenovationCompletePopUp = false;

    [SerializeField] private Image image;

    private void Awake()
    {
        TryGetComponent<Image>(out image);
    }

    private void OnEnable()
    {
        SetImage();
    }

    private void SetImage()
    {
        image.sprite = setIcons ? templeDivinityImages.GetCurrentDivinityTempleIcon() : templeDivinityImages.GetCurrentDivinityTempleImage(isOnRenovationCompletePopUp); 
    }

    private void OnDisable()
    {
        //Reset
        if(image != null)
        {
            image.sprite = null;
        }
    }
}