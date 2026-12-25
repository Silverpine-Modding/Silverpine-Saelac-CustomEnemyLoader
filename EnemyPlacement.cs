#nullable enable
using System.IO;
using UnityEngine;

namespace SilverpineMods.CustomEnemyLoader;

public sealed partial class CustomEnemyBossIdentity
{
    public string bossKey = "";
    public bool respawnAfterDeath;

    internal bool HasWorldSpawn => !string.IsNullOrWhiteSpace(bossKey);

    internal void RecordDefeat()
    {
        if (HasWorldSpawn && !respawnAfterDeath)
            CustomEnemyBossState.MarkKilled(bossKey);
    }

    public void Serialize(BinaryWriter writer)
    {
        writer.Write(1);
        writer.Write(bossKey ?? "");
        writer.Write(respawnAfterDeath);
    }

    public void Deserialize(BinaryReader reader)
    {
        if (reader.ReadInt32() >= 1)
        {
            bossKey = reader.ReadString();
            respawnAfterDeath = reader.ReadBoolean();
        }
    }
}

internal static class EnemyPlacement
{
    // The debug callback gives us the clone, never the registered template.
    // Return that same object so other debug patches still see the normal result.
    internal static GameObject FinishDebugPlacement(GameObject instance)
    {
        if (instance == null || !instance.TryGetComponent<CustomEnemyIdentity>(out _))
            return instance!;

        // Both keys are serialized. A blank key keeps the copy independent after
        // a save or tile reload, without changing its prefab, combat or audio.
        if (instance.TryGetComponent<CustomEnemyBossIdentity>(out var boss))
        {
            boss.bossKey = "";
            boss.respawnAfterDeath = true;
        }
        if (instance.TryGetComponent<CustomEnemyTimedIdentity>(out var timed))
            timed.ruleKey = "";

        return Activate(instance);
    }

    internal static GameObject Activate(GameObject instance)
    {
        instance.hideFlags = HideFlags.None;
        instance.SetActive(true);
        if (instance.TryGetComponent<TurfRegistrar>(out var registrar))
            registrar.Register();
        return instance;
    }
}
