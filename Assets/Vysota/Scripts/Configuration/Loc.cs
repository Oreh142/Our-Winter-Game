using System;
using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;

namespace Vysota
{
    // Only the owning table is cached. Unity resolves the value for the active locale.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Loc
    {
        static readonly Dictionary<string, SharedTableData> owners = new(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => owners.Clear();

        static SharedTableData Owner(string key)
        {
            if (owners.TryGetValue(key, out var cached) && cached && cached.GetEntry(key) != null)
                return cached;

            foreach (var table in GameConfig.Active.TextTables)
            {
                if (!table || table.GetEntry(key) == null) continue;
                owners[key] = table;
                return table;
            }
            throw new KeyNotFoundException($"Unknown localization key '{key}'");
        }

        public static string Item(ItemId id) => Get("Item." + id);

        public static string Get(string key) => Format(key, Array.Empty<object>());

        public static string Format(string key, params object[] args)
        {
            var database = LocalizationSettings.ResourceDatabase ??
                throw new InvalidOperationException("Missing Unity Localization settings");
            var table = Owner(key);
            var reference = TableReference.FromGuid(table.TableCollectionNameGuid);
            return database.GetLocalizedString(reference, key, args: args) ??
                throw new KeyNotFoundException($"Missing localization entry {table.TableCollectionName}/{key}");
        }
    }
}
