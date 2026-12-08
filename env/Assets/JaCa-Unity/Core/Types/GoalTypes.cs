using JaCa_Unity.Core.Types;

namespace script.core.util
{
    /// <summary>
    /// Values of the type field of the commands sent by the mind to the body (WsMessage).
    /// </summary>
    [ConstantProvider("GoalType")]
    public static class GoalTypes
    {
        public const string GrabArtifact = "Grab_Artifact";
        public const string StartWalking = "Start_Walking";
    }
}