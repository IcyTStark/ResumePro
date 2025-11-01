using Cysharp.Threading.Tasks;
using System;
using Nukebox.Games.Actions.Base;
using Nukebox.Games.Core;
using UnityEngine;
using Utils.ServiceLocator;
using Utils.Signals;
using Nukebox.Games.Utils;

namespace Nukebox.Games.Actions
{
    [CreateAssetMenu(fileName = "PlayAudioAction", menuName = "FTUE/Actions/PlayAudio")]
    public class PlayAudioActionSO : FTUEActionDataSO
    {
        #region Variables
        [Header("Audio Settings")]
        [SerializeField] private string audioClip;
 

        private ISignalManager signalManager;
        #endregion

        #region Methods
        public override async UniTask Execute(FTUEContext context)
        {

            try
            {

                    // Use the FeedbackManager's default audio playback
                    FeedbackManager.Instance.PlayAudioClipOneShot(audioClip);


                // Wait for the specified delay
                if (Delay > 0)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: context.Manager.GetCancellationToken());
                }

            }
            catch (OperationCanceledException)
            {
                Debug.Log("FTUE: Play audio action was cancelled.");
                throw;
            }
            catch (Exception ex)
            {
                Debug.LogError($"FTUE: Error playing audio - {ex.Message}");
                throw;
            }
        }

        #endregion
    }

}