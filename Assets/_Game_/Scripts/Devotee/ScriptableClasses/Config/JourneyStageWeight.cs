namespace Nukebox.Games.ScriptableClasses.Config
{
    [System.Serializable]
    public class JourneyStageWeight
    {
        public string stageName;
        public int facilitiesCompleted; // How many facilities they've already visited
        public float weight; // Probability weight
    }
}
