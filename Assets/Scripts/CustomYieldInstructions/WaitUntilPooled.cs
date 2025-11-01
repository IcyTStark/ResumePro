using System;
using UnityEngine;

namespace Nukebox.Games.CustomYieldInstructions
{
    public class WaitUntilPooled : CustomYieldInstruction
    {
        #region Variables
        private Func<bool> predicate;
        #endregion

        #region Methods
        public void Init(Func<bool> predicate)
        {
            this.predicate = predicate;
        }

        public override bool keepWaiting => predicate != null && !predicate();
        #endregion
    }
}
