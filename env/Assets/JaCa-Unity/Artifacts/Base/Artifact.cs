using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using WebSocketSharp;
using script.core.util;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Unity body of a JaCaMo artifact; every artifact of the scene derives from it.
/// At Play it opens the WebSocket server of the artifact, serialises its [type]Properties field for the
/// .jcm file and routes the messages from JaCaMo. It also provides helpers for the subclasses
/// (descendant search, message parameters), the VR grab set-up and three actions configurable in the Inspector.
/// </summary>
[ExecuteAlways]
public class Artifact : AbstractArtifact
{
    // Observable properties of the Java class, read from its source by ArtifactResolver.
    public Dictionary<string, object> Properties { get; private set; }

    private Renderer objectRenderer;

    // Last "triggered" message received from JaCaMo, read by TryReadMessageParam.
    protected ArtifactMessage lastArtifactMessage;
    
    // Reloads the properties of the Java class whenever the artifact changes in the Inspector.
    private void OnValidate()
    {
        ResolveProperties();
    }

    // Removes the listeners added to the XRGrabInteractable.
    private void OnDestroy()
{
    var grabbable = gameObject.GetComponent<XRGrabInteractable>();
    if (grabbable == null) return;
    grabbable.selectEntered.RemoveAllListeners();
    grabbable.selectExited.RemoveAllListeners();
}

    /// <summary>
    /// Collects the names of the public fields. At Play it assigns the port with PortAssigner (overriding
    /// the Inspector value), serialises the field [type]Properties (e.g. showtimesBoardProperties) into
    /// ArtifactProperties, which the .jcm generator writes as the third init argument, and starts the server.
    /// </summary>
    protected virtual void Awake()
    {
        objectRenderer = GetComponent<Renderer>();

        ResolveProperties();
        propertyNames ??= new List<string>();

        propertyNames.Clear();
        var fields = GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
        foreach (var field in fields)
        {
            if (field.Name != "port" && field.Name != "objInUse")
            {
                propertyNames.Add(field.Name);
            }
        }

        objInUse = gameObject;

        if (Application.IsPlaying(gameObject))
        {
            port = PortAssigner.GetObjectPort(gameObject.name);

            var artifactPropertyName = artifactType.ToString();
            artifactPropertyName = char.ToLower(artifactPropertyName[0]) + artifactPropertyName[1..] + "Properties";

            var filteredField = Array.Find(fields, f => f.Name == artifactPropertyName);
            if (filteredField != null)
            {
                artifactProperties = EscapeJson(convertObjectIntoJson(filteredField.GetValue(this)));
                Debug.Log("Artifact property: " + artifactProperties);
            }

            initializeWebSocketConnection(OnMessage);

            _ = startServer();  
        }
        else
        {
            foreach (var prop in propertyNames)
            {
                print(prop);
            }
        }
    }

