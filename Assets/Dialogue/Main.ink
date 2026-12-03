// All of the game's dialogue. Each conversation is a knot, usually in its own file INCLUDEd below.
// A DialogueNPC starts its conversation by the knot's name (its Ink Knot field). This is the file to
// assign to the DialogueManager's Story field.
//
// How the game shows it:
// - Each line is one page of the dialogue box.
// - "#speaker: Name" after a line says who's talking. Lines without it are said by the character
//   being talked to. "#speaker:" with no name hides the name, for narration.
// - Put choice text in [square brackets]. Otherwise the game repeats it as a line once it's picked.
// - Variables (VAR) are shared by every conversation and remembered until the scene reloads.
// - Variables can also change the world: a StoryGate opens when its variable becomes true.
// - End a conversation with -> END.

INCLUDE TestNPC.ink
INCLUDE Guard.ink

// The story never runs from the top: conversations start at their knot.
-> DONE
