using System;

namespace Vysota.Net
{
    public sealed class BuildIdentity
    {
        readonly JoinIdentity expected;
        public BuildIdentity(string version, string rulesHash,string layoutHash=null)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            string schema = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(RpcCatalog.Schema+"\n"+MechanicCatalog.Schema)));
            expected = new JoinIdentity { Version = version, RulesHash = rulesHash, SchemaHash = schema, LayoutHash=layoutHash };
        }

        public JoinIdentity Packet => expected;

        public string Compare(JoinIdentity guest)
        {
            if (!string.Equals(guest.Version, expected.Version, StringComparison.Ordinal))
                return Loc.Format("Net.VersionMismatch", expected.Version, guest.Version);
            if (!string.Equals(guest.RulesHash, expected.RulesHash, StringComparison.Ordinal))
                return Loc.Get("Net.RulesMismatch");
            if (guest.LayoutHash != expected.LayoutHash) return Loc.Get("Net.LayoutMismatch");
            if (guest.SchemaHash != expected.SchemaHash) return Loc.Get("Net.SchemaMismatch");
            return null;
        }
    }
}
