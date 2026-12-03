// The guard at the gate (NPC_guard). Picking "Open the gates." sets gates_open, and the gate
// (pCube112, which has a StoryGate watching gates_open) rises as the guard answers.

VAR gates_open = false

=== guard ===
{ gates_open:
    The gates are open. Go on through.
    -> END
}
Halt. What do you want?
+ [Open the gates.]
    ~ gates_open = true
    Very well. Opening the gates.
    -> END
+ [Nothing. Goodbye.]
    Then move along.
    -> END
