using UnityEngine;


namespace Nukebox.Games.CC.Facility.Sounds
{
    public static class SoundClipDataFetcher
    {
        #region Variables
        public const string FlowerShopSfx = "flower shop";
        public const string ShoeLockerSfx = "Shoe locker";
        public const string SweetsCounterSfx = "Sweets counter";
        public const string TempleOpenSfx = "temple open";
        public const string WashOutletSfx = "wash outlet";
        public const string BhojanalayaSfx = "bhojanalaya";
        #endregion

        public static string FetchSoundClip(FacilityTypes facility)
        {
            var soundClip = facility switch
            {
                FacilityTypes.SHOELOCKER => ShoeLockerSfx,
                FacilityTypes.FLOWERSHOP => FlowerShopSfx,
                FacilityTypes.PRASADCOUNTER => SweetsCounterSfx,
                FacilityTypes.TEMPLE => TempleOpenSfx,
                FacilityTypes.WASHAREA => WashOutletSfx,
                FacilityTypes.BHOJANALAYA => BhojanalayaSfx,
                _ => LogAndReturnDefault(facility)
            };

            return soundClip;
        }

        private static string LogAndReturnDefault(FacilityTypes facility)
        {
            Debug.LogError($"No specific sound mapped for FacilityType: {facility}. Returning default.");
            return ShoeLockerSfx;
        }
    }

}
