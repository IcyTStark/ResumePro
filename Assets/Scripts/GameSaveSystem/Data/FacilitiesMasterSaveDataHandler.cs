using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class FacilitiesMasterSaveDataHandler : SyncableDataChunk<FacilitiesMasterSaveData>
    {
        public override string Key => "FacilitiesData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new FacilitiesMasterSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
