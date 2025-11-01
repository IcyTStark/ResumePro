using Nukebox.Games.MissionSystem.Interfaces;

namespace Nukebox.Games.Mission.Interface
{
    public interface IMissionButtonMapper
    {
        string GetButtonIdForMission(IMission<long> mission);
    }
}
