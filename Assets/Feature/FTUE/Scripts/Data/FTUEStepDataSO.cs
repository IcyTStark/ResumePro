using Nukebox.Games.Actions.Base;
using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Data
{
    [CreateAssetMenu(fileName = "New FTUE Step", menuName = "FTUE/Step")]
    public class FTUEStepDataSO : ScriptableObject
    {
        #region Variables
        [SerializeField] private string _stepId;
        [SerializeField] private List<FTUEActionDataSO> _beforeActions = new List<FTUEActionDataSO>();
        [SerializeField] private List<FTUEActionDataSO> _duringActions = new List<FTUEActionDataSO>();
        [SerializeField] private List<FTUEActionDataSO> _afterActions = new List<FTUEActionDataSO>();

        public string StepId => _stepId;
        public IReadOnlyList<FTUEActionDataSO> BeforeActions => _beforeActions;
        public IReadOnlyList<FTUEActionDataSO> DuringActions => _duringActions;
        public IReadOnlyList<FTUEActionDataSO> AfterActions => _afterActions;
        #endregion

        #region Methods
        #endregion
    }
}
