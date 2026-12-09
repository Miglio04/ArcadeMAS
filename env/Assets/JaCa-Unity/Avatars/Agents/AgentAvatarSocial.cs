using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using script.core.model.io;
using script.core.util;
using UnityEngine;
using WebSocketSharp;

/// <summary>
/// Agent that walks, talks and handles objects: it handles all the commands of the mind (walk, stop, rotate,
/// say, grab, release), drives the animations and the facial expressions, and joins conversations
/// (AgentConversation, ConversationRules). Walking towards a friend or a neutral agent starts a conversation
/// with it.
/// </summary>
[RequireComponent(typeof(AgentConversation))]
public class AgentAvatarSocial : AgentAvatarWithEyesAndVoice
{
    protected AvatarAnimationController animationController;
    protected AvatarFACS avatarEmotions;

    
    [NonSerialized]
    private AgentConversation _agentConversation;
    
    private Dictionary<string, Action> messageHandlers;
    private Dictionary<string, Func<WsMessage, Task>> asyncMessageHandlers;
    private Dictionary<string, Action<WsMessage>> messageHandlersWithMessage;

    // Finds the components and registers the handlers of the commands and of the movement events.
    protected override void Awake()
    {
        base.Awake();
        movementModel = GetComponent<MovementModel>();
        animationController = GetComponentInChildren<AvatarAnimationController>();
        avatarEmotions = GetComponentInChildren<AvatarFACS>();
        _agentConversation = GetComponent<AgentConversation>();
        
        messageHandlers = new Dictionary<string, Action>
        {
            {MessageTypes.WsInitialization,  HandleConnectionMessage},
            {MessageTypes.Stop,  HandleAgentStop},
        };

        asyncMessageHandlers = new Dictionary<string, Func<WsMessage, Task>>
        {
            { MessageTypes.Walk, HandleWalkMessage }
        };

        messageHandlersWithMessage = new Dictionary<string, Action<WsMessage>>
        {
            {MessageTypes.Rotate, HandleAgentRotate},
            {MessageTypes.Say, HandleAgentSay},
            {MessageTypes.Grab, HandleAgentGrab},
            {MessageTypes.Release, HandleAgentRelease}
        };

        EventSetup();
    }

    // Unsubscribes from the movement events.
    protected void OnDestroy()
    {
        EventDestroy();
    }

    // Subscribes to the events of the movement model.
    protected virtual void EventSetup()
    {
        movementModel.WalkStarted += OnWalkStarted;
        movementModel.WalkingTowardsFriendStarted += OnWalkingTowardsFriendStarted;
        movementModel.WalkingTowardsNonFriendStarted += OnWalkingTowardsNonFriendStarted;
        movementModel.TargetedWalkStarted += OnTargetedWalkStarted;
        movementModel.RandomWalkStarted += OnRandomWalkStarted;
        movementModel.DestinationReached += OnDestinationReached;
        movementModel.TurningTowardsTarget += OnTurningTowardsTarget;
        movementModel.TurnedTowardsTarget += OnDestinationReached;
    }

    protected virtual void EventDestroy()
    {
        movementModel.WalkStarted -= OnWalkStarted;
        movementModel.WalkingTowardsFriendStarted -= OnWalkingTowardsFriendStarted;
        movementModel.WalkingTowardsNonFriendStarted -= OnWalkingTowardsNonFriendStarted;
        movementModel.TargetedWalkStarted -= OnTargetedWalkStarted;
        movementModel.RandomWalkStarted -= OnRandomWalkStarted;
        movementModel.DestinationReached -= OnDestinationReached;
        movementModel.TurningTowardsTarget -= OnTurningTowardsTarget;
        movementModel.TurnedTowardsTarget -= OnDestinationReached;
    }
    
    
    #region WalkEvents
    
