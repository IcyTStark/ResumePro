using Nukebox.Games.MissionSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utils.ServiceLocator;
using Utils.Signals;

namespace Nukebox.Games.Facilities.UI.RenovateUI.View
{
    public class TempleRenovateView : MonoBehaviour
    {
        //#region Variables
        //[SerializeField] private TextMeshProUGUI missionDescriptionText;
        //[SerializeField] private Button renovateButton;
        //[SerializeField] private GameObject renovateProgressParent;
        //[SerializeField] private GameObject missionProgressParent;
        //private GameData gameData;
        //private ISignalManager signalManager;
        //private UpdatePlacementIconSignal updatePlacementIconSignal;
        //#endregion

        //#region Methods
        //private void Awake()
        //{
        //    gameData = SaveManager.Instance.SaveData.gameData;
        //    signalManager = ServiceLocator.GetService<ISignalManager>();
        //}

        //private void OnEnable()
        //{
        //    signalManager.AddListener<OnRenovationButtonClicked>(IncreamentDivinityLevel);
        //}

        //private void OnDisable()
        //{
        //    signalManager.RemoveListener<OnRenovationButtonClicked>(IncreamentDivinityLevel);
        //}

        //private void IncreamentDivinityLevel(OnRenovationButtonClicked signal)
        //{
        //    if (GameMissionListener.Instance.MissionManagerLong.DidClaimAllMissionFromCurrentPool())
        //    {
        //        gameData.divinityLevel++;
        //        Save();
        //        signalManager?.SendSignal(new OnDivinityLevelIncreased { divinityLevel = gameData.divinityLevel });
        //        SendNewDivinityLevelSignal();
        //    }
        //}

        //private void SendNewDivinityLevelSignal()
        //{
        //    updatePlacementIconSignal ??=  new UpdatePlacementIconSignal();
        //    signalManager.SendSignal(updatePlacementIconSignal);
        //}

        //private async void Save()
        //{
        //    SaveManager.Instance.SaveData.gameData = gameData;
        //    await SaveManager.Instance.SaveAsync();
        //}
        //#endregion
    }
}
