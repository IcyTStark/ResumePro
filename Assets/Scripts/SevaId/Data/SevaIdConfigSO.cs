using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.SevaId.Data
{
    [CreateAssetMenu(fileName = "SevaIdConfig", menuName = "SevaId/SevaIdConfig")]
    public class SevaIdConfigSO : FirebaseAsset
    {
        #region Variables
        [Header("Divinity Milestone")]
        public int divinityMilestoneThreshold = 100;

        [Header("Seva ID Triggers")]
        public bool enableSevaIdTriggers = true;
        #endregion

        #region Methods
        #endregion
    }
}
