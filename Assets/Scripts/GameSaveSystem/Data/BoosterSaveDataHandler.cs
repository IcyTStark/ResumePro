using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class BoosterSaveDataHandler : SyncableDataChunk<BoosterSaveData>
    {
        public override string Key => "BoosterSaveData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new BoosterSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}

