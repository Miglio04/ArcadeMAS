namespace JaCa_Unity.Core.Types
{
    /// <summary>
    /// Values of the type field of the commands sent by the mind to the body (WsMessage).
    /// </summary>
    [ConstantProvider("AgentType")]
    public static class AgentTypes
    {
        public const string Explorer = "Explorer";
        public const string Shopper  = "Shopper";
        public const string Player   = "Player";
    }
}

