using System.Collections.Generic;
using Nukebox.Games.Firebase.RemoteConfig.FirebaseCore;
using UnityEngine;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    [CreateAssetMenu(fileName = "AarthiOfferingConfig", menuName = "Configs/Offerings/AarthiOfferingConfig")]
    public class AarthiOfferingConfigSO : FirebaseAsset
    {
        [SerializeField] private string templeName;

        [Header("Unlock Settings")]
        [SerializeField] private int unlockDivinityLevel = 1;

        [Header("Feature Toggle")]
        [SerializeField] private bool killSwitch = false;

        [Header("VFX Timing Configuration")] // ADD THIS SECTION - timing only, not GameObjects
        [SerializeField] private List<OfferingVFXConfig> vfxConfigs;

        [SerializeField] private List<OfferingData> offeringConfigs;

        public int UnlockDivinityLevel => unlockDivinityLevel;
        public bool KillSwitch => killSwitch;
        public string TempleName => templeName;
        public List<OfferingData> OfferingConfigs => offeringConfigs;
        public List<OfferingVFXConfig> VFXConfigs=> vfxConfigs;

    }
}
