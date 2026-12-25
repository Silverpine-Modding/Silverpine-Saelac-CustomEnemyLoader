using SilverpineMods.CustomEnemyLoader;
using UnityEngine;

// Minimal component lookup and activation observations; no Unity scene needed.
namespace UnityEngine
{
    internal enum HideFlags { None, HideAndDontSave }
    internal sealed class GameObject(params object[] components) : Object
    {
        internal HideFlags hideFlags = HideFlags.HideAndDontSave;
        internal int Activations;
        internal Action? OnEnable;
        internal void SetActive(bool active)
        {
            if (!active) throw new InvalidOperationException("Unexpected deactivation");
            Activations++;
            OnEnable?.Invoke();
        }
        internal bool TryGetComponent<T>(out T component) where T : class
        {
            component = components.OfType<T>().FirstOrDefault()!;
            return component != null;
        }
    }
}

namespace SilverpineMods.CustomEnemyLoader
{
    internal sealed class CustomEnemyIdentity { }
    internal sealed class CustomEnemyTimedIdentity { internal string ruleKey = ""; }
    internal sealed class TurfRegistrar
    {
        internal int Registrations;
        internal void Register() => Registrations++;
    }
    internal static class CustomEnemyBossState
    {
        internal static readonly List<string> Killed = new();
        internal static void MarkKilled(string key) => Killed.Add(key);
    }
}

internal static class DebugPlacementChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string key = "example:enemy:boss:boss_1";
        var nativeRegistrar = new TurfRegistrar();
        var native = new GameObject(nativeRegistrar);
        check(ReferenceEquals(native, EnemyPlacement.FinishDebugPlacement(native)) &&
            native.Activations == 0 && nativeRegistrar.Registrations == 0 && native.hideFlags == HideFlags.HideAndDontSave,
            "unrelated debug prefabs pass through untouched");

        var registrar = new TurfRegistrar();
        var enemy = new GameObject(new CustomEnemyIdentity(), registrar);
        check(ReferenceEquals(enemy, EnemyPlacement.FinishDebugPlacement(enemy)) &&
            enemy.Activations == 1 && enemy.hideFlags == HideFlags.None && registrar.Registrations == 1,
            "custom debug placement activates and registers the same clone exactly once");

        var boss = new CustomEnemyBossIdentity { bossKey = key };
        var clone = new GameObject(new CustomEnemyIdentity(), boss);
        clone.OnEnable = () => check(!boss.HasWorldSpawn && clone.hideFlags == HideFlags.None,
            "debug boss is detached before any activation callback");
        EnemyPlacement.FinishDebugPlacement(clone);
        boss.RecordDefeat();
        check(clone.Activations == 1 && CustomEnemyBossState.Killed.Count == 0,
            "a debug kill does not defeat the one-time boss");

        // The saved prefab starts with the original key again before Deserialize.
        var restored = new CustomEnemyBossIdentity { bossKey = key };
        using var data = new MemoryStream();
        using var writer = new BinaryWriter(data);
        boss.Serialize(writer);
        writer.Flush();
        data.Position = 0;
        using var reader = new BinaryReader(data);
        restored.Deserialize(reader);
        restored.RecordDefeat();
        check(!restored.HasWorldSpawn && CustomEnemyBossState.Killed.Count == 0,
            "save/reload preserves debug isolation from live boss lookup and defeat history");

        var original = new CustomEnemyBossIdentity { bossKey = key };
        EnemyPlacement.Activate(new GameObject(new CustomEnemyIdentity(), original));
        original.RecordDefeat();
        check(original.HasWorldSpawn && CustomEnemyBossState.Killed.SequenceEqual(new[] { key }),
            "a normally placed one-time boss still records its own defeat");
        EnemyPlacement.FinishDebugPlacement(new GameObject(new CustomEnemyIdentity(), new CustomEnemyBossIdentity { bossKey = key }));
        check(CustomEnemyBossState.Killed.SequenceEqual(new[] { key }), "debug spawning cannot revive a defeated boss");

        var timed = new CustomEnemyTimedIdentity { ruleKey = "example:enemy:timed:night" };
        EnemyPlacement.FinishDebugPlacement(new GameObject(new CustomEnemyIdentity(), timed));
        check(timed.ruleKey == "", "debug-spawned timed variants cannot claim a scheduled wave");
    }
}
