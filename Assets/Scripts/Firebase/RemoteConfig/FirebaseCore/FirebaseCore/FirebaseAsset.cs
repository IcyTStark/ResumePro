using System;
using NaughtyAttributes;
using Newtonsoft.Json;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore.Wrapper;
using UnityEngine;

namespace Nukebox.Games.Firebase.RemoteConfig.FirebaseCore
{
    [Serializable]
    public abstract class FirebaseAsset : ManagedObject, IFirebaseData
    {
        #region Variables
        [Header("Firebase Key & Experiment Info")]
        [JsonProperty]
        [SerializeField] private string key;
        [JsonProperty]
        [SerializeField] private string experimentName;
        [JsonProperty]
        [SerializeField] private string variantName;
        [HideInInspector] public bool overrideDefaults = true;
        [HideInInspector] public bool isExperimentOn;

        [Header("Editor Override")]
        [SerializeField] private bool useLocalData = false;

        [JsonIgnore] protected bool isSynced = false;
        [JsonIgnore]
        public bool IsSyncedWithServer
            => FirebaseRemoteConfigWrapper.Instance.IsRemoteValueAvailable(key);
        #endregion

        public FirebaseAsset() : base() { }

        public virtual void OnFirebaseDataFetched()
        {
#if UNITY_EDITOR
            if (useLocalData)
                return;
#endif

            var json = FirebaseRemoteConfigWrapper.Instance.GetRemoteConfigValue(key);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning($"FirebaseAsset ({key}): No valid data received.");
                return;
            }
            Debug.Log($"FirebaseAsset ({key}): {json}");
            PreUpdateValues();
            Deserialize(json);
            OnUpdatedValues();
        }

        protected override void OnBegin()
        {
            base.OnBegin();
            FirebaseRemoteConfigWrapper.OnRemoteConfigFetched += OnFirebaseDataFetched;
            OnFirebaseDataFetched();
        }

        protected override void OnEnd()
        {
            base.OnEnd();
            FirebaseRemoteConfigWrapper.OnRemoteConfigFetched -= OnFirebaseDataFetched;
        }

        protected virtual void PreUpdateValues() { }
        protected virtual void OnUpdatedValues() { }
        protected void SetKey(string newKey) => key = newKey;
        protected string GetKey() => key;

        private void Deserialize(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                JsonUtility.FromJsonOverwrite(json, this);
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(this);
#endif
            }
        }

        [Button("ExportData")]
        protected void ExportData()
        {
            var json = JsonUtility.ToJson(this);
            GUIUtility.systemCopyBuffer = json;
            Debug.Log(json);
        }

        [Button("ImportData")]
        protected void ImportData()
        {
            var clipBoard = GUIUtility.systemCopyBuffer;
            Deserialize(clipBoard);
        }

        protected virtual void OptimizeData(string json) { }
    }
}