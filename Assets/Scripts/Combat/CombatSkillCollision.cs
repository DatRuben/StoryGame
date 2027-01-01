using UnityEngine;

public static class CombatSkillCollision
{
    public static bool TryResolveImpact(GameObject actor, Collider collider, out CombatHurtbox hurtbox)
    {
        hurtbox = null;

        if (collider == null)
            return false;

        if (actor != null && (collider.transform == actor.transform || collider.transform.IsChildOf(actor.transform)))
            return false;

        hurtbox = ResolveHurtbox(collider);

        return !collider.isTrigger || hurtbox != null;
    }

    public static CombatHurtbox ResolveHurtbox(Collider collider)
    {
        if (collider == null)
            return null;

        CombatHurtbox hurtbox = collider.GetComponentInParent<CombatHurtbox>();

        if (hurtbox != null)
            return hurtbox;

        EntityResources resources = collider.GetComponentInParent<EntityResources>();

        return resources != null ? resources.GetComponentInChildren<CombatHurtbox>(true) : null;
    }
}
