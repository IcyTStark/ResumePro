using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class CurrencySaveDataHandler : SyncableDataChunk<CurrencySaveData>
    {
        public override string Key => "currency_data";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new CurrencySaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
