using UnityEngine;
using TMPro;
using System;

/// <summary>
/// Conversation between the user (in VR) and this agent through ChatBDI. VRGazeInteraction highlights the
/// agent while the user looks at it, opens and closes the conversation and passes the words recognised by the
/// voice SDK; sendToBDI sends them to chatBdiConnetor as "@agent message", and the answer appears in the
/// canvas of the agent.
/// </summary>
public class ChatBdiConversationScript : MonoBehaviour
{
    #region Settings & References
    [Header("Visual Settings")]
    [SerializeField] private Color colorHighlight = Color.red; 
    
    [Header("User Interface")]
    public Canvas canvas;
    
    [Tooltip("The text component inside the Canvas. If left empty, it will be found automatically at start.")]
    [SerializeField] private TextMeshProUGUI textComponent;

    [Header("ChatBDI Bridge")]
    [Tooltip("Bridge used to send the spoken message to ChatBDI.")]
    [SerializeField] private chatBdiConnetor chatConnector;

    [Tooltip("ChatBDI receiver tag. If empty, the GameObject name is used.")]
    [SerializeField] private string receiverTag = "";

    #endregion

    #region Internal State Variables
    private Color originalColor;
    private Renderer myRenderer;
    private bool imObserved;
    private bool inConversation;
    private bool imWaithingForResponse;
    private string messageToSend = ""; // message to send to ChatBDI
    
    // Text shown when the conversation starts
    private readonly string startingText = "Hello, I am listening!"; 
    #endregion

    #region Unity Lifecycle (Awake)
    // Hides the canvas, finds the text, the ChatBDI connector and the colour of the agent.
    void Awake()
    {
        myRenderer = GetComponent<Renderer>();
        imObserved = false;
        inConversation = false;
        
        // Canvas set-up, if there is one
        if (canvas != null)
        {
            canvas.enabled = false;
            
            // The text component is looked for ONLY ONCE, at start-up
            if (textComponent == null)
            {
                textComponent = canvas.GetComponentInChildren<TextMeshProUGUI>();
            }
        }
        else
        {
            Debug.LogWarning("Warning: No Canvas assigned on " + gameObject.name);
        }

        if (chatConnector == null)
        {
            chatConnector = FindObjectOfType<chatBdiConnetor>();
        }
        
        // Original colour
        if (myRenderer != null)
        {
            originalColor = myRenderer.material.color;
        }
        else
        {
            Debug.LogWarning("Warning: No Renderer component found on " + gameObject.name);
        }

        if (textComponent != null)
        {
            textComponent.text = startingText;
        }
        else
        {
            Debug.LogWarning("Warning: No TextMeshProUGUI assigned or found for " + gameObject.name + ". Assign it in the Inspector or add one as a child of the Canvas.");
        }
    }
    #endregion

    #region Visual & Gaze Logic
    // Called by the VR ray when the user looks at the agent: highlights it.
    public void ActivateVisualClue()
    {
        imObserved = true;
        if (myRenderer != null && !inConversation)
        {
            myRenderer.material.color = colorHighlight;
        }
    }

    // Called by the VR ray when the user looks away: original colour.
    public void DeactivateVisualClue()
    {
        imObserved = false;
        if (myRenderer != null && !inConversation)
        {
            myRenderer.material.color = originalColor;
        }
    }

    // Out of the conversation, with the original colour.
    private void ResetState()
    {
        imObserved = false;
        inConversation = false;
        if (myRenderer != null)
        {
            myRenderer.material.color = originalColor;
        }
    }
    #endregion

    #region Conversation Logic (Called by VRGazeInteraction)
    // Starts the conversation: green agent and canvas visible.
    public void call()
    {
        inConversation = true;
        Debug.Log("Agent activated: " + gameObject.name);

        if (myRenderer != null)
        {
            myRenderer.material.color = Color.green; // colour of an active conversation
        }

        if (canvas != null && textComponent != null)
        {
            canvas.enabled = true;
            // At the start of the conversation the text is always the same.
            // If an answer is pending, updateTextFromBDI will replace it.
            textComponent.text = imWaithingForResponse ? "still thinking..." : startingText;
        }
    }

    // Ends the conversation and hides the canvas.
    public void endCall()
    {
        ResetState();
        if (canvas != null)
        {
            canvas.enabled = false;
        }
        Debug.Log("Agent call ended: " + gameObject.name);
    }

    // Words recognised by the voice SDK: they replace the message to send and are shown.
    public void updateText(string text)
    {
        if (inConversation && !imWaithingForResponse && textComponent != null)
        {
            messageToSend = text; // replaces, does not append
            textComponent.text = "you said: " + messageToSend.Trim();
        }
    }

    // Sends the message to ChatBDI as "@<receiver> <message>" and waits for the answer.
    public void sendToBDI()
    {
        if (string.IsNullOrWhiteSpace(messageToSend))
        {
            Debug.Log("Empty message, not sending to BDI");
            return;
        }

        string targetAgent = GetReceiverTag();
        string spokenMessage = $"@{targetAgent} {messageToSend.Trim()}";

        if (chatConnector == null)
        {
            Debug.LogWarning("No ChatBDI connector found for " + gameObject.name + ". Message not sent.");
            return;
        }

        chatConnector.SendMessageToServer(targetAgent, spokenMessage);
        messageToSend = ""; // clears the message after sending it
        imWaithingForResponse = true; // waiting for the answer of ChatBDI
        if (textComponent != null)
        {
            textComponent.text = "im thinking..."; // shows that an answer is pending
        }
    }

    // Answer of ChatBDI (from chatBdiConnetor), shown only if one was pending.
    public void updateTextFromBDI(string text)
    {
        // No text component: nothing to show
        if (textComponent == null) return; 
        if (imWaithingForResponse)
        {
            textComponent.text = "BDI says: " + text; // shows the answer of ChatBDI
            imWaithingForResponse = false; // no answer pending any more
        }
        
    }

    // Clears the message and shows the starting text again.
    public void CancelText()
    {
        messageToSend = ""; // clears the message to send
        if (textComponent != null)
        {
            textComponent.text = startingText; // back to the starting text
        }
    }

    // Name of the ChatBDI agent: receiverTag, or the name of the GameObject.
    private string GetReceiverTag()
    {
        return string.IsNullOrWhiteSpace(receiverTag) ? gameObject.name : receiverTag.Trim();
    }
    #endregion
}