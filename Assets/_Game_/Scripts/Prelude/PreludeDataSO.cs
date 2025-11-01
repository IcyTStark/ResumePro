using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Prelude
{
    [CreateAssetMenu(fileName = "PreludeDataSO", menuName = "ScriptableObjects/PreludeDataSO")]

    public class PreludeDataSO: ScriptableObject
    {

        [SerializeField]
        private List<PreludeData> preludeData = new List<PreludeData>();

        public List<PreludeData> GetPreludeData()
        {
            return preludeData;
        }
    }
}
