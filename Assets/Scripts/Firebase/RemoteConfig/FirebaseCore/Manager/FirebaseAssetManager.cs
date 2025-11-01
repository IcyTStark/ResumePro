using System.Collections.Generic;
using UnityEngine;

namespace Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Manager
{
    public class FirebaseAssetManager
    {
        #region Variables
        private static FirebaseAssetManager _instance;
        private bool isInitialized;

        public static FirebaseAssetManager Instance => _instance ??= new FirebaseAssetManager();

        private readonly Dictionary<string, FirebaseAsset> firebaseAssets = new();
        #endregion

        #region Contructor
        public FirebaseAssetManager()
        {
        }
        #endregion

        #region Methods
        public void Initialize()
        {
            if (isInitialized) return;
            isInitialized = true;

            LoadAllFirebaseAssets();
        }

        private void LoadAllFirebaseAssets()
        {
            FirebaseAsset[] assets = Resources.LoadAll<FirebaseAsset>("");
            foreach (var asset in assets)
            {
                firebaseAssets[asset.name] = asset;
            }
            Debug.Log($"[FirebaseAssetManager] Loaded {firebaseAssets.Count} Firebase Assets.");
        }

        public T GetFirebaseAsset<T>() where T : FirebaseAsset
        {
            if (!isInitialized)
                Initialize(); 

            foreach (var asset in firebaseAssets.Values)
            {
                if (asset is T typedAsset)
                    return typedAsset;
            }

            Debug.LogWarning($"[FirebaseAssetManager] Firebase asset of type {typeof(T).Name} not found.");
            return null;
        }


        public FirebaseAsset GetFirebaseAssetByName(string assetName)
        {
            if (firebaseAssets.TryGetValue(assetName, out FirebaseAsset asset))
                return asset;

            Debug.LogWarning($"[FirebaseAssetManager] Firebase asset with name {assetName} not found.");
            return null;
        }
        #endregion
    }
}
