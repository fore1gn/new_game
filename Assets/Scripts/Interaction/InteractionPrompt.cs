using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Shows what pressing Interact would do while the player aims at something usable, for example
// "[E] Talk". The PlayerInteractor tells it what to show.
//
// Put this on a text object in a canvas in the scene (or on a parent of the text, such as a panel
// behind it). It hides this object while there is nothing to use, and shows it again when there is.
public class InteractionPrompt : MonoBehaviour
{
	[Tooltip("The text that shows the prompt. If empty, the first TMP text on this object or its children.")]
	[SerializeField] TMP_Text label;
	[Tooltip("How the prompt is written. {0} is the Interact key, {1} is what it does, like \"Talk\".")]
	[SerializeField] string format = "[{0}] {1}";

	bool _initialized;
	bool _visible;
	string _key;
	string _shownAction;

	void Awake()
	{
		Initialize();
		// Start hidden. Show() may be what activated this object, in which case it stays visible.
		if (!_visible)
			gameObject.SetActive(false);
	}

	public void Show(string action)
	{
		Initialize();
		_visible = true;
		if (action != _shownAction && label != null)
		{
			label.text = string.Format(format, _key, action);
			_shownAction = action;
		}
		if (!gameObject.activeSelf)
			gameObject.SetActive(true);
	}

	public void Hide()
	{
		_visible = false;
		if (gameObject.activeSelf)
			gameObject.SetActive(false);
	}

	// This object may start inactive, in which case Awake doesn't run until it's first shown.
	void Initialize()
	{
		if (_initialized)
			return;
		_initialized = true;

		if (label == null)
			label = GetComponentInChildren<TMP_Text>(true);
		if (label == null)
			Debug.LogError("InteractionPrompt: no TMP text to show the prompt in.", this);

		// The keyboard key, without the "Hold" the Interact action's interaction would add.
		_key = InputSystem.actions["Interact"].GetBindingDisplayString(
			InputBinding.DisplayStringOptions.DontIncludeInteractions, "Keyboard&Mouse");
	}
}
