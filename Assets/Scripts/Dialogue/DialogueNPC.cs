using UnityEngine;

// A character the player can talk to. Looking at it from close by shows the interaction prompt, and
// pressing Interact starts its conversation: a knot in the ink story the scene's DialogueManager runs.
//
// Put this on the character, which needs a collider (on it or a child) for the player to aim at.
public class DialogueNPC : MonoBehaviour, IInteractable
{
	[Tooltip("The character's name, shown as the speaker for lines with no #speaker tag.")]
	[SerializeField] string displayName = "Stranger";
	[Tooltip("The ink knot the conversation starts at, for example \"test_npc\".")]
	[SerializeField] string inkKnot = "";
	[Tooltip("What the interaction prompt says pressing Interact does.")]
	[SerializeField] string prompt = "Talk";

	public string InteractionPrompt => prompt;

	public void Interact()
	{
		if (DialogueManager.Instance == null)
		{
			Debug.LogError("DialogueNPC: there is no DialogueManager in the scene to run the conversation.", this);
			return;
		}
		DialogueManager.Instance.StartDialogue(inkKnot, displayName);
	}
}
