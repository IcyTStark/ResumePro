using UnityEngine;

namespace Nukebox.Input
{
	public class GameUIInteractionBlockManager : Singleton<GameUIInteractionBlockManager>
	{
		[SerializeField] protected GameObject interactionBlocker;

		public bool IsUiBlockerOn { get; private set; }

		public void BlockUnblockInteraction(bool block)
		{
			IsUiBlockerOn = block;
			interactionBlocker.SetActive(block);
		}
	}
}
