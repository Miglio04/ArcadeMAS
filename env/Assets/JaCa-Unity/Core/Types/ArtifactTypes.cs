namespace JaCa_Unity.Core.Types
{
    /// <summary>
    /// Values of the type field of the commands sent by the mind to the body (WsMessage).
    /// </summary>
    [ConstantProvider("ArtifactTypes")]
    public static class ArtifactTypes
    {
        public const string Door = "Door";
        public const string EnvManager = "EnvManager";
        public const string RoomObject = "RoomObject";
        public const string Cylinder = "Cylinder";
        public const string Lever = "Lever";
        public const string SnapPoint = "SnapPoint";
    }
}