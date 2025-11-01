using Nukebox.Games.GameSaveSystem.Data;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.Facility.DonationBox
{
    public class DonationBoxProgressDataHandler : SyncableDataChunk<DonationBoxMasterSaveData>
    {
        public override string Key => "donation_box";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new DonationBoxProgressDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
