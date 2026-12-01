// Scenes and prefabs store the number of the value, not its name: never renumber
// the existing values. To remove one, delete the line and leave its number unused;
// add new values at the end with the next free number.
public enum AgentTypeEnum
{
    None = 0,
    Explorer = 1,
    // 2 was Navigator (removed): scenes saved before then still use 3 and 4
    Shopper = 3,
    Player = 4,
}
