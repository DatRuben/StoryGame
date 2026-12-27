using UnityEngine;
using System.Collections.Generic;

public abstract class CombatSkillActionDefinition :
    GameDefinition
{
    public abstract bool TryCreateExecution(
        CombatSkillActionContext context,
        out CombatSkillExecution execution,
        out string error);

    public virtual bool IsChanneled => false;

    protected static bool TryResolveHitEffects(IReadOnlyList<CombatSkillHitEffectDefinition> definitions, out List<ICombatSkillHitEffect> effects, out string error)
    {
        effects = new();
        error = "";

        if (definitions == null || definitions.Count == 0)
        {
            error = "Action has no hit effects.";
            return false;
        }

        foreach (CombatSkillHitEffectDefinition definition in definitions)
        {
            if (definition == null)
            {
                error = "Action contains a missing hit effect.";
                return false;
            }

            ICombatSkillHitEffect effect = definition.CreateRuntimeEffect();

            if (effect == null)
            {
                error = $"Could not resolve effect '{definition.name}'.";
                return false;
            }

            effects.Add(effect);
        }

        return true;
    }
}
