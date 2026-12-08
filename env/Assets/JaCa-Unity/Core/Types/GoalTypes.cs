using JaCa_Unity.Core.Types;

namespace script.core.util
{
    /// <summary>
    /// Values of the type field of the commands sent by the mind to the body (WsMessage).
    /// </summary>
    [ConstantProvider("GoalType")]
    public static class GoalTypes
    {
        public const string WsInitialization    = "wsInitialization";
        public const string Walk                = "walk";
        public const string Stop                = "stop";
        public const string Rotate              = "rotate";
        public const string Say                 = "say";
        public const string Grab                = "grab";
        public const string Release             = "release";
    }
}