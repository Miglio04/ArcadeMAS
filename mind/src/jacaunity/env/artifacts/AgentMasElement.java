package jacaunity.env.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementAgent;
import cartago.OPERATION;
import cartago.OpFeedbackParam;

/**
 * Agent artifact with a fixed small talk between two friends. Unity avatars set it as
 * JaCaMoAgentClassPath,
 * but the .jcm generator does not create agent artifacts at the moment, so it is not used.
 */
public class AgentMasElement extends AbstractMasElementAgent {

    // Reply to each line of the small talk.
    @Override
    @OPERATION
    public void processConversation(String content, OpFeedbackParam<String> replyContent) {

        switch (content) {
            case "Hi! How are you?" -> //Message sent from the agent who reached his friend
                    replyContent.set("How long! I'm fine and you?");
            case "How long! I'm fine and you?" -> replyContent.set("I'm fine thanks. See you next time!");
            case "I'm fine thanks. See you next time!", "Bye!!" -> replyContent.set("Bye!!");
        }

    }
}
