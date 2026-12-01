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

    protected override void Awake()
    {
        base.Awake();
        // Set waypoints to follow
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

    protected void OnDestroy()
    {
        EventDestroy();
    }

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
    
    private new void OnWalkStarted(string message)
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() => SetBaloonText(message));
        if (animationController != null)
        {
            animationController.EndSay();
            animationController.SetAnimationState("walk"); // or "stop"
        }
    }

    private void OnTargetedWalkStarted()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() => EnableDisableVisionCone(false));
    }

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

    private void OnRandomWalkStarted()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            EnableDisableVisionCone(false);
            StartCoroutine(ActivateVisionCone());
        });
    }

    private void OnDestinationReached()
    {
        Debug.Log($"Agent {name} has reached destination.");
        if (animationController != null)
        {
            animationController.EndTurn();
            animationController.SetAnimationState("stop");
        }
    }

    private void OnTurningTowardsTarget()
    {
        if (animationController != null)
            animationController.SetAnimationState("turn");
    }
    
    
    #endregion
    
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

    protected IEnumerator ActivateVisionCone()
    {
        yield return new WaitForSeconds(4.0f);
        EnableDisableVisionCone(true);
    }

    // Unity avatar receives message from jacamo agent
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

    private void HandleAgentGrab(WsMessage message)
    {
        print("Agent needs to grab an artifact.");
        var grabData = message.Data.ToObject<GrabData>();
        UnityMainThreadDispatcher.Instance().Enqueue( () => { HandleArtifactGrab(grabData); } );
    }
    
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
    
    private void HandleConnectionMessage()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            print("Connection established for " + objInUse.name);
        });
    }
    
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
    
    private void HandleSpeechBalloon(string message)
    {
        SetBaloonText(message);
        if (animationController != null)
        {
            animationController.SetAnimationState("say");
        }
    }
    
    private void HandleArtifactGrab(GrabData grabData)
    {
        var artifact = GameObject.Find(grabData.Name.Trim('"'));
        HandleArtifactGrab(artifact);
    }
    
    #endregion
}