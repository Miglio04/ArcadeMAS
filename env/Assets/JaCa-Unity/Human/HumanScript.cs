using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using Oculus.Voice;
#if PLATFORM_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Voice conversation of the VR user with a ChatBDI agent (the file is named HumanScript). Selecting an agent
/// with the XR interactor starts or ends the call; Wit.ai (Voice SDK) transcribes the speech, partial text
/// updates the agent, the full sentence is sent to the BDI mind, and keywords end the call ("goodbye", ...)
/// or cancel the text ("cancel", ...).
/// </summary>
public class VRGazeInteraction : MonoBehaviour
{
    [Header("Voice SDK")]
    public AppVoiceExperience appVoiceExperience;

    #region Internal State Variables
    private ChatBdiConversationScript talkingAgentScript;
    private bool imInConversation;

    // Words that end the call, and words that cancel the text typed so far.
    private string[] deactivationWords = { "goodbye", "bye", "see you", "farewell", "later" };
    private string[] cancelRequestWords = { "cancel", "stop", "nevermind", "forget it", "that's wrong", "wrong", "i didn't mean that" };
    #endregion

    // Asks for the microphone on Android and listens to the transcriptions of Wit.ai.
    void Start()
    {
        imInConversation = false;

        #if PLATFORM_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
        #endif

        if (appVoiceExperience != null)
        {
            appVoiceExperience.VoiceEvents.OnPartialTranscription.AddListener(OnTranscriptionDetected);
            appVoiceExperience.VoiceEvents.OnFullTranscription.AddListener(OnFullTranscriptionDetected);
            appVoiceExperience.VoiceEvents.OnError.AddListener((error, message) => Debug.LogError($"[VRGaze] Wit.ai Error: {error} - {message}"));
        }
        else
        {
            Debug.LogError("[VRGaze] appVoiceExperience not set in the Inspector!");
        }
    }

    // Stops listening to the transcriptions.
    private void OnDestroy()
    {
        if (appVoiceExperience != null && appVoiceExperience.VoiceEvents != null)
        {
            appVoiceExperience.VoiceEvents.OnPartialTranscription.RemoveListener(OnTranscriptionDetected);
            appVoiceExperience.VoiceEvents.OnFullTranscription.RemoveListener(OnFullTranscriptionDetected);
            appVoiceExperience.VoiceEvents.OnError.RemoveAllListeners();
        }
    }

    #region Interaction with the agent (through SelectEntered)
    // Select event of the XR interactor: starts the call with the selected agent (ending the current one), or
    // ends it if it is the same agent.
    public void ToggleConversation(SelectEnterEventArgs args)
    {
        ChatBdiConversationScript clickedAgent = args.interactableObject.transform.GetComponentInParent<ChatBdiConversationScript>();

        if (clickedAgent == null)
        {
            Debug.LogWarning("[VRGaze] No ChatBdiConversationScript found on the clicked object or its parents.");
            return;
        }

        if (!imInConversation || talkingAgentScript != clickedAgent)
        {
            if (imInConversation && talkingAgentScript != null)
            {
                DeactivateAgent();
            }

            talkingAgentScript = clickedAgent;
            ActivateAgent();
        }
        else
        {
            DeactivateAgent();
        }
    }

    // Starts the call and the microphone.
    private void ActivateAgent()
    {
        if (talkingAgentScript != null && !imInConversation)
        {
            imInConversation = true;
            talkingAgentScript.call();

            if (appVoiceExperience != null && !appVoiceExperience.Active)
            {
                appVoiceExperience.Activate();
            }
        }
    }

    // Ends the call and stops the microphone.
    private void DeactivateAgent()
    {
        if (talkingAgentScript != null && imInConversation)
        {
            imInConversation = false;
            talkingAgentScript.endCall();

            if (appVoiceExperience != null && appVoiceExperience.Active)
            {
                appVoiceExperience.Deactivate();
            }

            talkingAgentScript = null;
        }
    }

    /// <summary>
    /// Stops only the microphone (the conversation with the agent stays open),
    /// to call when the sentence of the user is over.
    /// </summary>
    private void StopListening()
    {
        if (appVoiceExperience != null && appVoiceExperience.Active)
        {
            appVoiceExperience.Deactivate();
        }
    }
    #endregion

    #region Voice logic and keywords
    // Partial transcription: end keyword, cancel keyword, or new text for the agent.
    public void OnTranscriptionDetected(string text)
    {
        if (!imInConversation || talkingAgentScript == null) return;

        if (VerifyEndKeyword(text))
        {
            DeactivateAgent();
        }
        else if (VerifyCancelRequest(text))
        {
            talkingAgentScript.CancelText();
        }
        else if (!string.IsNullOrWhiteSpace(text))
        {
            talkingAgentScript.updateText(text);
        }
    }

    /// <summary>
    /// Called when Wit.ai detects the end of the sentence (full transcription): the text is sent to the
    /// BDI mind and the microphone stops, without closing the conversation with the agent.
    /// </summary>
    public void OnFullTranscriptionDetected(string text)
    {
        OnTranscriptionDetected(text);

        if (imInConversation && talkingAgentScript != null && !VerifyEndKeyword(text) && !VerifyCancelRequest(text))
        {
            talkingAgentScript.sendToBDI();
        }

        if (imInConversation && !VerifyEndKeyword(text))
        {
            StopListening();
        }
    }

    // True if the text ends with an end keyword.
    private bool VerifyEndKeyword(string text)
    {
        string normalizedText = text.ToLower().Trim();
        foreach (string keyword in deactivationWords)
        {
            if (normalizedText.EndsWith(keyword)) return true;
        }
        return false;
    }

    // True if the text contains a cancel keyword.
    private bool VerifyCancelRequest(string text)
    {
        string normalizedText = text.ToLower().Trim();
        foreach (string keyword in cancelRequestWords)
        {
            if (normalizedText.Contains(keyword)) return true;
        }
        return false;
    }
    #endregion
}