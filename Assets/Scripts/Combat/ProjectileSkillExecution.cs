using System.Collections.Generic;
using UnityEngine;

public sealed class ProjectileSkillExecution : CombatSkillExecution
{
    private readonly CombatSkillActionContext context;
    private readonly GameObject projectileVisualPrefab;
    private readonly float collisionRadius;
    private readonly float projectileSpeed;
    private readonly float maximumRange;
    private readonly float firingInterval;
    private readonly int collisionLayers;
    private readonly IReadOnlyList<ICombatSkillHitEffect> effects;
    private readonly float homingTurnSpeed;

    private float timeUntilNextShot;

    public ProjectileSkillExecution(CombatSkillActionContext context, GameObject projectileVisualPrefab, float collisionRadius, float projectileSpeed, float maximumRange, float firingInterval, int collisionLayers, float homingTurnSpeed, IReadOnlyList<ICombatSkillHitEffect> effects)
    {
        this.context = context;
        this.projectileVisualPrefab = projectileVisualPrefab;
        this.collisionRadius = collisionRadius;
        this.projectileSpeed = projectileSpeed;
        this.maximumRange = maximumRange;
        this.firingInterval = firingInterval;
        this.collisionLayers = collisionLayers;
        this.effects = effects;
        this.homingTurnSpeed = homingTurnSpeed;
    }

    public override bool TryBegin(out string error)
    {
        error = "";

        if (!TryPrepareShot(out Pose pose, out float effectiveRange))
        {
            error = "Projectile firing origin or range is unavailable.";
            return false;
        }

        Fire(pose, effectiveRange);

        timeUntilNextShot = firingInterval;
        IsComplete = !context.Skill.IsChanneled;

        return true;
    }

    public override void Tick(float deltaTime)
    {
        if (IsComplete)
            return;

        timeUntilNextShot -= deltaTime;

        while (!IsComplete && timeUntilNextShot <= 0f)
        {
            if (!TryPrepareShot(out Pose pose, out float effectiveRange))
            {
                Cancel();
                return;
            }

            if (!context.TrySpendAetherCost())
            {
                Cancel();
                return;
            }

            if (IsComplete)
            {
                context.RefundAetherCost();
                return;
            }

            Fire(pose, effectiveRange);

            timeUntilNextShot += firingInterval;
        }
    }

    private bool TryPrepareShot(out Pose pose, out float effectiveRange)
    {
        pose = default;
        effectiveRange = 0f;

        if (context.Actor == null || context.Origin == null || !context.Origin.TryGetPose(out pose))
            return false;

        effectiveRange = maximumRange * CombatValueResolver.ResolveMultiplier(context.Actor, CombatValueType.AttackRange);

        return effectiveRange > 0f;
    }

    private void Fire(Pose pose, float effectiveRange)
    {
        CombatHurtbox target = null;

        if (homingTurnSpeed > 0f)
        {
            EntityAffiliation affiliation = context.Actor.GetComponentInParent<EntityAffiliation>();

            if (CombatTargetResolver.TryFindNearestHostile(affiliation, pose.position, effectiveRange, collisionLayers, out target, out Vector3 targetPoint))
            {
                Vector3 direction = targetPoint - pose.position;

                if (direction.sqrMagnitude > 0.0001f)
                    pose.rotation = Quaternion.LookRotation(direction);
            }
        }

        GameObject projectileObject = new GameObject($"{context.Skill.SkillName} Projectile");

        projectileObject.transform.SetPositionAndRotation(pose.position, pose.rotation);

        CombatProjectile projectile = projectileObject.AddComponent<CombatProjectile>();

        projectile.Initialize(context, effects, projectileSpeed, effectiveRange, maximumRange, collisionLayers, collisionRadius, target, homingTurnSpeed);

        if (projectileVisualPrefab != null)
        {
            GameObject visual = Object.Instantiate(projectileVisualPrefab, projectileObject.transform, false);
            visual.transform.localScale *= collisionRadius * 2f;
        }
    }
}