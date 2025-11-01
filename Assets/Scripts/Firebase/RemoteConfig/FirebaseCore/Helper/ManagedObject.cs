using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Nukebox.Games.Firebase.RemoteConfig.FirebaseCore
{
#if UNITY_EDITOR
	[InitializeOnLoad]
#endif
	public abstract class ManagedObject : ScriptableObject
	{
		public ManagedObject() : base() { }

		protected virtual void OnBegin() { }
		protected virtual void OnEnd() { }

#if UNITY_EDITOR
		private void OnEnable()
		{
			if (Application.isPlaying) OnBegin();
			EditorApplication.playModeStateChanged += OnPlayStateChange;
		}

		private void OnDisable()
		{
			if (Application.isPlaying) OnEnd();
			EditorApplication.playModeStateChanged -= OnPlayStateChange;
		}

		private void OnPlayStateChange(PlayModeStateChange state)
		{
			if (state == PlayModeStateChange.EnteredPlayMode)
			{
				OnBegin();
			}
			else if (state == PlayModeStateChange.ExitingPlayMode)
			{
				OnEnd();
			}
		}
#else
        private void OnEnable()
        {
            OnBegin();
        }

        private void OnDisable()
        {
            OnEnd();
        }
#endif
	}
}