using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class RathyatraSaveDataHandler : SyncableDataChunk<RathyatraSaveData>
    {
        public override string Key => "RathyatraSaveData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new RathyatraSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}