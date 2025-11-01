using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class GameDataHandler : SyncableDataChunk<GameData>
    {
        public override string Key => "GameData";

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new GameDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
