using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Nukebox.Games.ComeBackAarthi.DailyAaratiImageConfig
{
    [CreateAssetMenu(fileName = "DailyAartiImageConfig", menuName = "Temple/Daily Aarti Image Config")]
    public class DailyAartiImageConfig : ScriptableObject
    {
        #region Variables
        [Header("Divinity Level Configurations")]
        public DivinityLevelImageConfig[] divinityConfigs;
        #endregion

        #region Methods
        [Button]
        public void SetId()
        {
            foreach (var item in divinityConfigs)
            {
                foreach (var item2 in item.imageSet.objectTransforms)
                {
                    item2.id = "shiv_" + item2.id;
                }
            }
        }
        #endregion
    }
}
