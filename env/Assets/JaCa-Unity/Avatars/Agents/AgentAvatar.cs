using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using JaCa_Unity.Core.Types;
using script.core.util;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using WebSocketSharp;

/// <summary>
/// Body of a JaCaMo agent. Its WebSocket server receives the commands of the mind (VesnaAgent) and
/// SendMessageToJaCaMoBrain sends perceptions back. The Inspector fields (agent type, beliefs, focused
/// artifacts, goals, movement model) are written in the .jcm file at Play. This class handles only
/// wsInitialization and walk; subclasses add the other commands.
/// </summary>
public abstract class AgentAvatar : AbstractMasElement
{
    [SerializeField, ConstantId("AgentType")] public string agentType; 
    public AgentBeliefs agentBeliefs;
    public GameObject[] focusedArtifacts;
    [SerializeField, ConstantId("GoalType")] public List<string> goals;
    public MovementModel movementModel;
    protected TextMeshPro nameTextMeshPro;
    protected NavMeshAgent agent;
    
    private Dictionary<string, Action> messageHandlers;
    private Dictionary<string, Action<WsMessage>> messageHandlersWithMessage;

    // Creates the WebSocket channel, finds the components of the avatar, writes the name above it and
    // registers the message handlers.
    protected virtual void Awake()
    {
        initializeWebSocketConnection(OnMessage);
        // Find the TextMeshPro component in the children of the avatar
        nameTextMeshPro = GetComponentInChildren<TextMeshPro>();
        agent = GetComponent<NavMeshAgent>();
        movementModel = GetComponent<MovementModel>();
        agentBeliefs = GetComponent<AgentBeliefs>();

        // Check if we found the TextMeshPro component
        if (nameTextMeshPro != null)
        {
            // Set the text of the TextMeshPro to the avatar's name
            nameTextMeshPro.text = name;
        }
        else
        {
            Debug.LogWarning("TextMeshPro component not found in the avatar's children.");
        }

        messageHandlers = new Dictionary<string, Action>
        {
            { MessageTypes.WsInitialization, HandleWsInitialization }
        };

        messageHandlersWithMessage = new Dictionary<string, Action<WsMessage>>
        {
            { MessageTypes.Walk, message => movementModel.HandleWalkMessage(message) }
        };
    }
    
    // Puts the artifact in the hand of the avatar (child Body/artifactHolder).
    protected void HandleArtifactGrab(GameObject artifact)
    {
        if (artifact != null)
        {
            var artifactSocket = transform.Find("Body/artifactHolder");
            artifact.transform.SetParent(artifactSocket);
            
            artifact.transform.localPosition = Vector3.zero; // Reset position to the socket's position
            artifact.transform.localRotation = Quaternion.identity; // Reset rotation to the socket's rotation
            
            print("Holding artifact: " + artifact.name);
        }
        else
        {
            print("No artifact to hold.");
        }
    }
    
    // Puts the artifact down on the snap point, on top of its collider and with its rotation.
    protected void HandleArtifactRelease(GameObject artifact, GameObject snapPoint)
    {
        if (artifact != null && snapPoint != null)
        {
            artifact.transform.SetParent(null); // Detach from avatar
            
            var surfaceCollider = snapPoint.GetComponent<Collider>();
            var movingRenderer = artifact.GetComponent<Renderer>();
            
            var newPos = snapPoint.transform.position; // XZ position of snap point
            var surfaceTopY = surfaceCollider.bounds.max.y;
            var movingBottomY = movingRenderer.bounds.min.y;
            var yOffset = surfaceTopY - movingBottomY;

            newPos.y += yOffset;
            artifact.transform.position = newPos;
            artifact.transform.rotation = snapPoint.transform.rotation;
            
            print("Released artifact: " + artifact.name + " to snap point: " + snapPoint.name);
        }
        else
        {
            print("No artifact to release or no snap point provided.");
        }
    }

    // Read by the .jcm generator. It is not linked to the focusedArtifacts field of the Inspector.
    public GameObject[] FocusedArtifacts
    {
        get;
        set;
    }

    public virtual AgentBeliefs AgentBeliefs => agentBeliefs;

    public string AgentType => agentType;

    public List<string> Goals => goals;
    

    // Java class of the agent artifact of the avatar. Set by the subclasses but not used at the moment.
    public string JaCaMoAgentClassPath { get; set; }

    // Sends a message (JSON) to the mind of the agent.
    public void SendMessageToJaCaMoBrain( string message )
    {
        wsChannel.sendMessage(message);
    }


    // Message from the mind: the handler is chosen by the type of the WsMessage.
    protected virtual void OnMessage(object sender, MessageEventArgs e)
    {
        var data = e.Data;
        print("Received message: " + data);
        try
        {
            var message = JsonConvert.DeserializeObject<WsMessage>(data);
            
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
        catch (Exception)
        {
            print(data);
            Debug.LogError("Message could not be converted.");
        }
    }
    
    private void HandleWsInitialization()
    {
        print("Connection established for " + objInUse.name);
    }

    // Friends and neutral agents, from the AgentBeliefs of the avatar.
    public bool IsAgentFriend(string agentName) => 
        AgentBeliefs != null && AgentBeliefs.Friends.ContainsKey(agentName);
    
    public bool IsAgentNeutral(string agentName) => 
        AgentBeliefs != null && AgentBeliefs.Neutrals.ContainsKey(agentName);

    public GameObject GetFriend(string agentName)
    {
        AgentBeliefs.Friends.TryGetValue(agentName, out var friend);
        return friend;
    }
    
    public GameObject GetNeutral(string agentName)
    {
        AgentBeliefs.Neutrals.TryGetValue(agentName, out var neutral);
        return neutral;
    }

    
    // Walks to destination and then turns towards targetRotation, without going through JaCaMo.
    public void MoveAndRotateTowardsTarget(GameObject destination, string targetRotation)
    {
        movementModel.MoveAndRotateTowardsTarget(destination.name, targetRotation);
    }
}