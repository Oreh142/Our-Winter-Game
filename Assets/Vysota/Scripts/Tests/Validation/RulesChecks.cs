using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using Object = UnityEngine.Object;

namespace Vysota
{
    internal static class RulesChecks
    {
        internal static void Run()
        {
            var source = GameConfig.Active;
            string expected = source.Freeze().Hash;
            var config = Object.Instantiate(source);
            var world = config.World = Object.Instantiate(source.World);
            var camera = config.Camera = Object.Instantiate(source.Camera);
            var recipes = config.Production = Object.Instantiate(source.Production);
            try
            {
                Require(expected.Length == 64 && expected == config.Freeze().Hash,"deterministic SHA-256");
                camera.Title += 1;
                var alternate = new Unity.Localization.LocalizedString
                {
                    TableReference = "Inventory",
                    TableEntryReference = "Item.Beet"
                };
                recipes.Entries[1].DisplayName = alternate;
                Require(expected == config.Freeze().Hash,"client preferences and wording");
                var original = config.Freeze();
                Require(original.Production.Entry(1).Label == Loc.Item(ItemId.Beet) &&
                        recipes.Entries[1].DisplayName == alternate, "resolve localized names without changing the configured reference");
                recipes.Entries[1].Ingredients[0].Count++;
                Require(expected != config.Freeze().Hash && original.Production.Cost(1)[0].Count == 1,
                    "inventory recipe cost hash and immutable copy");
                recipes.Entries[1].Ingredients[0].Count--;
                recipes.Entries[1].Output=ItemId.Sapling;
                Require(expected != config.Freeze().Hash, "inventory recipe output hash");
                recipes.Entries[1].Output=ItemId.Boards;
                world.WaterCapacity++;
                Require(expected != config.Freeze().Hash && expected == original.Hash &&
                        original.World.WaterCapacity == source.World.WaterCapacity,"immutable rules");
                world.Grid = float.NaN;
                bool invalid = false;
                try { config.Freeze(); } catch (InvalidDataException) { invalid = true; }
                Require(invalid,"NaN");
            }
            finally
            {
                Object.DestroyImmediate(world); Object.DestroyImmediate(camera);
                Object.DestroyImmediate(recipes); Object.DestroyImmediate(config);
            }

            var state = Farm.Create(144);
            var worker = Farm.Join(state,1,"A");
            foreach (var type in typeof(RpcCatalog).Assembly.GetTypes().Where(t => t.IsValueType && typeof(IServerCall).IsAssignableFrom(t)))
            {
                var command = (IServerCall)Activator.CreateInstance(type);
                foreach (var field in type.GetFields())
                {
                    if (field.FieldType == typeof(int)) field.SetValue(command,int.MaxValue);
                    if (field.FieldType == typeof(byte)) field.SetValue(command,byte.MaxValue);
                    if (field.FieldType == typeof(Vector3)) field.SetValue(command,worker.Pos+Vector3.right*150);
                }
                command = Wire.RoundTrip(command);
                byte[] before = Wire.Encode(state);
                var decision = FarmCommands.Evaluate(state,worker.Id,command);
                Require(before.SequenceEqual(Wire.Encode(state)),"evaluate "+type.Name);
                if (decision.Allowed) continue;
                FarmCommands.Apply(state,worker.Id,command);
                Require(before.SequenceEqual(Wire.Encode(state)),"reject "+type.Name);
            }
            Debug.Log("Vysota immutable rules, compatibility hash and command purity checks passed");
        }

        static void Require(bool condition,string detail)
        {
            if (!condition) throw new InvalidOperationException("Rules contract: "+detail);
        }
    }
}
