// Game-wide state that gameplay scripts check before acting on input.
public static class GameState
{
	// True while the player shouldn't control their character: the pause menu, a conversation or the
	// inventory is open. Scripts that read gameplay input (moving, looking, shooting, using things)
	// should ignore it while this is true.
	//
	// The pause menu also stops time, so scripts that only need to stop while paused (enemies, for
	// example) should keep checking PauseMenu.isMenuOpen instead. Conversations and the inventory
	// don't stop time.
	public static bool InputBlocked => PauseMenu.isMenuOpen || DialogueManager.IsOpen || InventoryMenu.IsOpen;
}
