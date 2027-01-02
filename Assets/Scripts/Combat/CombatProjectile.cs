using System.Collections.Generic;
using UnityEngine;

public sealed class CombatProjectile : MonoBehaviour
{
    private float collisionRadius;

    private static readonly RaycastHit[] sweepBuffer = new RaycastHit[16];
    private static readonly Collider[] overlapBuffer = new Collider[16];

    private CombatSkillActionContext context;
    private IReadOnlyList<ICombatSkillHitEffect> hitEffects;

    private float speed;
    private float maximumRange;
    private float referenceRange;
    private float distanceTravelled;
    private int collisionLayers;
    private EntityAffiliation sourceAffiliation;
    private CombatHurtbox homingTarget;
    private float homingTurnSpeed;

    private bool initialized;

    public void Initialize(CombatSkillActionContext context, IReadOnlyList<ICombatSkillHitEffect> hitEffects, float speed, float maximumRange, float referenceRange, int collisionLayers, 
        float collisionRadius, CombatHurtbox homingTarget, float homingTurnSpeed)
    {
        this.context = context;
        this.hitEffects = hitEffects;
        this.speed = speed;
        this.maximumRange = maximumRange;
        this.referenceRange = referenceRange;
        this.collisionLayers = collisionLayers;
        this.collisionRadius = collisionRadius;
        this.homingTarget = homingTarget;
        this.homingTurnSpeed = homingTurnSpeed;

        sourceAffiliation = homingTarget != null
            ? context.Actor.GetComponentInParent<EntityAffiliation>()
            : null;

        distanceTravelled = 0f;
        initialized = true;
    }

    private void FixedUpdate()
    {
        if (!initialized)
            return;

        if (context.Actor == null)
        {
            Expire();
            return;
        }

        float remainingRange = maximumRange - distanceTravelled;
        float travelDistance = Mathf.Min(speed * Time.fixedDeltaTime, remainingRange);

        if (travelDistance <= 0f)
        {
            Expire();
            return;
        }

        Vector3 position = transform.position;

        if (homingTarget != null && CombatTargetResolver.TryGetTargetPoint(sourceAffiliation, homingTarget, out Vector3 targetPoint))
        {
            Vector3 targetDirection = targetPoint - position;

            if (targetDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, homingTurnSpeed * Time.fixedDeltaTime);
            }
        }

        Vector3 direction = transform.forward;

        if (TryGetOverlap(position, out CombatHurtbox overlappingTarget, out Vector3 overlapPoint))
        {
            Impact(overlappingTarget, overlapPoint, direction, distanceTravelled);
            return;
        }

        if (TryGetSweep(position, direction, travelDistance, out RaycastHit hit, out CombatHurtbox target))
        {
            transform.position = position + direction * hit.distance;

            Impact(target, hit.point, direction, distanceTravelled + hit.distance);
            return;
        }

        transform.position = position + direction * travelDistance;
        distanceTravelled += travelDistance;

        if (distanceTravelled >= maximumRange)
            Expire();
    }

    private bool TryGetOverlap(Vector3 position, out CombatHurtbox target, out Vector3 point)
    {
        target = null;
        point = position;

        int count = Physics.OverlapSphereNonAlloc(position, collisionRadius, overlapBuffer, collisionLayers, QueryTriggerInteraction.Collide);

        Collider[] candidates = overlapBuffer;

        if (count == overlapBuffer.Length)
        {
            candidates = Physics.OverlapSphere(position, collisionRadius, collisionLayers, QueryTriggerInteraction.Collide);
            count = candidates.Length;
        }

        float nearestDistance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            Collider candidate = candidates[i];

            if (!CombatSkillCollision.TryResolveImpact(context.Actor, candidate, out CombatHurtbox hurtbox))
                continue;

            Vector3 candidatePoint = candidate.ClosestPoint(position);
            float distance = (candidatePoint - position).sqrMagnitude;

            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            target = hurtbox;
            point = candidatePoint;
        }

        return nearestDistance < float.PositiveInfinity;
    }

    private bool TryGetSweep(Vector3 position, Vector3 direction, float travelDistance, out RaycastHit impact, out CombatHurtbox target)
    {
        impact = default;
        target = null;

        int count = Physics.SphereCastNonAlloc(position, collisionRadius, direction, sweepBuffer, travelDistance, collisionLayers, QueryTriggerInteraction.Collide);

        RaycastHit[] candidates = sweepBuffer;

        if (count == sweepBuffer.Length)
        {
            candidates = Physics.SphereCastAll(position, collisionRadius, direction, travelDistance, collisionLayers, QueryTriggerInteraction.Collide);
            count = candidates.Length;
        }

        float nearestDistance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            RaycastHit candidate = candidates[i];

            if (candidate.distance >= nearestDistance)
                continue;

            if (!CombatSkillCollision.TryResolveImpact(context.Actor, candidate.collider, out CombatHurtbox hurtbox))
                continue;

            nearestDistance = candidate.distance;
            impact = candidate;
            target = hurtbox;
        }

        return nearestDistance < float.PositiveInfinity;
    }

    private void Impact(CombatHurtbox target, Vector3 point, Vector3 direction, float distance)
    {
        Expire();

        if (target == null)
            return;

        CombatSkillHitContext hitContext = new CombatSkillHitContext(context, target, point, direction, distance, referenceRange);

        foreach (ICombatSkillHitEffect effect in hitEffects)
            effect.Apply(hitContext);
    }

    private void Expire()
    {
        initialized = false;
        Destroy(gameObject);
    }
}