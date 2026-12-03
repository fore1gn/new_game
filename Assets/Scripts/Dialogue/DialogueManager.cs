using System;
using System.Collections.Generic;
using Ink.Runtime;
using Ink.UnityIntegration;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Runs conversations written in ink (https://www.inklestudios.com/ink/) and shows them in the
// dialogue box.
//
// Setup: put this on the dialogue canvas, or on any object that stays active (not on the dialogue box
// itself, which it hides), then assign the main .ink file and the parts of the dialogue box below.
//
// Every conversation is a knot in that one story, and something starts it with
// DialogueManager.Instance.StartDialogue("knot_name"), as DialogueNPC does. Because all conversations
// share one story, ink variables (what the player has said and done) are remembered across characters
// for as long as the scene stays loaded. Game code can read and set them through Story.variablesState.
//
// How the story is shown (see Assets/Dialogue/Main.ink):
// - Each line of text is one page. Interact, Jump or Attack (E, Space, left click or Enter) finishes
//   typing it out, and then goes on to the next.
// - "#speaker: Name" after a line names who says it. Lines without it use the name the conversation
//   was started with (the NPC's). "#speaker:" with no name hides the name, for narration.
// - Choices become buttons. The player clicks one or presses its number key. A gamepad or the arrow
//   keys can pick one too.
//
// While a conversation is open the player can't move, look around or shoot (see GameState), but time
// keeps running.
public class DialogueManager : MonoBehaviour
{
	public static DialogueManager Instance { get; private set; }

	// True while a conversation is on screen, and for the rest of the frame it closes in, so the press
	// that closes it doesn't also make the player jump, shoot or start the conversation again.
	public static bool IsOpen => Instance != null && (Instance._isOpen || Instance._closedFrame == Time.frameCount);

	[Header("Story")]
	[Tooltip("The main .ink file. Every conversation is a knot in it, or in a file it INCLUDEs.")]
	[SerializeField] InkFile story;

	[Header("Dialogue box")]
	[Tooltip("The dialogue box. Shown while a conversation is open, hidden otherwise. Can't be the object this component is on.")]
	[SerializeField] GameObject dialogueBox;
	[Tooltip("Shows the line being said.")]
	[SerializeField] TMP_Text lineText;
	[Tooltip("Optional. Shows who is speaking.")]
	[SerializeField] TMP_Text speakerText;
	[Tooltip("Optional. Hidden when a line has no speaker, for example the name plate behind the speaker text.")]
	[SerializeField] GameObject speakerBox;
	[Tooltip("Optional. Shown when the line has finished typing out and the player can go on, for example an arrow.")]
	[SerializeField] GameObject continueIndicator;

	[Header("Choices")]
	[Tooltip("Where choice buttons go. Hidden while there are no choices, unless it also holds the line text. A Vertical Layout Group on it lines the buttons up.")]
	[SerializeField] Transform choicesContainer;
	[Tooltip("A button with a TMP text on it or its children: a prefab, or a hidden template in the scene. One copy is made per choice.")]
	[SerializeField] Button choiceButtonPrefab;
	[Tooltip("Put each choice's number in front of it, like \"1. Who are you?\". The number keys pick choices either way.")]
	[SerializeField] bool numberChoices = true;

	[Header("Typing")]
	[Tooltip("How fast lines type out, in characters per second. 0 shows each line at once.")]
	[SerializeField, Min(0f)] float charactersPerSecond = 40f;

	// TextMeshPro's own default: no limit on how many characters show.
	const int AllCharacters = 99999;

	// The running story, or null if none is assigned or it didn't compile.
	public Story Story => _story;

	Story _story;
	InputAction[] _advanceActions;
	readonly List<Button> _choiceButtons = new List<Button>();
	bool _hideChoicesContainer;
	string _defaultSpeaker = "";
	bool _isOpen;
	bool _showingChoices;
	bool _typing;
	float _typedCharacters;
	int _lineLength;
	int _openedFrame = -1;
	int _closedFrame = -1;
	int _choseFrame = -1;

	void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Debug.LogError("DialogueManager: there is already one in the scene, so this one does nothing.", this);
			enabled = false;
			return;
		}
		Instance = this;

		if (dialogueBox == null || lineText == null)
		{
			Debug.LogError("DialogueManager: assign the Dialogue Box and the Line Text.", this);
			enabled = false;
			return;
		}
		if (dialogueBox == gameObject)
			Debug.LogError("DialogueManager: put this component on a parent of the dialogue box, not on the box itself. Hiding the box would stop this component too.", this);

		if (story == null)
			Debug.LogError("DialogueManager: no story assigned. Assign the main .ink file.", this);
		else if (!story.isCompiled)
			Debug.LogError($"DialogueManager: {story.name}.ink has compile errors. Select it to see them.", story);
		else
		{
			_story = new Story(story.storyJson);
			_story.onError += OnInkError;
		}

		_advanceActions = new[] { InputSystem.actions["Interact"], InputSystem.actions["Jump"], InputSystem.actions["Attack"] };

		// Don't hide the choices container if the line text is in it (for example if it's the box itself).
		_hideChoicesContainer = choicesContainer != null && !lineText.transform.IsChildOf(choicesContainer);
		// A template button kept in the scene stays hidden; only its copies show.
		if (choiceButtonPrefab != null && choiceButtonPrefab.gameObject.scene.IsValid())
			choiceButtonPrefab.gameObject.SetActive(false);

		dialogueBox.SetActive(false);
		ClearChoices();
		if (continueIndicator != null)
			continueIndicator.SetActive(false);
	}

	void OnDestroy()
	{
		if (Instance == this)
			Instance = null;
	}

	// Starts the conversation at the given knot (or "knot.stitch"). speaker is the name shown for lines
	// without a #speaker tag, usually the character being talked to. Returns false if it couldn't start,
	// for example because a conversation is already open or there is no knot with that name.
	public bool StartDialogue(string knot, string speaker = "")
	{
		if (_isOpen || !enabled)
			return false;
		if (_story == null)
		{
			Debug.LogError("DialogueManager: there is no story to play. Check the Story field and the console for ink errors.", this);
			return false;
		}
		if (string.IsNullOrWhiteSpace(knot))
		{
			Debug.LogError("DialogueManager: no knot given to start the conversation at.", this);
			return false;
		}

		try
		{
			_story.ChoosePathString(knot.Trim());
		}
		catch (Exception e)
		{
			Debug.LogError($"DialogueManager: can't start the conversation \"{knot}\". Is there a knot with that name? ({e.Message})", this);
			return false;
		}

		_defaultSpeaker = speaker ?? "";
		_isOpen = true;
		_openedFrame = Time.frameCount;
		lineText.text = "";
		dialogueBox.SetActive(true);
		ShowNextLine();
		return true;
	}

	// Closes the conversation where it is. The next StartDialogue starts afresh at its knot.
	public void EndDialogue()
	{
		if (!_isOpen)
			return;

		ClearChoices();
		_typing = false;
		_isOpen = false;
		_closedFrame = Time.frameCount;
		dialogueBox.SetActive(false);
		if (continueIndicator != null)
			continueIndicator.SetActive(false);

		// Back to play: the camera follows the mouse again.
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	void Update()
	{
		// While paused the pause menu has the cursor and the input.
		if (!_isOpen || PauseMenu.isMenuOpen)
			return;

		// Time doesn't stop for conversations, so the player can die in one.
		if (Player._isRespawning)
		{
			EndDialogue();
			return;
		}

		UpdateCursor();

		if (_typing)
		{
			_typedCharacters += charactersPerSecond * Time.unscaledDeltaTime;
			if (_typedCharacters >= _lineLength)
				FinishTyping();
			else
				lineText.maxVisibleCharacters = (int)_typedCharacters;
		}

		// The press that opened the conversation, or that picked a choice, doesn't also go on.
		if (Time.frameCount == _openedFrame || Time.frameCount == _choseFrame)
			return;

		if (_showingChoices)
		{
			int number = PressedNumberKey();
			if (number >= 0 && number < _choiceButtons.Count)
				Choose(number);
		}
		else if (AdvancePressed())
		{
			if (_typing)
				FinishTyping();
			else
				ShowNextLine();
		}
	}

	// Shows the story's next line of text, or its choices, or closes the conversation when it has ended.
	void ShowNextLine()
	{
		ClearChoices();

		// Skip lines with no text, such as ones that only run logic.
		while (_story.canContinue)
		{
			string line = _story.Continue().Trim();
			if (line.Length > 0)
			{
				ShowLine(line, _story.currentTags);
				return;
			}
		}

		// Choices with no new line before them, like after "-> hub", go under the line already showing.
		if (_story.currentChoices.Count > 0)
			ShowChoices();
		else
			EndDialogue();
	}

	void ShowLine(string text, List<string> tags)
	{
		string speaker = SpeakerOf(tags);
		if (speakerText != null)
			speakerText.text = speaker;
		if (speakerBox != null)
			speakerBox.SetActive(speaker.Length > 0);
		if (continueIndicator != null)
			continueIndicator.SetActive(false);

		lineText.text = text;
		lineText.maxVisibleCharacters = AllCharacters;
		lineText.ForceMeshUpdate();
		_lineLength = lineText.textInfo.characterCount; // without rich text tags

		if (charactersPerSecond <= 0f || _lineLength == 0)
		{
			FinishTyping();
			return;
		}
		_typing = true;
		_typedCharacters = 0f;
		lineText.maxVisibleCharacters = 0;
	}

	void FinishTyping()
	{
		_typing = false;
		lineText.maxVisibleCharacters = AllCharacters;

		// Choices that go with this line show once it has typed out.
		if (!_story.canContinue && _story.currentChoices.Count > 0)
			ShowChoices();
		else if (continueIndicator != null)
			continueIndicator.SetActive(true);
	}

	// The name from the line's "#speaker:" tag, or the conversation's default speaker if it has none.
	string SpeakerOf(List<string> tags)
	{
		if (tags != null)
		{
			foreach (string tag in tags)
			{
				int colon = tag.IndexOf(':');
				if (colon >= 0 && tag.Substring(0, colon).Trim().Equals("speaker", StringComparison.OrdinalIgnoreCase))
					return tag.Substring(colon + 1).Trim();
			}
		}
		return _defaultSpeaker;
	}

	void ShowChoices()
	{
		if (choicesContainer == null || choiceButtonPrefab == null)
		{
			Debug.LogError("DialogueManager: the story has choices here, but the Choices Container or the Choice Button Prefab isn't assigned.", this);
			EndDialogue();
			return;
		}

		if (continueIndicator != null)
			continueIndicator.SetActive(false);

		List<Choice> choices = _story.currentChoices;
		for (int i = 0; i < choices.Count; i++)
		{
			Button button = Instantiate(choiceButtonPrefab, choicesContainer);
			button.gameObject.SetActive(true);
			TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
			if (label != null)
				label.text = numberChoices ? $"{i + 1}. {choices[i].text}" : choices[i].text;
			else
				Debug.LogWarning("DialogueManager: the choice button has no TMP text to show the choice in.", choiceButtonPrefab);

			int index = i;
			button.onClick.AddListener(() => Choose(index));
			_choiceButtons.Add(button);
		}

		if (_hideChoicesContainer)
			choicesContainer.gameObject.SetActive(true);
		_showingChoices = true;
		UpdateCursor();

		// Select the first choice so a gamepad or the arrow keys can pick one.
		if (EventSystem.current != null && _choiceButtons.Count > 0)
			EventSystem.current.SetSelectedGameObject(_choiceButtons[0].gameObject);
	}

	void Choose(int index)
	{
		if (!_showingChoices || PauseMenu.isMenuOpen)
			return;

		_choseFrame = Time.frameCount;
		_story.ChooseChoiceIndex(index);
		ShowNextLine();
	}

	void ClearChoices()
	{
		EventSystem eventSystem = EventSystem.current;
		foreach (Button button in _choiceButtons)
		{
			if (button == null)
				continue;
			if (eventSystem != null && eventSystem.currentSelectedGameObject == button.gameObject)
				eventSystem.SetSelectedGameObject(null);
			// Hide it now so the layout ignores it; Destroy only happens at the end of the frame.
			button.gameObject.SetActive(false);
			Destroy(button.gameObject);
		}
		_choiceButtons.Clear();
		_showingChoices = false;

		if (_hideChoicesContainer)
			choicesContainer.gameObject.SetActive(false);
	}

	// The cursor is free while there are choices to click, and locked otherwise, as in play. This runs
	// every frame because closing the pause menu locks the cursor again.
	void UpdateCursor()
	{
		bool free = _showingChoices;
		CursorLockMode lockMode = free ? CursorLockMode.None : CursorLockMode.Locked;
		if (Cursor.lockState != lockMode)
			Cursor.lockState = lockMode;
		if (Cursor.visible != free)
			Cursor.visible = free;
	}

	bool AdvancePressed()
	{
		foreach (InputAction action in _advanceActions)
		{
			if (action.WasPressedThisFrame())
				return true;
		}
		return false;
	}

	// 0 for the 1 key, up to 8 for the 9 key (on the number row or the numpad), or -1 for none.
	static int PressedNumberKey()
	{
		Keyboard keyboard = Keyboard.current;
		if (keyboard == null)
			return -1;
		for (int i = 0; i < 9; i++)
		{
			if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
				return i;
		}
		return -1;
	}

	void OnInkError(string message, Ink.ErrorType type)
	{
		if (type == Ink.ErrorType.Error)
			Debug.LogError("Ink: " + message, this);
		else
			Debug.LogWarning("Ink: " + message, this);
	}
}
