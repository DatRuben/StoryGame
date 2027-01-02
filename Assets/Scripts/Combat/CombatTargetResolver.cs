using UnityEngine;

public static class CombatTargetResolver
{
    private static readonly Collider[] targetBuffer = new Collider[64];

    public static bool TryFindNearestHostile(EntityAffiliation source, Vector3 origin, float range, int layers, out CombatHurtbox target, out Vector3 targetPoint)
    {
        target = null;
        targetPoint = default;

        if (source == null)
            return false;

        int count = Physics.OverlapSphereNonAlloc(origin, range, targetBuffer, layers, QueryTriggerInteraction.Collide);
        Collider[] candidates = targetBuffer;

        if (count == targetBuffer.Length)
        {
            candidates = Physics.OverlapSphere(origin, range, layers, QueryTriggerInteraction.Collide);
            count = candidates.Length;
        }

        float nearestDistance = range * range;

        for (int i = 0; i < count; i++)
        {
            CombatHurtbox candidate = candidates[i].GetComponentInParent<CombatHurtbox>();

            if (!TryGetTargetPoint(source, candidate, out Vector3 point))
                continue;

            float distance = (point - origin).sqrMagnitude;

            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            target = candidate;
            targetPoint = point;
        }

        return target != null;
    }

    public static bool TryGetTargetPoint(EntityAffiliation source, CombatHurtbox target, out Vector3 point)
    {
        point = default;

        if (source == null || target == null || !target.isActiveAndEnabled)
            return false;

        EntityAffiliation affiliation = target.GetComponentInParent<EntityAffiliation>();

        if (!source.IsHostileTo(affiliation))
            return false;

        EntityResources resources = target.GetComponentInParent<EntityResources>();

        if (resources == null || !resources.IsInitialized || resources.IsHealthDepleted)
            return false;

        Collider collider = target.GetComponent<Collider>();

        if (collider == null || !collider.enabled)
            return false;

        point = collider.bounds.center;
        return true;
    }
}