using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Data
{
    [CreateAssetMenu(fileName = "New FTUE Sequence", menuName = "FTUE/Sequence")]
    public class FTUESequenceDataSO : ScriptableObject
    {
        #region Variables
        [SerializeField] private string _sequenceId;
        [SerializeField] private List<FTUEStepDataSO> _steps = new List<FTUEStepDataSO>();

        public string SequenceId => _sequenceId;
        public IReadOnlyList<FTUEStepDataSO> Steps => _steps;
        #endregion

        #region Methods
        #endregion
    }
}
