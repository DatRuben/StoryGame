using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EntityResources))]
public sealed class EntityAffiliation : MonoBehaviour
{
    [SerializeField] private CombatFactionDefinition faction;

    public CombatFactionDefinition Faction => faction;

    public bool IsHostileTo(EntityAffiliation target)
    {
        return target != null && target != this &&
            faction != null && faction.IsHostileTo(target.Faction);
    }
}