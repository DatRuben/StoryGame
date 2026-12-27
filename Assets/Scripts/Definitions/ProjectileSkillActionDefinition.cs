using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Combat/Actions/Projectile")]
public sealed class ProjectileSkillActionDefinition : CombatSkillActionDefinition
{
    [Header("Delivery")]
    [SerializeField] private CombatProjectile projectilePrefab;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 35f;
    [SerializeField, Min(0.1f)] private float maximumRange = 35f;
    [SerializeField] private LayerMask collisionLayers = ~0;

    [Header("Firing")]
    [SerializeField] private bool repeatWhileHeld;
    [SerializeField, Min(0.02f)] private float firingInterval = 0.125f;

    [Header("Hit Effects")]
    [SerializeField] private List<CombatSkillHitEffectDefinition> hitEffects = new();

    public override bool IsChanneled => repeatWhileHeld;

    public override bool TryCreateExecution(CombatSkillActionContext context, out CombatSkillExecution execution, out string error)
    {
        execution = null;
        error = "";

        if (context == null || context.Actor == null || context.Origin == null)
        {
            error = "Projectile action requires an actor and origin.";
            return false;
        }

        if (projectilePrefab == null || !projectilePrefab.gameObject.activeSelf || !projectilePrefab.enabled)
        {
            error = "Projectile action requires an active projectile prefab.";
            return false;
        }

        if (!TryResolveHitEffects(hitEffects, out List<ICombatSkillHitEffect> resolvedEffects, out error))
            return false;

        execution = new ProjectileSkillExecution(
            context,
            projectilePrefab,
            Mathf.Max(0.1f, projectileSpeed),
            Mathf.Max(0.1f, maximumRange),
            Mathf.Max(0.02f, firingInterval),
            collisionLayers.value,
            resolvedEffects
        );

        return true;
    }
}