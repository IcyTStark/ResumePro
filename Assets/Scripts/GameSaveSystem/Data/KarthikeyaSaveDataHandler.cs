using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class KarthikeyaSaveDataHandler : SyncableDataChunk<KarthikeyaSaveData>
    {
        public override string Key => "KarthikeyaData";

        public override ISyncableDataChunk Clone()
        {
            var clone = new KarthikeyaSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}