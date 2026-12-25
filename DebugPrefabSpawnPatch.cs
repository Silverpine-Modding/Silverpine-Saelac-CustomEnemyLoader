#nullable enable
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace SilverpineMods.CustomEnemyLoader;

internal static class DebugPrefabSpawnPatch
{
    // Optional: a changed debug menu must not prevent normal pack registration.
    internal static void Install(Harmony harmony)
    {
        try
        {
            Type? action = AccessTools.Inner(typeof(DebugUI), "DebugAction_SpawnPrefab");
            if (action == null) throw new MissingMemberException("Spawn Prefab action not found.");
            // Match the placement delegate, not compiler-specific closure numbers.
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo callback = action.GetNestedTypes(flags).Prepend(action)
                .SelectMany(type => type.GetMethods(flags | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Single(method => method.ReturnType == typeof(void) &&
                    method.GetParameters() is { Length: 2 } args &&
                    args[0].ParameterType == typeof(int) && args[1].ParameterType == typeof(Vector2));
            harmony.Patch(callback, transpiler: new HarmonyMethod(
                AccessTools.Method(typeof(DebugPrefabSpawnPatch), nameof(Transpiler))));
        }
        catch (Exception error)
        {
            Plugin.Log.LogWarning("Custom enemy debug placement unavailable: " + error.GetBaseException().Message);
        }
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        // Leave Instantiate intact for Salt Extra Debug and other placement hooks.
        // Only insert a GameObject -> GameObject call at the exact clone site.
        var code = instructions.ToList();
        int index = code.FindIndex(IsPlacementClone);
        if (index < 0 || code.FindIndex(index + 1, IsPlacementClone) >= 0)
        {
            Plugin.Log.LogWarning("Unexpected Spawn Prefab callback; leaving debug placement unchanged.");
            return code;
        }
        code.Insert(index + 1, new CodeInstruction(OpCodes.Call,
            AccessTools.Method(typeof(EnemyPlacement), nameof(EnemyPlacement.FinishDebugPlacement))));
        return code;
    }

    private static bool IsPlacementClone(CodeInstruction instruction) =>
        instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method &&
        method.DeclaringType == typeof(UnityEngine.Object) &&
        method.Name == nameof(UnityEngine.Object.Instantiate) && method.ReturnType == typeof(GameObject) &&
        method.GetParameters() is { Length: 3 } args && args[0].ParameterType == typeof(GameObject) &&
        args[1].ParameterType == typeof(Vector3) && args[2].ParameterType == typeof(Quaternion);
}
