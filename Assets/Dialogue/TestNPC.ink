// The test capsule (NPC_test).

VAR met_test_npc = false
VAR promised_book = false

=== test_npc ===
{ met_test_npc:
    Oh, you're back.
    { promised_book: Any luck finding me something to read? }
- else:
    ~ met_test_npc = true
    Oh! Hello there. You're the first visitor I've had in ages.
    The capsule looks you up and down. #speaker:
}
- (questions)
// "*" choices can only be picked once, ever. "+" choices are always there.
* [Who are you?]
    Nobody important. Just a capsule, waiting for someone to give me a proper model.
    -> questions
* [What is this place?]
    Honestly? It's a test level. Don't tell anyone.
    -> questions
* [Can I help you with anything?]
    Hmm. Could you find me something to read? It gets very boring, standing here.
    ** [Sure, I'll keep an eye out.]
        ~ promised_book = true
        Really? Thank you!
    ** [Not really my thing.]
        Fair enough.
        The capsule looks a little disappointed. #speaker:
    -- -> questions
+ [Goodbye.]
    { promised_book: Don't forget my book! | See you around. }
    -> END
