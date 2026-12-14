using System;

namespace Vysota.Net
{
    [Serializable]
    public struct JoinIdentity
    {
        [Network(1)] public string Version;
        [Network(2)] public string RulesHash;
        [Network(3)] public string Profile;
    }

    public sealed class BuildIdentity
    {
        readonly JoinIdentity expected;
        public BuildIdentity(string version, string rulesHash)
        {
            expected = new JoinIdentity { Version = version, RulesHash = rulesHash };
        }

        public JoinIdentity Packet => expected;

        public string Compare(JoinIdentity guest)
        {
            if (!string.Equals(guest.Version, expected.Version, StringComparison.Ordinal))
                return $"Версии игры различаются. У хозяина {expected.Version}, у гостя {guest.Version}";
            if (!string.Equals(guest.RulesHash, expected.RulesHash, StringComparison.Ordinal))
                return "Игровые правила различаются. Установите одинаковую сборку игры";
            return null;
        }
    }
}
