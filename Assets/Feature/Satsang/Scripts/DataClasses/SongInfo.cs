using System;
using System.Collections.Generic;

namespace Nukebox.Games.Feature.Satsang
{
    [Serializable]
    public class SongInfo
    {
        public string id;
        public string title;
        public string url;
        public int unlockLevel;

        // Local cache tracking (not in JSON)
        [NonSerialized] public string localPath;
        [NonSerialized] public bool isDownloaded;
    }

    [Serializable]
    public class SongMetadata
    {
        public string version;
        public List<SongInfo> songs;
    }
}
