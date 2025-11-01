using System.Collections;
using System.Collections.Generic;
using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.View.Time;
using UnityEngine;

using Utils.ServiceLocator;

public class StaticRathyatra : MonoBehaviour
{
    [SerializeField] private GameObject defaultRath;
    [SerializeField] private GameObject upgradedRath;

    private void Start()
    {
        HandleVisibility();
    }

    private void OnEnable()
    {
        EventTimerManager.OnEventEnded += OnEventEnded;
    }

    private void OnDisable()
    {
        EventTimerManager.OnEventEnded -= OnEventEnded;
    }

    private void OnEventEnded(EventTimerManager obj)
    {
        HandleVisibility();
    }

    private void HandleVisibility()
    {
        if(EventTimerManager.Instance.HasUserStarted && EventTimerManager.Instance.IsEventExpired)
        {
            var rathLevel = SaveSystemHelper.Rathyatra.Data.rathyatraLevel;

            GameObject rathToShow = null;

            switch(rathLevel)
            {
                case 0:
                    rathToShow = defaultRath;
                    break;
                case 1:
                    rathToShow = upgradedRath;
                    break;
                default:
                    rathToShow = defaultRath;
                    break;
            }

            rathToShow.SetActive(true);
        }
    }
}