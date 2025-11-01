using Nukebox.Games.Playfab.Interface;
using System;
using UnityEngine;
using Newtonsoft.Json;

namespace Nukebox.Games.Playfab.Controller
{
    /// <summary>
    /// SyncableDataChunk using Newtonsoft.Json for all serialization
    /// Stores clean data to PlayFab, metadata is kept locally only
    /// </summary>
    /// <typeparam name="T">The data type to sync</typeparam>
    [Serializable]
    public abstract class SyncableDataChunk<T> : ISyncableDataChunk where T : new()
    {
        [SerializeField] private bool _isDirty = false;
        [SerializeField] private DateTime _lastModified = DateTime.MinValue;
        [SerializeField] protected T _data = new T();

        public abstract string Key { get; }

        public bool IsDirty
        {
            get => _isDirty;
            set => _isDirty = value;
        }

        public DateTime LastModified
        {
            get => _lastModified;
            set => _lastModified = value;
        }

        /// <summary>
        /// Access to the data object
        /// </summary>
        public T Data
        {
            get => _data;
            set { _data = value; MarkAsDirty(); }
        }

        /// <summary>
        /// Serializes CLEAN data for PlayFab using Newtonsoft.Json (no wrapper metadata)
        /// This is what goes to PlayFab cloud storage
        /// </summary>
        public virtual string ToJson()
        {
            try
            {
                return JsonConvert.SerializeObject(_data, Formatting.None);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] Failed to serialize: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Serializes data WITH metadata for LOCAL storage only using Newtonsoft.Json
        /// This preserves metadata locally while keeping PlayFab clean
        /// Now part of the interface so it can be called consistently
        /// </summary>
        public virtual string ToJsonWithMetadata()
        {
            try
            {
                var wrapper = new DataWrapper<T>
                {
                    data = _data,
                    lastModified = _lastModified.ToBinary(),
                    isDirty = _isDirty,
                    version = GetDataVersion()
                };

                return JsonConvert.SerializeObject(wrapper, Formatting.None);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] Failed to serialize metadata: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Deserializes data from JSON using Newtonsoft.Json (handles both clean and metadata formats)
        /// </summary>
        public virtual bool LoadFromCleanJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return false;

            try
            {
                // Try clean format first (what comes from PlayFab)
                if (TryLoadCleanFormat(json))
                    return true;

                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] Failed to deserialize: {ex.Message}");
                return false;
            }
        }

        public virtual bool LoadFromMetaDataJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return false;

            try
            {
                // Try metadata format (what comes from local storage)
                if (TryLoadMetadataFormat(json))
                    return true;

                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] Failed to deserialize: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Try to load clean format using Newtonsoft.Json (direct data, no wrapper)
        /// This is what comes from PlayFab
        /// </summary>
        private bool TryLoadCleanFormat(string json)
        {
            try
            {
                var data = JsonConvert.DeserializeObject<T>(json);
                if (data != null)
                {
                    _data = data;
                    _lastModified = DateTime.UtcNow;
                    _isDirty = false;
                    OnDataLoaded();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{GetType().Name}] Clean format deserialization failed: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Try to load metadata format using Newtonsoft.Json (with wrapper)
        /// This is what comes from local storage
        /// </summary>
        private bool TryLoadMetadataFormat(string json)
        {
            try
            {
                var wrapper = JsonConvert.DeserializeObject<DataWrapper<T>>(json);
                if (wrapper != null && wrapper.data != null)
                {
                    _data = wrapper.data;
                    _lastModified = DateTime.FromBinary(wrapper.lastModified);
                    _isDirty = wrapper.isDirty;

                    // Handle version migration if needed
                    if (wrapper.version != GetDataVersion())
                    {
                        MigrateData(wrapper.version, GetDataVersion());
                    }

                    OnDataLoaded();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{GetType().Name}] Metadata format deserialization failed: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Create a deep copy of this chunk
        /// </summary>
        public abstract ISyncableDataChunk Clone();

        /// <summary>
        /// Mark chunk as clean (synced)
        /// </summary>
        public virtual void MarkAsClean()
        {
            _isDirty = false;
        }

        /// <summary>
        /// Mark chunk as dirty (needs sync)
        /// </summary>
        public virtual void MarkAsDirty()
        {
            _isDirty = true;
            _lastModified = DateTime.UtcNow;
        }

        /// <summary>
        /// Get data version for migration purposes
        /// Override in derived classes if you need versioning
        /// </summary>
        protected virtual int GetDataVersion()
        {
            return 1;
        }

        /// <summary>
        /// Handle data migration between versions
        /// Override in derived classes if you need migration
        /// </summary>
        protected virtual void MigrateData(int fromVersion, int toVersion)
        {
            Debug.Log($"[{GetType().Name}] Migrating data from v{fromVersion} to v{toVersion}");
        }

        /// <summary>
        /// Called after data is loaded from JSON
        /// Override to perform post-load initialization
        /// </summary>
        protected virtual void OnDataLoaded()
        {
            // Override in derived classes if needed
        }

        /// <summary>
        /// Helper method to safely modify data
        /// </summary>
        public void ModifyData(Action<T> modifier)
        {
            modifier?.Invoke(_data);
            MarkAsDirty();
        }

        /// <summary>
        /// Wrapper class for serialization with metadata (LOCAL STORAGE ONLY)
        /// </summary>
        [Serializable]
        private class DataWrapper<TData>
        {
            [JsonProperty] public TData data;
            [JsonProperty] public long lastModified;
            [JsonProperty] public bool isDirty;
            [JsonProperty] public int version;
        }
    }
}