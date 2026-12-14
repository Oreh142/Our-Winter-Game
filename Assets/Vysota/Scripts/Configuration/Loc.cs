using System;
using System.Collections.Generic;
using Unity.Localization;

namespace Vysota
{
    // Commands and previews need their text synchronously, including in Edit Mode.
    public static class Loc
    {
        public const string Table = "PlayerText";

        public static string Item(ItemId id) => Get("Item." + id);

        public static string Get(string key) => Format(key, Array.Empty<object>());

        public static string Format(string key, params object[] args)
        {
            var database = LocalizationSettings.ResourceDatabase ??
                throw new InvalidOperationException("Missing Unity Localization settings");
            return database.GetLocalizedString(Table, key, args: args) ??
                throw new KeyNotFoundException($"Missing localization entry {Table}/{key}");
        }
    }
}
