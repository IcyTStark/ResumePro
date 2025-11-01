using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class DoubleMultiplierSaveDataHandler : SyncableDataChunk<DoubleMultiplierSaveData>
    {
        public override string Key => "DoubleMultiplierData";

        protected override void OnDataLoaded()
        {
            // Initialize any default values or perform validation if needed
            if (Data.startDoublePunyaTime == null)
                Data.startDoublePunyaTime = string.Empty;

            if (Data.endDoublePunyaTime == null)
                Data.endDoublePunyaTime = string.Empty;
        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new DoubleMultiplierSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
