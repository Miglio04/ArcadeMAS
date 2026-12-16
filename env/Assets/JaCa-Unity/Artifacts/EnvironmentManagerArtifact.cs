using Newtonsoft.Json;
using System.Linq;
using System;
using UnityEngine;
using WebSocketSharp;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using JaCa_Unity.Core.Types;
using script.environment;

/// <summary>
/// Unity body of the environment manager (Java EnvManagerArtifact). It answers the artifact searches of
/// the agents with the GameObjects tagged Artifact, and stores the path of the .jcm file to generate and
/// the position finder used by the movement models. NodesPositionFinder is no longer added automatically:
/// add it by hand when topological movement is used.
/// </summary>
public class EnvironmentManagerArtifact : Artifact
{
    [Tooltip("Add the PositionFinder for places, choose NodesPositionFinder if you are using TopologicalMovement.")]
    public PlacesPositionFinder placesPositionFinder;
    List<Artifact> artifacts = new List<Artifact>();
    string mindPath = Path.Combine("..", "mind");

    // Path of the .jcm file that RunJacamo writes at Play, relative to the Unity project. Empty: mind/<scene name>.jcm
    // (see UnityJacamoIntegrationUtil.ResolveJcmFilePath).
    [Tooltip("The .jcm file written at Play, relative to the Unity project folder (e.g. ../mind/myproject.jcm). " +
             "Leave it empty to use mind/<scene name>.jcm.")]
    public string jcmFilePath = "";

    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ArtifactTypes.EnvManager : ArtifactType;
        base.Awake();
        placesPositionFinder = GetComponent<PlacesPositionFinder>();
    }
    public string JcmFilePath
    {
        get => jcmFilePath;
        set => jcmFilePath = value;
    }
    
    /// <summary>
    /// Handles the search requests of the Java artifact ("all_artifact_by_type", "all_artifact", "nearest")
    /// and answers the agent that asked with an "artifact_names" message. "scene_graph" asks for the graph
    /// declared in the scene, if any.
    /// </summary>
    protected override void OnMessage(object sender, MessageEventArgs e)
    {
        string data = e.Data;
        print("Received message: " + data);
        ArtifactMessage message = null;
        try
        {
            message = JsonConvert.DeserializeObject<ArtifactMessage>(data);
        }
        catch (Exception)
        {
            print(data);
            Debug.LogError("Message could not be converted.");
            return;
        }
        try
        {
            string messagePayload = message.MessagePayload;
            switch (messagePayload)
            {
                case "all_artifact_by_type":
                    RetrieveArtifactsByType(message.Param.ToString(), message.AgentName);
                    break;
                case "all_artifact":
                    RetrieveAllArtifacts(message.AgentName);
                    break;
                case "nearest":
                    RetrieveNearestArtifactsByType(message.Param.ToString(), message.AgentName);
                    break;
                case "scene_graph":
                    SendSceneGraph();
                    break;

            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Artifact {name}] Exception occurred OnMessage " + ex);
        }
    }

    // Names of all the artifacts: the GameObjects tagged Artifact with an Artifact component. The tag alone is
    // not enough: the dest_<agent> places of FFormation and QueueFormation are tagged Artifact too.
    private async void RetrieveAllArtifacts(string agentName)
    {
        TaskCompletionSource<string[]> tcs = new TaskCompletionSource<string[]>();
        UnityMainThreadDispatcher.Instance()
        .Enqueue(() =>
        {
            GameObject[] artifacts = GameObject.FindGameObjectsWithTag("Artifact");
            string[] artifactNames = artifacts
                .Where(artifact => artifact.GetComponent<Artifact>() != null)
                .Select(artifact => artifact.name)
                .ToArray();

            tcs.SetResult(artifactNames);
        });
        string[] artifactNames = await tcs.Task;
        wsChannel.sendMessage(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("artifactStrategy",
            null, "artifact_names", agentName, artifactNames));
    }

    // Names of the artifacts whose Artifact Type is resourceType (objects tagged Artifact without an Artifact
    // component, like the dest_<agent> places of the formations, are skipped).
    private async void RetrieveArtifactsByType(string resourceType, string agentName)
    {
        TaskCompletionSource<string[]> tcs = new TaskCompletionSource<string[]>();
        UnityMainThreadDispatcher.Instance()
        .Enqueue(() =>
        {
            GameObject[] artifacts = GameObject.FindGameObjectsWithTag("Artifact");
            string[] filteredArtifactNames = artifacts
                .Where(artifact => artifact.TryGetComponent(out Artifact component)
                                   && component.ArtifactType.ToString() == resourceType)
                .Select(artifact => artifact.name)
                .ToArray();
            tcs.SetResult(filteredArtifactNames);
        });
        string[] artifactNames = await tcs.Task;
        wsChannel.sendMessage(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("artifactStrategy",
            null, "artifact_names", agentName, artifactNames));
    }

    /// <summary>
    /// Artifacts of the given type sorted by distance from the avatar of the agent, with the name of their
    /// room node ("room_unknown" when roomNode is not set). If the avatar or the artifacts are missing,
    /// the answer contains empty lists, so the agent is never left waiting.
    /// </summary>
    private async void RetrieveNearestArtifactsByType(string resourceType, string agentName)
    {
        TaskCompletionSource<(string[], string[])> tcs = new TaskCompletionSource<(string[], string[])>();
        UnityMainThreadDispatcher.Instance()
        .Enqueue(() =>
        {
            GameObject avatar = GameObject.Find(agentName);
            if (avatar == null)
            {
                print($"No avatar named {agentName} found");
                tcs.SetResult((Array.Empty<string>(), Array.Empty<string>()));
                return;
            }
            GameObject[] artifacts = GameObject.FindGameObjectsWithTag("Artifact");
            // Objects tagged Artifact without an Artifact component (the dest_<agent> places of the formations)
            // are skipped.
            GameObject[] filteredArtifacts = artifacts.Where(artifact => artifact.TryGetComponent(out Artifact component)
                && component.ArtifactType.ToString() == resourceType).ToArray();

            if (filteredArtifacts.Length == 0)
            {
                Debug.Log("No artifacts found in the scene.");
                tcs.SetResult((Array.Empty<string>(), Array.Empty<string>()));
                return;
            }

            List<KeyValuePair<GameObject, float>> artifactsWithDistances = new List<KeyValuePair<GameObject, float>>();

            foreach (GameObject shop in filteredArtifacts)
            {
                float distance = Vector3.Distance(avatar.transform.position, shop.transform.position);
                artifactsWithDistances.Add(new KeyValuePair<GameObject, float>(shop, distance));
            }

            artifactsWithDistances = artifactsWithDistances.OrderBy(pair => pair.Value).ToList();

            List<GameObject> sortedArtifacts = artifactsWithDistances.Select(pair => pair.Key).ToList();
            tcs.SetResult((sortedArtifacts.Select(artifact => artifact.name).ToArray(), 
                sortedArtifacts.Select(artifact => artifact.GetComponent<Artifact>().roomId).ToArray()));
        });
        (string[] artifactNames, string[] roomNodes) = await tcs.Task;
        wsChannel.sendMessage(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("artifactStrategy",
            null, "artifact_names", agentName, artifactNames, roomNodes));
    }

    // Sends the graph declared in the scene (an ISceneGraphSource on this object, e.g. SceneRoomGraph);
    // without one nothing is sent and the Java envManager keeps the explored graph.
    private void SendSceneGraph()
    {
        UnityMainThreadDispatcher.Instance().Enqueue(() =>
        {
            var message = GetComponent<ISceneGraphSource>()?.ToJacamoMessage(name);
            if (message == null) return;
            wsChannel.sendMessage(message);
            Debug.Log($"[envManager] Scene graph sent: {message}");
        });
    }
}