    /// <summary>
    /// Handles the messages of the Java artifact on the main thread: "triggered" (sent by notifyUnityAction)
    /// goes to HandleTriggeredEvent, "is_grabbable" is answered by RetrieveGrabbableStatus.
    /// </summary>
    protected virtual void OnMessage(object sender, MessageEventArgs e)
    {
        var data = e.Data;

        ArtifactMessage message = null;
        try
        {
            message = JsonConvert.DeserializeObject<ArtifactMessage>(data);
        }
        catch (Exception)
        {
            Debug.LogError(data);
            Debug.LogError("Message could not be converted.");
            return;
        }

        try
        {
            var messagePayload = message.MessagePayload;
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                switch (messagePayload)
                {
                    case "is_grabbable":
                        RetrieveGrabbableStatus(message.AgentName);
                        break;
                    case "triggered":
                        HandleTriggeredEvent(message);
                        break;
                }
            });
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{message.AgentName} Artifact] Exception occurred OnMessage " + ex);
        }
    }

    // Answers the Java artifact with the Is Grabbable flag of the named artifact.
    private async void RetrieveGrabbableStatus(string artifactName)
    {
        var tcs = new TaskCompletionSource<bool>();
        await UnityMainThreadDispatcher.Instance()
            .EnqueueAsync(() =>
            {
                var artifact = GameObject.Find(artifactName);

                if (artifact == null)
                {
                    Debug.LogError($"Artifact {artifactName} not found.");
                    tcs.SetResult(false);
                    return;
                }

                var artifactComponent = artifact.GetComponent<Artifact>();
                if (artifactComponent == null)
                {
                    Debug.LogError($"Artifact component not found on {artifactName}.");
                    tcs.SetResult(false);
                    return;
                }

                var grabbable = artifactComponent.isGrabbable;
                tcs.SetResult(grabbable);
            });
        var grabbableStatus = await tcs.Task;

        wsChannel.sendMessage(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
            "grabbableStatus", null, "is_grabbable", artifactName, grabbableStatus));
    }

    /// <summary>
    /// Stores the message for TryReadMessageParam and enables the XR interactables only when the user can use
    /// the artifact: when it is free or owned by the user or, if the artifact has a queue (QueueSocket), only
    /// when the user has a seat. A "queueChanged" message (owners of the seats and wait list) goes to the
    /// QueueSocket. Subclasses override it, call the base method first and then handle message.AgentEvent.
    /// </summary>
    protected virtual void HandleTriggeredEvent(ArtifactMessage message)
    {
        lastArtifactMessage = message;

        var paramObject = lastArtifactMessage.Param as JObject ?? JObject.FromObject(lastArtifactMessage.Param);
        var owners = ReadOwners(paramObject);

        var queue = GetComponentInChildren<QueueSocket>();
        if (queue == null)
            SetUserInteractionEnabled(owners == null || owners.All(string.IsNullOrEmpty) || owners.Contains("user"));
        else if (owners != null)
            SetUserInteractionEnabled(owners.Contains(QueueSocket.User));

        if (message.AgentEvent == "queueChanged" && queue != null)
        {
            var waitList = paramObject["queue"]?.ToObject<List<string>>() ?? new List<string>();
            queue.OnQueueChanged(owners ?? new List<string> { "" }, waitList);
        }
    }

    // Owners in the parameters of a message from JaCaMo: "owners", the owner of every seat ("" if free); null if
    // the message has none.
    private static List<string> ReadOwners(JObject param)
    {
        return param["owners"] is JArray owners
            ? owners.Select(owner => owner.Type == JTokenType.Null ? "" : owner.Value<string>()).ToList()
            : null;
    }

    // Enables or disables the XR interactables of the artifact (its buttons), with which the user acts on it.
    public void SetUserInteractionEnabled(bool canBeInteractedWith)
    {
        foreach (var interactable in GetComponentsInChildren<XRSimpleInteractable>(true))
        {
            interactable.enabled = canBeInteractedWith;
        }
    }

    // Descendant at any depth with the given name, or null.
    protected Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;
            var result = FindDeepChild(child, childName);
            if (result != null)
                return result;
        }
        return null;
    }

    // Component T of a descendant found by name (searched in the descendant and its children), or null.
    protected T FindDeepChildComponent<T>(string childName) where T : Component
    {
        var child = FindDeepChild(transform, childName);
        return child != null ? child.GetComponentInChildren<T>(true) : null;
    }

    // Activates or deactivates a descendant found by name and returns it, or null if it does not exist.
    protected Transform SetDeepChildActive(string childName, bool active)
    {
        var child = FindDeepChild(transform, childName);
        if (child != null)
        {
            child.gameObject.SetActive(active);
        }
        return child;
    }

    /// <summary>
    /// Reads a value of the Param object of the last message from JaCaMo (sent by notifyUnityAction()).
    /// Returns false if there is no message, the key is missing or the value has the wrong type.
    /// </summary>
    protected bool TryReadMessageParam<T>(string key, out T value)
    {
        value = default;

        if (lastArtifactMessage == null || lastArtifactMessage.Param == null)
        {
            return false;
        }

        try
        {
            var paramObject = lastArtifactMessage.Param as JObject ?? JObject.FromObject(lastArtifactMessage.Param);
            var token = paramObject[key];

            if (token == null)
            {
                return false;
            }

            value = token.Value<T>();
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{gameObject.name}] Failed to read '{key}' from message: {ex.Message}");
            return false;
        }
    }

    // Reads the observable properties of the Java class <type>Artifact; the property
    // "canBeGrabbedByHumanUser" makes the object grabbable in VR.
    private void ResolveProperties()
    {
        var props = ArtifactResolver.GetAllProperties($"{artifactType}Artifact");

        if (props is not { Count: > 0 }) return;

        Properties = new Dictionary<string, object>();
        foreach (var prop in props)
        {
            if (prop.Name == "canBeGrabbedByHumanUser")
            {
                CreateVRGrabbableComponent();
            }

            Properties[prop.Name] = prop.Value;
        }
    }

    // Adds XRGrabInteractable, an interaction manager and a collider when missing, and listens to grab and release.
    private void CreateVRGrabbableComponent()
    {
        Debug.Log("[DEBUG] Creating VR Grabbable Component");

        var grabbable = GetXRGrabbable();
        SetupInteractionManager(grabbable);

        var componentCollider = gameObject.GetComponent<Collider>();
        if (componentCollider == null)
        {
            gameObject.AddComponent<BoxCollider>();
            Debug.Log("[DEBUG] BoxCollider added to Artifact GameObject for XR grabbing.");
        }

        Debug.Log("[DEBUG] VR Grabbable successfully created.");

        grabbable.selectEntered.AddListener(OnGrabbedVR);
        grabbable.selectExited.AddListener(OnReleasedVR);
    }

    // Tells JaCaMo that the VR user grabbed the object.
    private void OnGrabbedVR(SelectEnterEventArgs arg)
    {
        Debug.Log("[DEBUG] Artifact grabbed in VR.");

        var msg = new BrainMessage("user", gameObject.name, "grabbed", null);
        wsChannel.sendMessage(JsonConvert.SerializeObject(msg));

    }

    // Called when the VR user releases the object.
    private void OnReleasedVR(SelectExitEventArgs args)
    {
        Debug.Log("[DEBUG] Artifact released in VR.");

        var msg = new BrainMessage("user", gameObject.name, "grabbed", null);
        wsChannel.sendMessage(JsonConvert.SerializeObject(msg));
    }

    // Uses the XRInteractionManager of the scene, or adds one to the artifact.
    private void SetupInteractionManager(XRGrabInteractable grabbable)
    {
        grabbable.interactionManager = FindFirstObjectByType<XRInteractionManager>();
        if (grabbable.interactionManager != null) return;

        grabbable.interactionManager = gameObject.AddComponent<XRInteractionManager>();
        Debug.Log("[DEBUG] XRInteractionManager component added to Artifact GameObject.");
    }

    // XRGrabInteractable of the artifact, added if missing.
    private XRGrabInteractable GetXRGrabbable()
    {
        var grabbable = gameObject.GetComponent<XRGrabInteractable>();
        if (grabbable != null) return grabbable;

        grabbable = gameObject.AddComponent<XRGrabInteractable>();
        Debug.Log("[DEBUG] XRGrabInteractable component added to Artifact GameObject.");

        return grabbable;
    }

    // There were some unused Toggle() and Untoggle() methods here, if you need them, look them
    // up through Git
    // LEAVE THIS COMMENT HERE TO BE ABLE TO RECOVER THEM QUICKLY

    // Operations of the Java artifact sent by the three actions; they are chosen in the Inspector (ArtifactEditor).
    [Header("JaCaMo Action Settings")]
    [HideInInspector] public string primaryActionToTrigger;
    [HideInInspector] public string secondaryActionToTrigger;
    [HideInInspector] public string tertiaryActionToTrigger;

    // Send the operation chosen for the primary, secondary or tertiary action;
    // meant to be bound to UI or XR events (e.g. a button of the artifact).
    public void ExecutePrimaryAction()
    {
        SendActionToJacamo(primaryActionToTrigger);
    }

    public void ExecuteSecondaryAction()
    {
        SendActionToJacamo(secondaryActionToTrigger);
    }

    public void ExecuteTertiaryAction()
    {
        SendActionToJacamo(tertiaryActionToTrigger);
    }

    // Sends {"type": actionName} to the Java artifact, which runs the operation of that name. Also used by
    // QueueSocket for joinQueue and leaveQueue.
    public void SendActionToJacamo(string actionName)
    {
        if (string.IsNullOrEmpty(actionName) || actionName == "None") return;

        Debug.Log($"[DEBUG] Esecuzione azione '{actionName}' su {gameObject.name} inviata a JaCaMo!");

        string jsonMessage = $"{{\"type\": \"{actionName}\"}}";

        if (wsChannel != null)
        {
            wsChannel.sendMessage(jsonMessage);
        }
        else
        {
            Debug.LogWarning("[WARNING] WebSocket not connected.");
        }
    }
    
    // Graph node of the room that contains the artifact, used by the artifact searches and by topological movement.
    [Header("Stanza di appartenenza")]
    [Tooltip("Drag the GameObject of the room here.")]
    public GameObject roomNode;
    public string roomId => roomNode != null ? roomNode.name : "room_unknown";
}
