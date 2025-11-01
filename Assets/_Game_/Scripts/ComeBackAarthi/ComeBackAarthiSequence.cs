using UnityEngine;

namespace Nukebox.Games.ComeBackAarthi
{
    public class ComeBackAarthiSequence :  MonoBehaviour
    {
        [SerializeField] private string displayName;
        [SerializeField] private string startAnimName;
        [SerializeField] private string exitAnimName;
        [SerializeField] private Sprite sequenceImg;
        [SerializeField] private string audioClip = "Ghanti";
        [SerializeField] private bool dontDisable;

        private Animator sequenceAnimator;

        public bool DontDisable => dontDisable;
        public string DisplayName => displayName;
        public Sprite SequenceImg => sequenceImg;

        public void Awake()
        {
            sequenceAnimator = GetComponent<Animator>();
        }

        public void EnableSequence()
        {
            gameObject.SetActive(true);
        }

        public void DisableSequence()
        {
            gameObject.SetActive(false);
        }


        public void TriggerEntryAnimation()
        {
            if (!string.IsNullOrEmpty(startAnimName))
                sequenceAnimator.SetTrigger(startAnimName);
        }

        public void TriggerExitAnimation()
        {
            if (!string.IsNullOrEmpty(exitAnimName))
                sequenceAnimator.SetTrigger(exitAnimName);
        }

        public void PlayAudio()
        {
            if (!string.IsNullOrEmpty(audioClip))
                FeedbackManager.Instance.PlayAudioClipOneShot(audioClip);
        }
    }
}
