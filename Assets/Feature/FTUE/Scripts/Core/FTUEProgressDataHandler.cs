using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.Core
{
    public class FTUEProgressDataHandler : SyncableDataChunk<FTUEProgressData>
    {
        public override string Key => "ftue_data";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new FTUEProgressDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
