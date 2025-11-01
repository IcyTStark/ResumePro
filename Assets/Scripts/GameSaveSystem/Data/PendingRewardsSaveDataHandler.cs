using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class PendingRewardsSaveDataHandler : SyncableDataChunk<PendingRewardsSaveData>
    {
        public override string Key => "PendingRewardsSaveData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new PendingRewardsSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
