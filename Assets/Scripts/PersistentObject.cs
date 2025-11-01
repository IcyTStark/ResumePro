using UnityEngine;

namespace Nukebox.Games
{
    public class PersistentObject :  MonoBehaviour
    {
        private static PersistentObject _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject); // Prevent duplicates
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
