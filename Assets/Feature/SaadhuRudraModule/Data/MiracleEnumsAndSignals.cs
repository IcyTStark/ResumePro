namespace Nukebox.Games.Feature.SaadhuRudraModule.Data {
    // Enums
    public enum MiracleType {
        RudraAarti = 0,
        BhaktAakarshan = 1,
        SevaShakti = 2
    }

    public enum MiracleState {
        Locked,
        Available,
        Active,
        Cooldown
    }

    // Main Saadhu Rudra Signals
    public class OpenSaadhuRudraPopupSignal {
        // Empty signal for opening the popup
    }

    public class MiracleActivatedSignal {
        public MiracleType miracleType;
    }

    public class MiracleStateChangedSignal {
        public MiracleType miracleType;
        public MiracleState newState;
        public float remainingTime; // For active or cooldown states
    }

    public class AdWatchSuccessSignal {
        public OpenType openType;
        public MiracleType miracleType;
    }

    // Miracle Effect Signals
    public class PunyaBoostActivatedSignal {
        public float boostPercentage;
    }

    public class PunyaBoostDeactivatedSignal { }

    public class DevoteeSpawnBoostActivatedSignal {
        public float boostPercentage;
    }

    public class DevoteeSpawnBoostDeactivatedSignal { }

    public class ServiceTimeReductionActivatedSignal {
        public float reductionPercentage;
    }

    public class ServiceTimeReductionDeactivatedSignal { }

    public class TriggerMiracleVFXSignal {
        public MiracleType miracleType;
    }

    // Extended OpenType enum (add to your existing OpenType enum)
    public enum OpenType {
        SAADHU,
        SAADHU_MIRACLE, // New type for miracle ads
                        // ... add your other existing OpenType values here
    }

    public enum AdRewardType {
        Miracle,      // Activates a miracle
        Punya,        // Gives direct punya
        Blessing,     // General saadhu blessing
        Boost,        // Temporary boost
        Unlock        // Unlocks content
    }
}
