using UnityEngine;

public sealed class CombatSkillActionContext
{
    private readonly EntityResources resources;

    public GameObject Actor { get; }
    public ResolvedCombatSkill Skill { get; }
    public InventoryItemInstance SourceItem { get; }
    public CombatSkillOrigin Origin { get; }

    public CombatSkillActionContext(GameObject actor, ResolvedCombatSkill skill, InventoryItemInstance sourceItem, CombatSkillOrigin origin, EntityResources resources)
    {
        Actor = actor;
        Skill = skill;
        SourceItem = sourceItem;
        Origin = origin;
        this.resources = resources;
    }

    public bool TrySpendAetherCost()
    {
        return resources != null && resources.SpendAether(Skill.AetherCost);
    }

    public void RefundAetherCost()
    {
        if (resources != null && Skill.AetherCost > 0f)
            resources.AddAether(Skill.AetherCost);
    }
}