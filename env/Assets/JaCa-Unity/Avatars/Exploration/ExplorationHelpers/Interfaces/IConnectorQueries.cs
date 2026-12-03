namespace script.avatar.ExplorationHelpers.Interfaces
{
    /// <summary>
    /// Stairs and lifts that lead through a door.
    /// </summary>
    public interface IConnectorQueries
    {
        VerticalConnector FindConnectorForDoor(string doorName);
        bool IsConnectorDoor(string dName);
    }
}