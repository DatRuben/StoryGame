using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Combat/Faction")]
public sealed class CombatFactionDefinition : GameDefinition
{
    [SerializeField] private List<CombatFactionDefinition> hostileFactions = new();

    public bool IsHostileTo(CombatFactionDefinition faction)
    {
        return faction != null && hostileFactions.Contains(faction);
    }
}