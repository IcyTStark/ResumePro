// Enhanced ISyncableDataChunk.cs
using System;
using Newtonsoft.Json;
using Nukebox.Games.Playfab.Interface;
using UnityEngine;

namespace Nukebox.Games.Playfab.Interface
{
    /// <summary>
    /// Base interface for all syncable data chunks
    /// </summary>
    public interface ISyncableDataChunk
    {
        /// <summary>
        /// Unique key identifier for this data chunk
        /// </summary>
        string Key { get; }

        /// <summary>
        /// Indicates if this chunk has been modified since last sync
        /// </summary>
        bool IsDirty { get; set; }

        /// <summary>
        /// Timestamp of last modification (UTC)
        /// </summary>
        DateTime LastModified { get; set; }

        /// <summary>
        /// Serialize this chunk to JSON string (clean format for PlayFab)
        /// </summary>
        /// <returns>JSON representation of the data</returns>
        string ToJson();

        /// <summary>
        /// Serialize this chunk to JSON string with metadata (for local storage)
        /// </summary>
        /// <returns>JSON representation of the data with metadata</returns>
        string ToJsonWithMetadata();

        /// <summary>
        /// Load data from JSON string
        /// </summary>
        /// <param name="json">JSON string to deserialize</param>
        /// <returns>True if successful, false otherwise</returns>
        bool LoadFromCleanJson(string json);


        bool LoadFromMetaDataJson(string json);

        /// <summary>
        /// Reset the dirty flag after successful sync
        /// </summary>
        void MarkAsClean();

        /// <summary>
        /// Mark this chunk as dirty (modified)
        /// </summary>
        void MarkAsDirty();

        /// <summary>
        /// Get a copy of this chunk for conflict resolution
        /// </summary>
        /// <returns>Deep copy of this data chunk</returns>
        ISyncableDataChunk Clone();
    }
}