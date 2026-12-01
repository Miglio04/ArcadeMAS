/// <summary>
/// Source of a topological graph declared in the scene, read by EnvironmentManagerArtifact when the Java
/// envManager asks for it ("scene_graph"). Implemented by SceneRoomGraph (TopologicalMovement), so that the
/// generic artifacts do not depend on topological movement.
/// </summary>
public interface ISceneGraphSource
{
    /// <summary>Message for the Java envManager with the nodes of the graph, or null if there are none.</summary>
    string ToJacamoMessage(string receiver);
}
