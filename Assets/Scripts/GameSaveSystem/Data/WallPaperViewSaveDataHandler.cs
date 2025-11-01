using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class WallPaperViewSaveDataHandler : SyncableDataChunk<WallPaperViewSaveData>
    {
        public override string Key => "WallPaperViewSaveData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new WallPaperViewSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}