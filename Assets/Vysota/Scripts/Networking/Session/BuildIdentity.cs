using System;

namespace Vysota.Net
{
    public sealed class BuildIdentity
    {
        readonly JoinIdentity expected;
        public BuildIdentity(string version, string rulesHash)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            string schema = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(RpcCatalog.Schema)));
            expected = new JoinIdentity { Version = version, RulesHash = rulesHash, SchemaHash = schema };
        }

        public JoinIdentity Packet => expected;

        public string Compare(JoinIdentity guest)
        {
            if (!string.Equals(guest.Version, expected.Version, StringComparison.Ordinal))
                return $"Версии игры различаются. У хозяина {expected.Version}, у гостя {guest.Version}";
            if (!string.Equals(guest.RulesHash, expected.RulesHash, StringComparison.Ordinal))
                return "Игровые правила различаются. Установите одинаковую сборку игры";
            if (guest.SchemaHash != expected.SchemaHash) return "Различаются сетевые схемы игры";
            return null;
        }
    }
}
