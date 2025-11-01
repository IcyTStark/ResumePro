using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using Utils.ServiceLocator;

using System.Linq;

using DG.Tweening;

public class BoosterPopInObject : MonoBehaviour
{
    [SerializeField] private Image backgroundImage;

    [SerializeField] private RectTransform iconTransform;
    [SerializeField] private Image boosterImage;

    private IBooster booster;

    [SerializeField] private Sprite aartiIcon, vipDarshanIcon, bhajanIcon;

    public void Initialize(IBooster booster)
    {
        this.booster = booster;

        SetImageBasedOnBooster();
    }

    private void SetImageBasedOnBooster()
    {
        boosterImage.sprite = booster switch
        {
            AartiBooster => aartiIcon,
            VIPDarshanBooster => vipDarshanIcon,
            BhajanBooster => bhajanIcon,
            _ => boosterImage.sprite
        };
    }

    public void MoveToTargetDestination()
    {
        var rightHUD = ServiceLocator.GetService<BoosterHUDManager>();
        GameObject firstInactiveChild = rightHUD.transform
            .Cast<Transform>()
            .Select(t => t.gameObject)
            .FirstOrDefault(go => !go.activeSelf);

        var rectTransform = firstInactiveChild.GetComponent<RectTransform>();

        var templeBoosterManager = ServiceLocator.GetService<TempleBoosterManager>();

        iconTransform.DOAnchorPos(rectTransform.rect.position, 0.5f)
            .OnComplete(() =>
            {
                booster.Activate();
            });
    }
}