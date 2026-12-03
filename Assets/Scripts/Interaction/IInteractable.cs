// Something the player can use by looking at it and pressing Interact, like a character to talk to.
//
// Put the component that implements this on the object with the collider, or on one of its parents.
// The PlayerInteractor finds it by aiming at the collider, and shows InteractionPrompt on screen
// (for example "[E] Talk") while the player aims at it from within reach.
public interface IInteractable
{
	// What pressing Interact does, shown after the key in the prompt. For example "Talk" or "Open".
	string InteractionPrompt { get; }

	// Called when the player presses Interact while aiming at this.
	void Interact();
}
