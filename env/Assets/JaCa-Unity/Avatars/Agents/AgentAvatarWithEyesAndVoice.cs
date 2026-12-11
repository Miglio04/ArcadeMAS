using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using script.core.util;
using TMPro;
using UnityEngine;
using WebSocketSharp;

/// <summary>
/// Agent with a vision cone (child anchorVisionCone) and a speech balloon (Canvas/BaloonBg/BaloonTxt). It
/// handles only wsInitialization and walk; AgentAvatarSocial adds the other commands.
/// </summary>
public abstract class AgentAvatarWithEyesAndVoice : AgentAvatar
{
    protected GameObject avatarBody;
    protected GameObject avatarEyes;
    protected TextMeshProUGUI baloonText;

    private Dictionary<string, Action> messageHandlers;
    private Dictionary<string, Action<WsMessage>> messageHandlersWithMessage;
    
    // In Play mode finds the parts of the avatar, then registers the handlers and shows the message of each
    // walk in the balloon.
    protected override void Awake()
    {
        base.Awake();
        if (Application.IsPlaying(gameObject))
        {
            initializeAvatarWithEyes();
        }
        
        messageHandlers = new Dictionary<string, Action>
        {
            { MessageTypes.WsInitialization, HandleWsInitialization }
        };

        messageHandlersWithMessage = new Dictionary<string, Action<WsMessage>>
        {
            { MessageTypes.Walk, message => movementModel.HandleWalkMessage(message) }
        };

        movementModel.WalkStarted += OnWalkStarted;
    }
    
    // Finds body, eyes, name label and balloon among the children of the avatar.
    protected void initializeAvatarWithEyes()
    {
        // Retrieve avatar parts
        avatarBody = transform.Find("Body").gameObject;
        avatarEyes = transform.Find("anchorVisionCone").gameObject;

        // Find the TextMeshPro component in the children of the avatar
        nameTextMeshPro = transform.Find("avatarName").GetComponent<TextMeshPro>();
        nameTextMeshPro.text = name;

        // Initiating the baloon
        baloonText = gameObject.transform.Find("Canvas/BaloonBg/BaloonTxt").GetComponent<TextMeshProUGUI>();
        baloonText.text = "start";
    }


    // Shows the message of the walk in the balloon, on the main thread.
    protected void OnWalkStarted(string message)
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() => SetBaloonText(message));
    }
    
    // Text of the speech balloon.
    public void SetBaloonText(string message)
    {
        if(baloonText)
            baloonText.text = message;
    }

    // Turns the vision cone on or off.
    public void EnableDisableVisionCone(bool isActive)
    {
        avatarEyes.SetActive(isActive);
    }

    // Message from the mind: wsInitialization or walk.
    protected override void OnMessage(object sender, MessageEventArgs e)
    {
        string data = e.Data;
        print("Received message: " + data);
        WsMessage message = null;
        try
        {
            message = JsonConvert.DeserializeObject<WsMessage>(data);
            if (messageHandlers.TryGetValue(message.Type, out var handler))
            {
                handler.Invoke();
                return;
            }
            
            if (messageHandlersWithMessage.TryGetValue(message.Type, out var handlerWithMessage))
            {
                handlerWithMessage.Invoke(message);
                return;
            }
            
            Debug.LogError("Unknown message type for " + objInUse.name);
        }
        catch (Exception ex)
        {
            Debug.LogError("Error: " + ex.Message);
            Debug.LogError("Message could not be converted.");
        }
    }
    
    
    // The mind is connected.
    private void HandleWsInitialization()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            print("Connection established for " + objInUse.name);
        });
    }
}