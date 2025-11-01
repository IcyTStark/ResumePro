using Nukebox.Games.MissionSystem.Core;

namespace Nukebox.Games.MissionSystem
{
    public class ExampleTracker
    {
        #region Methods
        void OnDevoteeEnterMeditationHall()
        {
            MissionEvents.OnMissionProgress?.Invoke("M001", 1);
        }
        #endregion
    }
}
