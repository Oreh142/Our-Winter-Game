using System;

namespace Vysota.Net
{
    [Serializable]
    public struct JoinIdentity
    {
        [Network(1)] public string Version;
        [Network(2)] public string RulesHash;
        [Network(3)] public string Profile;
        [Network(4)] public string SchemaHash;
        [Network(5)] public string LayoutHash;
    }
}
