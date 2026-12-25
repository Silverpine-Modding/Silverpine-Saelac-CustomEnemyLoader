using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

// Run in an isolated Unity Mono host. Verify the installed game's real callback
// and (when installed) Salt Extra Debug's transpiler without opening a save.
internal static class DebugPlacementMono
{
    private static int Main(string[] args)
    {
        try
        {
            string root = args[0];
            var loader = Assembly.LoadFrom(Path.Combine(root,
                "Plugin Development/CustomEnemyLoader/bin/Release/CustomEnemyLoader.dll"));
            Type patch = loader.GetType("SilverpineMods.CustomEnemyLoader.DebugPrefabSpawnPatch", true);
            var harmony = new Harmony("CustomEnemyLoader.DebugPlacementChecks");
            AccessTools.Method(patch, "Install").Invoke(null, new object[] { harmony });
            var callback = harmony.GetPatchedMethods().Single();
            if (callback.DeclaringType.DeclaringType != AccessTools.Inner(typeof(DebugUI), "DebugAction_SpawnPrefab"))
                throw new Exception("Patched the wrong debug action.");
            Verify(callback, false);

            string saltPath = Path.Combine(root, "BepInEx/plugins/SaltExtraDebug.dll");
            if (File.Exists(saltPath))
            {
                Type other = Assembly.LoadFrom(saltPath).GetType("SaltExtraDebug.DebugSpawnPrefabDeconstructablePatch", true);
                if (!Equals(AccessTools.Method(other, "TargetMethod").Invoke(null, null), callback))
                    throw new Exception("Debug mods did not select the same callback.");
                new Harmony("CustomEnemyLoader.SaltCompatibilityChecks").Patch(callback,
                    transpiler: new HarmonyMethod(AccessTools.Method(other, "Transpiler")));
                Verify(callback, true);
            }
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    private static void Verify(MethodBase callback, bool withSalt)
    {
        var code = PatchProcessor.GetCurrentInstructions(callback).ToList();
        int index = code.FindIndex(i => i.opcode == OpCodes.Call && i.operand is MethodInfo method &&
            method.DeclaringType == typeof(UnityEngine.Object) && method.Name == "Instantiate");
        if (index < 0) throw new Exception("Lost native Instantiate.");
        string[] expected = withSalt ? new[] { "MarkSpawned", "FinishDebugPlacement" } : new[] { "FinishDebugPlacement" };
        var calls = code.Skip(index + 1).Take(expected.Length).Select(i => ((MethodInfo)i.operand).Name);
        if (!calls.OrderBy(s => s).SequenceEqual(expected.OrderBy(s => s)) ||
            code[index + 1 + expected.Length].opcode != OpCodes.Pop)
            throw new Exception("Unexpected debug clone pipeline.");
        Console.WriteLine("PASS: native Instantiate -> " + string.Join(" -> ", calls) + " -> pop");
    }
}
