using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.FTUE.Model
{
    [CreateAssetMenu(fileName = "NewFTUEData", menuName = "FTUE/FTUE Data")]
    public class FTUEDataSO : ScriptableObject
    {
        #region Variables
        public List<FTUEStepInfo> fTUEStepInfos;
        #endregion

        #region Methods
        #endregion
    }
}
