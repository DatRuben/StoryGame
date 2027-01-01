using System.Collections.Generic;
using UnityEngine;

public sealed class ProjectileSkillExecution : CombatSkillExecution
{
    private readonly CombatSkillActionContext context;
    private readonly CombatProjectile projectilePrefab;
    private readonly float projectileSpeed;
    private readonly float maximumRange;
    private readonly float firingInterval;
    private readonly int collisionLayers;
    private readonly IReadOnlyList<ICombatSkillHitEffect> effects;

    private float timeUntilNextShot;

    public ProjectileSkillExecution(CombatSkillActionContext context, CombatProjectile projectilePrefab, float projectileSpeed, float maximumRange, float firingInterval, int collisionLayers, IReadOnlyList<ICombatSkillHitEffect> effects)
    {
        this.context = context;
        this.projectilePrefab = projectilePrefab;
        this.projectileSpeed = projectileSpeed;
        this.maximumRange = maximumRange;
        this.firingInterval = firingInterval;
        this.collisionLayers = collisionLayers;
        this.effects = effects;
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

        if (context.Actor == null || projectilePrefab == null || context.Origin == null || !context.Origin.TryGetPose(out pose))
            return false;

        effectiveRange = maximumRange * CombatValueResolver.ResolveMultiplier(context.Actor, CombatValueType.AttackRange);

        return effectiveRange > 0f;
    }

    private void Fire(Pose pose, float effectiveRange)
    {
        CombatProjectile projectile = Object.Instantiate(projectilePrefab, pose.position, pose.rotation);

        projectile.Initialize(context, effects, projectileSpeed, effectiveRange, maximumRange, collisionLayers);
    }
}