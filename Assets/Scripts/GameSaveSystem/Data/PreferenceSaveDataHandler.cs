using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class PreferenceSaveDataHandler : SyncableDataChunk<PreferenceSaveData>
    {
        public override string Key => "PreferenceSaveData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new PreferenceSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
