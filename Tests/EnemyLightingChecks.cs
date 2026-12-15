using Mono.Cecil;
using Mono.Cecil.Cil;
using SilverpineMods.CustomEnemyLoader;
using UnityEngine;

internal static class EnemyLightingChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var unlit = new Material();
        var nativeRenderer = new SpriteRenderer { sharedMaterial = unlit };
        var customRenderer = new SpriteRenderer { sharedMaterial = unlit, color = "red" };
        var diffuse = new Material();
        Resources.Diffuse = diffuse;
        EnemySpriteLighting.ApplyDiffuse(customRenderer);
        check(ReferenceEquals(customRenderer.sharedMaterial, diffuse) && Resources.LastPath == "Materials/sprite-diffuse",
            "custom enemy replaces inherited unlit material with the game's native diffuse material");
        check(ReferenceEquals(nativeRenderer.sharedMaterial, unlit), "native enemy renderer is not modified");
        check(customRenderer.color == "red" && customRenderer.sprite == "custom-art",
            "diffuse assignment preserves sprite artwork and native tint");

        var second = new SpriteRenderer();
        EnemySpriteLighting.ApplyDiffuse(second);
        check(ReferenceEquals(second.sharedMaterial, diffuse) && Resources.LoadCalls == 1,
            "custom enemies reuse one native material without per-enemy copies");

        diffuse.Destroyed = true;
        Resources.Diffuse = new Material();
        EnemySpriteLighting.ApplyDiffuse(second);
        check(ReferenceEquals(second.sharedMaterial, Resources.Diffuse) && Resources.LoadCalls == 2,
            "a Unity-destroyed cached diffuse material is reloaded");

        Resources.Diffuse.Destroyed = true;
        Resources.Diffuse = null;
        second.sharedMaterial = unlit;
        EnemySpriteLighting.ApplyDiffuse(second);
        EnemySpriteLighting.ApplyDiffuse(second);
        check(ReferenceEquals(second.sharedMaterial, unlit) && Plugin.Log.Messages.Count == 1,
            "missing diffuse resource preserves the cloned material and warns only once");
        Resources.Diffuse = new Material();
        EnemySpriteLighting.ApplyDiffuse(second);
        check(ReferenceEquals(second.sharedMaterial, Resources.Diffuse),
            "a missing diffuse resource can recover on later template initialization");

        int loadsBefore = Resources.LoadCalls;
        EnemySpriteLighting.ApplyDiffuse(null!);
        second.Destroyed = true;
        EnemySpriteLighting.ApplyDiffuse(second);
        check(Resources.LoadCalls == loadsBefore, "missing or destroyed sprite renderers are ignored safely");
    }

    internal static void CheckCompiledIntegration(Action<bool, string> check, string workspace)
    {
        using var plugin = AssemblyDefinition.ReadAssembly(Path.Combine(workspace,
            "Plugin Development", "CustomEnemyLoader", "bin", "Release", "CustomEnemyLoader.dll"));
        var visuals = plugin.MainModule.Types.Single(t => t.Name == "EnemyVisualLoader");
        var apply = visuals.NestedTypes.Single(t => t.Name.StartsWith("<ApplyAsync>"))
            .Methods.Single(m => m.Name == "MoveNext");
        var calls = apply.Body.Instructions.Where(i => i.Operand is MethodReference)
            .Select(i => (MethodReference)i.Operand).ToList();
        int lighting = calls.FindIndex(m => m.DeclaringType.Name == "EnemySpriteLighting" && m.Name == "ApplyDiffuse");
        check(lighting >= 0 && new[] { "LoadSprite", "LoadDirections", "ResolveModelPath" }
                .All(name => calls.FindIndex(m => m.Name == name) > lighting),
            "compiled visual initialization applies diffuse before single, directional, and GLB/cache branches");

        var helper = plugin.MainModule.Types.Single(t => t.Name == "EnemySpriteLighting")
            .Methods.Single(m => m.Name == "ApplyDiffuse");
        var helperCalls = helper.Body.Instructions.Where(i => i.Operand is MethodReference)
            .Select(i => ((MethodReference)i.Operand).Name).ToList();
        check(helperCalls.Contains("set_sharedMaterial") && !helperCalls.Contains("set_material") &&
              !helperCalls.Contains("set_color") && !helperCalls.Contains("set_sprite") &&
              !helper.Body.Instructions.Any(i => i.OpCode == OpCodes.Newobj),
            "compiled lighting changes only the shared material reference without allocating material copies");

        using var game = AssemblyDefinition.ReadAssembly(Path.Combine(workspace,
            "Silverpine_Data", "Managed", "Assembly-CSharp.dll"));
        var pickup = game.MainModule.Types.Single(t => t.Name == "Pickupable")
            .Methods.Single(m => m.Name == "SetEnabled");
        check(pickup.Body.Instructions.Any(i => Equals(i.Operand, "Materials/sprite-diffuse")),
            "installed game restores normal sprite lighting using the same native diffuse resource");

        foreach (var patch in plugin.MainModule.Types.Where(t => t.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPatch")))
        {
            var args = patch.CustomAttributes.Single(a => a.AttributeType.Name == "HarmonyPatch").ConstructorArguments;
            string typeName = ((TypeReference)args[0].Value).FullName;
            var target = game.MainModule.Types.Single(t => t.FullName == typeName);
            var methods = target.Methods.Where(m => m.Name == (string)args[1].Value);
            if (args.Count == 3)
            {
                var signature = ((CustomAttributeArgument[])args[2].Value).Select(a => ((TypeReference)a.Value).FullName);
                methods = methods.Where(m => m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(signature));
            }
            var method = methods.Single();
            bool Compatible(ParameterDefinition p)
            {
                string type = p.ParameterType.FullName.TrimEnd('&');
                if (p.Name.StartsWith("___"))
                    return target.Fields.Any(f => f.Name == p.Name.Substring(3) && f.FieldType.FullName == type);
                if (p.Name == "__instance") return type == typeName && !method.IsStatic;
                if (p.Name == "__result") return type == method.ReturnType.FullName;
                if (p.Name == "__state") return true;
                return method.Parameters.Any(a => a.Name == p.Name && a.ParameterType.FullName == type);
            }
            check(patch.Methods.Where(m => m.Name is "Prefix" or "Postfix" or "Finalizer")
                .SelectMany(m => m.Parameters).All(Compatible), $"installed hook signature: {typeName}.{method.Name}");
        }

        MethodDefinition Method(string type, string name) => plugin.MainModule.Types.Single(t => t.Name == type)
            .Methods.Single(m => m.Name == name);
        bool Calls(MethodDefinition method, string name) => method.Body.Instructions.Any(i =>
            i.Operand is MethodReference called && called.Name == name);
        var water = Method("CustomEnemyWaterSpritePatch", "Prefix");
        var dry = Method("CustomEnemyDrySpritePatch", "Prefix");
        check(Calls(dry, "TryGetComponent") && !Calls(dry, "GetPixels32") && !Calls(dry, "Create") &&
            dry.Parameters.Any(p => p.Name == "___submerged"),
            "dry custom originals can bypass texture generation without altering native water caching");
        check(Calls(water, "get_pivot") && Calls(water, "get_pixelsPerUnit") &&
            Calls(water, "GetPixels32") && !Calls(water, "GetPixel"),
            "water sprites retain pivot and scale using a bulk pixel pass");
        check(!Calls(Method("CustomEnemyWorldSpawner", "Populate"), "OrderBy") &&
            Calls(Method("CustomEnemyWorldSpawner", "Populate"), "TryDraw"),
            "compiled tile generation draws without sorting all turfs");
        check(!Calls(Method("CustomEnemyBossSpawner", "ContainsPosition"), "GetWorldTileTurfs") &&
            !Calls(Method("CustomEnemyTimedSpawner", "ReconcileForTile"), "FindObjectsOfType"),
            "boss music and timed waves avoid full turf and scene scans");
        check(Calls(Method("CustomEnemyEditorUI", "SaveCurrent"), "Commit") &&
            !Calls(Method("CustomEnemyEditorUI", "SaveCurrent"), "RefreshDocuments"),
            "editor commits caches and JSON without reloading every pack");
        check(Calls(Method("CustomEnemyItemResolver", "ApplyRequestedQuality"), "SetQuality") &&
            Calls(Method("CustomEnemyLootDropper", "RandomizeQuality"), "SetQuality"),
            "explicit and automatic loot tiers use native multi-component quality updates");
    }
}
