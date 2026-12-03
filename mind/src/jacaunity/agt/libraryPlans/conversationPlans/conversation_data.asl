// Answers used by the conversation plans: ans(Message, Mood, Answer). The agent answers Message with
// Answer, shown with the facial expression Mood; "Bye" ends the conversation.

/*ans("Hello", _, "Hello! How are you?").
ans("Hello! How are you?", happy, "I'm fine thanks!").
ans("Hello! How are you?", sad, "It's a bad day...").*/

ans("Hello", _, "Hello! How are you?").
ans("Hello! How are you?", happiness, "I'm fine thanks!").
ans("Hello! How are you?", sadness, "It's a bad day...").
ans(_, _, "Bye").