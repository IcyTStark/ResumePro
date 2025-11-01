using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Mission
{
    [CreateAssetMenu(fileName = "DonationBoxMissionIdSO", menuName = "Missions/Donation Box Mission Id SO")]
    public class DonationBoxMissionIdSO : FirebaseAsset
    {
        #region Variables
        [SerializeField] private string spawnMissionId = "M0467";
        public string SpawnMissionID => spawnMissionId;

        [SerializeField]
        private List<string> donationBoxMissionIds = new List<string>
        {
        "M0419",
        "M0420",
        "M0421",
        "M0422",
        "M0423",
        "M0424",
        "M0425",
        "M0426",
        "M0427",
        "M0428"
        };

        [Header("Upgrade Capacity of Donation Box Missions")]
        [SerializeField]
        private List<string> donationBoxCapacityMissionIds = new List<string>
        {
        "M0429",
        "M0430",
        "M0431",
        "M0432",
        "M0433",
        "M0434",
        "M0435",
        "M0436",
        "M0437",
        "M0438"
        };

        public IReadOnlyList<string> DonationBoxMissionIds => donationBoxMissionIds;
        public IReadOnlyList<string> DonationBoxCapacityMissionIds => donationBoxCapacityMissionIds;
        #endregion

        #region Methods
        #endregion
    }
}
