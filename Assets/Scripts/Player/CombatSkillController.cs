using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CombatSkillLoadout))]
[RequireComponent(typeof(PlayerGameplayState))]
[RequireComponent(typeof(EntityResources))]
public sealed class CombatSkillController : MonoBehaviour
{
    private CombatSkillLoadout skillLoadout;
    private PlayerGameplayState gameplayState;
    private EntityResources resources;

    private SkillUse currentUse;

    private readonly Dictionary<CombatSkillDefinition, SkillCooldown> skillCooldowns = new();

    public bool IsCasting => currentUse != null && !currentUse.HasBegun;
    public bool IsExecuting => currentUse != null && currentUse.HasBegun;
    public bool IsBusy => currentUse != null;

    public CombatSkillExecution ActiveExecution => IsExecuting ? currentUse.Execution : null;
    public CombatSkillDefinition CastingSkill => IsCasting ? currentUse.Skill.Definition : null;
    public float CastingProgress01 => IsCasting ? currentUse.Progress : 0f;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (gameplayState != null)
            gameplayState.OnCapabilitiesInterrupted += HandleCapabilitiesInterrupted;
    }

    private void OnDisable()
    {
        if (gameplayState != null)
            gameplayState.OnCapabilitiesInterrupted -= HandleCapabilitiesInterrupted;

        CancelActiveExecution();
    }

    private void Update()
    {
        SkillUse use = currentUse;

        if (use == null)
            return;

        if (!CanContinue(use))
        {
            FinishUse(use, true);
            return;
        }

        if (!use.HasBegun)
        {
            float castSpeed = CombatValueResolver.ResolveMultiplier(gameObject, CombatValueType.CastSpeed);

            use.AdvanceCast(Time.deltaTime, castSpeed);

            if (use.Progress >= 1f)
                BeginExecution(use);

            return;
        }

        use.Execution.Tick(Time.deltaTime);

        if (currentUse == use && use.Execution.IsComplete)
            FinishUse(use, false);
    }

    public bool TryRequestSkill(int slotIndex, InventoryItemInstance sourceItem = null)
    {
        ResolveReferences();

        if (!isActiveAndEnabled || skillLoadout == null || gameplayState == null || resources == null || IsBusy)
            return false;

        if (!gameplayState.Allows(PlayerGameplayCapability.Combat))
            return false;

        CombatSkillDefinition definition = skillLoadout.GetSkill(slotIndex);

        if (definition == null || IsOnCooldown(definition))
            return false;

        CombatSkillRequestContext request = new CombatSkillRequestContext(gameObject, definition, sourceItem);

        if (!CombatSkillResolver.TryResolve(request, out ResolvedCombatSkill skill, out string resolveError))
        {
            Debug.LogError(resolveError, this);
            return false;
        }

        if (!resources.CanSpendAether(skill.AetherCost))
            return false;

        if (!CombatSkillOriginResolver.TryResolve(request, skill, out CombatSkillOrigin origin, out string originError))
        {
            Debug.LogError(originError, this);
            return false;
        }

        if (skill.Action == null)
        {
            Debug.LogError($"Skill '{skill.SkillName}' has no gameplay action.", this);
            return false;
        }

        CombatSkillActionContext context = new CombatSkillActionContext(gameObject, skill, sourceItem, origin, resources);

        if (!skill.Action.TryCreateExecution(context, out CombatSkillExecution execution, out string executionError))
        {
            Debug.LogError(executionError, this);
            return false;
        }

        if (execution == null)
            return false;

        currentUse = new SkillUse(slotIndex, context, execution);

        return skill.CastTime > 0f || BeginExecution(currentUse);
    }

    public void ReleaseSkill(int slotIndex)
    {
        if (currentUse == null || currentUse.SlotIndex != slotIndex)
            return;

        CancelChanneledSkill();
    }

    public void CancelChanneledSkill()
    {
        if (currentUse != null && currentUse.Skill.IsChanneled)
            FinishUse(currentUse, true);
    }

    private bool CanContinue(SkillUse use)
    {
        if (gameplayState == null || !gameplayState.Allows(PlayerGameplayCapability.Combat))
            return false;

        bool requiresOrigin = !use.HasBegun || use.Skill.IsChanneled;

        if (requiresOrigin && use.Skill.OriginSource != CombatSkillOriginSource.None)
            return use.Context.Origin != null && use.Context.Origin.TryGetPose(out _);

        return true;
    }

    private bool BeginExecution(SkillUse use)
    {
        if (!CanContinue(use))
        {
            FinishUse(use, true);
            return false;
        }

        if (!use.Context.TrySpendAetherCost())
        {
            FinishUse(use, true);
            return false;
        }

        if (currentUse != use)
        {
            resources.AddAether(use.Skill.AetherCost);
            return false;
        }

        if (!use.Execution.TryBegin(out string beginError))
        {
            resources.AddAether(use.Skill.AetherCost);
            FinishUse(use, true);

            Debug.LogError(beginError, this);
            return false;
        }

        use.HasBegun = true;

        if (!use.Skill.IsChanneled || currentUse != use)
            StartCooldown(use.Skill);

        if (use.Execution.IsComplete)
            FinishUse(use, false);

        return true;
    }

    private void FinishUse(SkillUse use, bool cancel)
    {
        if (currentUse != use)
            return;

        currentUse = null;

        if (use.HasBegun && use.Skill.IsChanneled)
            StartCooldown(use.Skill);

        if (cancel)
            use.Execution.Cancel();
    }

    private void StartCooldown(ResolvedCombatSkill skill)
    {
        skillCooldowns[skill.Definition] = new SkillCooldown(Time.time + skill.Cooldown, skill.Cooldown);
    }

    public bool IsOnCooldown(CombatSkillDefinition definition)
    {
        return TryGetCooldown(definition, out _, out _);
    }

    public float GetRemainingCooldown(CombatSkillDefinition definition)
    {
        TryGetCooldown(definition, out float remainingTime, out _);
        return remainingTime;
    }

    public bool TryGetCooldown(CombatSkillDefinition definition, out float remainingTime, out float remainingFraction)
    {
        remainingTime = 0f;
        remainingFraction = 0f;

        if (definition == null || !skillCooldowns.TryGetValue(definition, out SkillCooldown cooldown))
            return false;

        remainingTime = Mathf.Max(0f, cooldown.ReadyTime - Time.time);

        if (remainingTime <= 0f || cooldown.Duration <= 0f)
            return false;

        remainingFraction = Mathf.Clamp01(remainingTime / cooldown.Duration);

        return true;
    }

    private void HandleCapabilitiesInterrupted(PlayerGameplayCapability capabilities)
    {
        if ((capabilities & PlayerGameplayCapability.Combat) != 0)
            CancelActiveExecution();
    }

    public void CancelActiveExecution()
    {
        if (currentUse != null)
            FinishUse(currentUse, true);
    }

    private void ResolveReferences()
    {
        if (skillLoadout == null)
            skillLoadout = GetComponent<CombatSkillLoadout>();

        if (gameplayState == null)
            gameplayState = GetComponent<PlayerGameplayState>();

        if (resources == null)
            resources = GetComponent<EntityResources>();
    }

    private readonly struct SkillCooldown
    {
        public float ReadyTime { get; }
        public float Duration { get; }

        public SkillCooldown(float readyTime, float duration)
        {
            ReadyTime = readyTime;
            Duration = duration;
        }
    }

    private sealed class SkillUse
    {
        public int SlotIndex { get; }
        public CombatSkillActionContext Context { get; }
        public CombatSkillExecution Execution { get; }

        public ResolvedCombatSkill Skill => Context.Skill;

        public bool HasBegun { get; set; }
        public float Progress { get; private set; }

        public SkillUse(int slotIndex, CombatSkillActionContext context, CombatSkillExecution execution)
        {
            SlotIndex = slotIndex;
            Context = context;
            Execution = execution;
        }

        public void AdvanceCast(float deltaTime, float castSpeedMultiplier)
        {
            if (Skill.CastTime <= 0f)
            {
                Progress = 1f;
                return;
            }

            Progress = Mathf.Clamp01(Progress + Mathf.Max(0f, deltaTime) * Mathf.Max(0f, castSpeedMultiplier) / Skill.CastTime);
        }
    }
}