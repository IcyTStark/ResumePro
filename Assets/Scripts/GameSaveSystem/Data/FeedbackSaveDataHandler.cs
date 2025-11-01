using System.Collections.Generic;
using Nukebox.Games.Playfab.Controller;
using Nukebox.Games.Playfab.Interface;
using UnityEngine;

namespace Nukebox.Games.GameSaveSystem.Data
{
    public class FeedbackSaveDataHandler : SyncableDataChunk<FeedbackSaveData>
    {
        public override string Key => "FeedbackData";

        public bool IsSfxOn
        {
            get => Data.isSFXOn;
            set => ModifyData(d => d.isSFXOn = value);
        }

        public bool IsMusicOn
        {
            get => Data.isMusicOn;
            set => ModifyData(d => d.isMusicOn = value);
        }

        public bool IsHapticOn
        {
            get => Data.isHapticOn;
            set => ModifyData(d => d.isMusicOn = value);
        }

        protected override void OnDataLoaded()
        {

        }

        public override ISyncableDataChunk Clone()
        {
            var clone = new FeedbackSaveDataHandler();
            clone.LoadFromCleanJson(ToJson());
            return clone;
        }
    }
}
