using System;
using System.Security.Cryptography;

namespace Vysota.Net
{
    public static class LayoutIdentity
    {
        public static string Hash(FarmLayout layout)
        {
            using var sha=SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Wire.Encode(layout)));
        }
        public static BuildIdentity For(FarmLayout layout) =>
            new(UnityEngine.Application.version,GameRules.Current.Hash,Hash(layout));
    }
}
