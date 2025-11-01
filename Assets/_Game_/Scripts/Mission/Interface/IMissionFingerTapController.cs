using Nukebox.Games.MissionSystem.Interfaces;

namespace Nukebox.Games.Mission.Interface
{
    public interface IMissionFingerTapController
    {
        void ShowFingerTapForMission(IMission<long> mission);
        void HideFingerTap();
        bool IsFingerTapActive { get; }
    }
}
