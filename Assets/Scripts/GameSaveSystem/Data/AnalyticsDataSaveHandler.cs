using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class AnalyticsDataSaveHandler : SyncableDataChunk<AnalyticsData>
    {
        public override string Key => "AnalyticsData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new AnalyticsDataSaveHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}

