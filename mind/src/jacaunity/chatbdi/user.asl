// Agent "user" of ChatBDI: the human user who talks to the agents through the chat.
// Unity declares it in the .jcm file (ChatBDIConfigurator) with ag-arch jacaunity.chatbdi.Interpreter.
// It has no beliefs or plans: the Interpreter sends the user's messages to the agents and,
// in checkMail, takes the answers from the mailbox, translates them and shows them in the chat.