    // Shows the message in the balloon and starts the walk animation.
    private new void OnWalkStarted(string message)
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() => SetBaloonText(message));
        if (animationController != null)
        {
            animationController.EndSay();
            animationController.SetAnimationState("walk"); // or "stop"
        }
    }

    // The vision cone is off while walking to a target.
    private void OnTargetedWalkStarted()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() => EnableDisableVisionCone(false));
    }

    // When the agent reaches the friend or the other agent, tells the mind reached(friend, ...) or
    // reached(place, ...).
    private void OnWalkingTowardsFriendStarted(string target)
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
            StartCoroutine(
                WaitUntilReachedTarget(target, true)
            ));
    }

    private void OnWalkingTowardsNonFriendStarted(string target) => UnityMainThreadDispatcher.Instance().Enqueue(() =>
        StartCoroutine(
        WaitUntilReachedTarget(target)
        ));

    // During a random walk the vision cone turns on again after 4 seconds.
    private void OnRandomWalkStarted()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            EnableDisableVisionCone(false);
            StartCoroutine(ActivateVisionCone());
        });
    }

    // Stop animation, also at the end of a rotation.
    private void OnDestinationReached()
    {
        Debug.Log($"Agent {name} has reached destination.");
        if (animationController != null)
        {
            animationController.EndTurn();
            animationController.SetAnimationState("stop");
        }
    }

    // Turn animation.
    private void OnTurningTowardsTarget()
    {
        if (animationController != null)
            animationController.SetAnimationState("turn");
    }
    
    
    #endregion
    
    // Waits until the NavMeshAgent has stopped, then tells the mind reached_friend or reached_destination.
    protected IEnumerator WaitUntilReachedTarget(string target, bool isFriend = false)
    {
        
        // Wait until the agent has a path and is not moving
        yield return new WaitUntil(() =>
            !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance &&
            (!agent.hasPath || agent.velocity.sqrMagnitude == 0f)
        );
        
        Debug.Log($"Agent has reached his {(isFriend ? "friend" : "target")}.");
        var messageType = isFriend ? "reached_friend" : "reached_destination";
        var jacamoJsonString = UnityJacamoIntegrationUtil
            .CreateAndConvertJacamoMessageIntoJsonString("destinationReached", null,
                messageType, null, target);
        SendMessageToJaCaMoBrain(jacamoJsonString);
    }

    // Turns the vision cone on after 4 seconds.
    protected IEnumerator ActivateVisionCone()
    {
        yield return new WaitForSeconds(4.0f);
        EnableDisableVisionCone(true);
    }

    // Message from the mind: handlers without data, with data, and the asynchronous walk handler.
    protected override void OnMessage(object sender, MessageEventArgs e)
    {
        var data = e.Data;
        print("Received message: " + data);
        try
        {
            var message = JsonConvert.DeserializeObject<WsMessage>(data);
            print("Received Message Type: " + message.Type);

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

            if (asyncMessageHandlers.TryGetValue(message.Type, out var asyncHandler))
            {
                _ = asyncHandler.Invoke(message);
                return;
            }
            
            print($"Unknown message type for {objInUse.name}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error: {ex.Message}" );
            Debug.LogError($"StackTrace: {ex.StackTrace}");
            Debug.LogError("Message could not be converted.");
        }
    }
    
    #region Handlers
    
        // say: shows the message in the balloon and sets the facial expression of the emotion. avatarEmotions
        // is not checked for null.
        private void HandleAgentSay(WsMessage message)
    {
        var saysData = message.Data.ToObject<SaysData>();
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            HandleSpeechBalloon(saysData.Msg); 
            string emotion = saysData.Emotion?.Trim().Trim('"').ToLowerInvariant();
            avatarEmotions.Set(emotion);
        });
    }

    // grab: takes the object named in the message.
    private void HandleAgentGrab(WsMessage message)
    {
        print("Agent needs to grab an artifact.");
        var grabData = message.Data.ToObject<GrabData>();
        UnityMainThreadDispatcher.Instance().Enqueue( () => { HandleArtifactGrab(grabData); } );
    }
    
    // release: puts the object down on the snap point named in the message.
    private void HandleAgentRelease(WsMessage message)
    {
        print("Agent needs to release an artifact.");
        var releaseData = message.Data.ToObject<ReleaseData>();
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            var artifact = GameObject.Find(releaseData.ArtifactName.Trim('"'));
            var snapPoint = GameObject.Find(releaseData.SnapPointName.Trim('"'));
            HandleArtifactRelease(artifact, snapPoint);
        });
    }

    // If the target is a friend or a neutral agent, starts or joins a conversation with it
    // (ConversationRules) and walks to the conversation instead. Returns (walk now?, target is an agent?):
    // false when FFormation moves the agent.
    private (bool, bool) RedirectForConversationAndTarget(ref WalkData data)
    {
        GameObject targetObj = null;
        if (IsAgentFriend(data.Target))
            targetObj = GetFriend(data.Target);
        else if (IsAgentNeutral(data.Target))
            targetObj = GetNeutral(data.Target);

        Debug.Log($"Agent {name} has received message to move towards {data.Target}," +
                  $" is Agent {targetObj != null}");

        if (targetObj)
        {
            var targetConversation = targetObj.GetComponent<AgentConversation>();

            if (!targetConversation)
            {
                Debug.Log($"Agent {name} is moving towards {data.Target}, is Agent {true}");
                return (true, true);// The other agent doesn't have a conversation component: just move to it
            }

            GameObject convObj = ConversationRules.StartConversationWithTarget(
                data.Target,
                _agentConversation,
                targetConversation,
                objInUse.name,
                AgentBeliefs);
            if (!convObj) 
            {
                Debug.Log($"Agent {name} is moving towards {data.Target}, is Agent {true}");
                return (false, true); // The method returns and the movement is handled by FFormations
            }

            data.Target = convObj.name;
        }

        Debug.Log($"Agent {name} is moving towards {data.Target}, is Agent {false}");
        return (true, false);
    }
    

    // walk: leaves the current conversation, redirects the target on the main thread and then passes the
    // message to the movement model.
    private async Task HandleWalkMessage(WsMessage message)
    {
        
        var tcs = new TaskCompletionSource<(bool shouldProceed, bool isAgent)>();
        
        UnityMainThreadDispatcher.Instance().EnqueueAsync(() => 
        {
            try
            {
                if (_agentConversation != null && _agentConversation.Conversation)
                {
                    GameObject actualConversation = _agentConversation.Conversation;
                    ConversationRules.LeaveConversation(objInUse.name, actualConversation, _agentConversation);
                }

                WalkData data = message.Data.ToObject<WalkData>();

                var (shouldProceed, isAgent) =  RedirectForConversationAndTarget(ref data);
                message.Data = JObject.FromObject(data);
                
                tcs.SetResult((shouldProceed, isAgent));
            }
            catch(Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });
      
        
        try
        {
            var (shouldProceed, isAgent) = await tcs.Task;

            if (!shouldProceed)
                return;
        
            movementModel.HandleWalkMessage(message,  isAgent);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to process walk message: {ex}");
        }
    }
    
    // wsInitialization: the mind is connected.
    private void HandleConnectionMessage()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            print("Connection established for " + objInUse.name);
        });
    }
    
    // stop: stops the agent and turns the vision cone off.
    private void HandleAgentStop()
    {
        print("Stopping the agent.");
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            Debug.Log($"Agent {name} is stopping");
            SetBaloonText("I'm stopped");
            movementModel.StopAgent();
            EnableDisableVisionCone(false);
            if (animationController != null)
            {
                animationController.SetAnimationState("stop");
            }
        });
    }
    
    // rotate: only "lookat" is implemented. It runs on the WebSocket thread, not through
    // UnityMainThreadDispatcher.
    private void HandleAgentRotate(WsMessage message)
    {
        var rotateData = message.Data.ToObject<RotateData>();
        if (rotateData.Type == "lookat")
        {
            transform.LookAt(GameObject.Find(rotateData.Target).transform);
            EnableDisableVisionCone(false);
            return;
        }

        print("This rotate is not implemented");
    }
    
    // Shows the message and starts the say animation.
    private void HandleSpeechBalloon(string message)
    {
        SetBaloonText(message);
        if (animationController != null)
        {
            animationController.SetAnimationState("say");
        }
    }
    
    // Finds the object by name and takes it.
    private void HandleArtifactGrab(GrabData grabData)
    {
        var artifact = GameObject.Find(grabData.Name.Trim('"'));
        HandleArtifactGrab(artifact);
    }
    
    #endregion
}