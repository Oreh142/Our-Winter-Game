using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vysota
{
    public static partial class NetworkChecks
    {
        static void Check(bool b,string text){if(!b)throw new Exception("Vysota: "+text);}
        static readonly (string Name, Action Run)[] Groups =
        {
            ("Interface", InterfaceChecks.Run),
            ("Menus", MenuChecks.Run),
            ("Scenery", SceneryChecks.Run),
            ("Interaction", InteractionChecks.Run),
            ("Rules", RulesChecks.Run),
            ("Contracts", ContractChecks.Run),
            ("Farm", FarmChecks.Run),
            ("Tractor", TractorChecks.Run),
            ("Pack", PackChecks.Run),
            ("Save", SaveChecks.Run),
            ("Island", IslandChecks.Run),
            ("Shift", ShiftChecks.Run),
            ("Winter", WinterChecks.Run),
            ("Storm", StormChecks.Run),
            ("Vacuum", HarvestChecks.Vacuum),
            ("Grove", GroveChecks.Run),
            ("Workshop", WorkshopChecks.Run),
            ("Tank", TankChecks.Run),
            ("FieldModel", FieldModelChecks.Run),
            ("Tuning", TuningChecks.Run),
            ("Hatchery", HatcheryChecks.Run),
            ("Routes", HarvestChecks.Routes),
            ("Raid", HarvestChecks.Raid),
            ("Vibe", HarvestChecks.Vibe),
            ("Supplies", HarvestChecks.Supplies),
            ("Harvest", HarvestChecks.Run),
            ("HarvestTCP", HarvestNetwork),
            ("Bus", Bus),
            ("Network", Network)
        };

        public static void Local() => RunSelected("Local");

        [MenuItem("Vysota/Check network, serialization and saves")]
        public static void Run() => RunSelected("Full");

        public static void Batch()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-vysotaChecks");
            if (index < 0 || index + 1 == args.Length) throw new ArgumentException("Missing -vysotaChecks");
            Debug.Log(RunSelected(args[index + 1]));
        }

        public static string RunSelected(string selection)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("Run checks in Edit Mode after a successful compile.");

            var names = selection.Split(',').Select(s => s.Trim()).ToArray();
            bool full = selection.Equals("Full", StringComparison.OrdinalIgnoreCase);
            bool local = selection.Equals("Local", StringComparison.OrdinalIgnoreCase);
            var compare = StringComparer.OrdinalIgnoreCase;
            if (!full && !local && names.Except(Groups.Select(g => g.Name), compare).Any())
                throw new ArgumentException("Choose Full, Local or " + string.Join(", ", Groups.Select(g => g.Name)));

            var times = new System.Collections.Generic.List<string>();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            foreach (var group in Groups)
            {
                if (!full && !(local ? group.Name is not ("Network" or "Bus" or "HarvestTCP") : names.Contains(group.Name, compare))) continue;
                long start = timer.ElapsedMilliseconds;
                group.Run();
                times.Add($"{group.Name} {timer.ElapsedMilliseconds - start}ms");
            }
            return $"Vysota PASS {times.Count} groups in {timer.ElapsedMilliseconds}ms | {string.Join(", ", times)}";
        }
    }
}
