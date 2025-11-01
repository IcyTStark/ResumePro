using UnityEngine;

namespace Nukebox.Games.CustomYieldInstructions
{
    public class WaitForSecondsPooled : CustomYieldInstruction
    {
        #region Variables
        private float _waitTime;
        private float _startTime;
        private float _key;
        #endregion

        #region Contructor
        public WaitForSecondsPooled()
        {

        }
        #endregion

        #region Methods
        public void Init(float waitTime)
        {
            _waitTime = waitTime;
            _key = waitTime;
            _startTime = Time.time;
        }

        public float Key => _key;

        public override bool keepWaiting => Time.time - _startTime < _waitTime;
        #endregion
    }
}
