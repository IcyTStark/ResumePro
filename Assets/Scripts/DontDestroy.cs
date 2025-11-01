using UnityEngine;

namespace Nukebox.Games
{
    public class DontDestroy :  MonoBehaviour
    {
        #region Variables
        private static DontDestroy instance;
        #endregion

        #region Methods
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject); // prevent duplicates
            }
        }
        #endregion
    }
}
