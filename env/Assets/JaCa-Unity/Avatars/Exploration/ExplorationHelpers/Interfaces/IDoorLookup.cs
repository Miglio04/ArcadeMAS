namespace script.avatar.ExplorationHelpers.Interfaces
{
    /// <summary>
    /// Door between two nodes of the graph.
    /// </summary>
    public interface IDoorLookup
    {
        string FindDoorBetweenNodes(string nodeA, string nodeB);
    }
}