using System;
using UnityEngine;

[RequireComponent(typeof(PlayerWeaponLoadout))]

public sealed class CombatSkillLoadout : MonoBehaviour
{
    public const int StartingUnlockedSlots = 4;

    [Header("Skill Definitions")]
    [SerializeField]
    private SkillDefinitionLibrary skillDefinitionLibrary;

    private CharacterProfileData boundProfile;

    private PlayerWeaponLoadout weaponLoadout;

    public int LoadoutCount => boundProfile?.combatSkillLoadouts?.Length ?? 0;

    public int ActiveLoadoutIndex => weaponLoadout != null ? weaponLoadout.ActiveWeaponSetIndex : 0;
    public int UnlockedSlotCount => StartingUnlockedSlots;

    public event Action Changed;

    public void BindProfile(CharacterProfileData profile)
    {
        if (weaponLoadout == null)
            weaponLoadout = GetComponent<PlayerWeaponLoadout>();

        boundProfile = profile;
        boundProfile?.NormalizeCombatSkillData();

        Changed?.Invoke();
    }

    public CombatSkillDefinition GetSkill(int slotIndex)
    {
        return GetSkill(ActiveLoadoutIndex, slotIndex);
    }

    private void OnEnable()
    {
        weaponLoadout = GetComponent<PlayerWeaponLoadout>();

        if (weaponLoadout != null)
            weaponLoadout.Changed += HandleWeaponLoadoutChanged;

        Changed?.Invoke();
    }

    private void OnDisable()
    {
        if (weaponLoadout != null)
            weaponLoadout.Changed -= HandleWeaponLoadoutChanged;
    }

    private void HandleWeaponLoadoutChanged()
    {
        Changed?.Invoke();
    }

    public CombatSkillDefinition GetSkill(int loadoutIndex, int slotIndex)
    {
        if (boundProfile == null || skillDefinitionLibrary == null)
            return null;

        if (loadoutIndex < 0 || loadoutIndex >= LoadoutCount)
            return null;

        if (slotIndex < 0 || slotIndex >= UnlockedSlotCount)
            return null;

        CharacterCombatSkillLoadoutData loadout = boundProfile.combatSkillLoadouts[loadoutIndex];

        if (loadout?.skillIds == null || slotIndex >= loadout.skillIds.Length)
            return null;

        string skillId = loadout.skillIds[slotIndex];

        if (!boundProfile.HasLearnedCombatSkill(skillId))
            return null;

        return skillDefinitionLibrary.TryGetSkill(skillId, out CombatSkillDefinition skill) ? skill : null;
    }

    public bool TryAssignSkill(int loadoutIndex, int slotIndex, CombatSkillDefinition skill, out string error)
    {
        error = null;

        if (boundProfile == null)
        {
            error = "No character profile is bound.";
            return false;
        }

        EntityCombatState combatState = GetComponent<EntityCombatState>();
        CombatSkillController skillController = GetComponent<CombatSkillController>();

        if (combatState == null || skillController == null)
        {
            error = "Combat systems are unavailable.";
            return false;
        }

        if (combatState.IsInCombat || skillController.IsBusy)
        {
            error = "Skills cannot be changed during combat or an active skill.";
            return false;
        }

        CharacterCombatSkillLoadoutData[] loadouts = boundProfile.combatSkillLoadouts;

        if (loadouts == null || loadoutIndex < 0 || loadoutIndex >= loadouts.Length)
        {
            error = "Invalid skill loadout.";
            return false;
        }

        CharacterCombatSkillLoadoutData loadout = loadouts[loadoutIndex];

        if (loadout?.skillIds == null || slotIndex < 0 ||
            slotIndex >= UnlockedSlotCount || slotIndex >= loadout.skillIds.Length)
        {
            error = "Skill slot is unavailable.";
            return false;
        }

        if (skill != null)
        {
            if (skillDefinitionLibrary == null ||
                !skillDefinitionLibrary.TryGetSkill(skill.Id, out CombatSkillDefinition definition) ||
                definition != skill)
            {
                error = "Skill is not available in the Skill Definition Library.";
                return false;
            }

            if (!boundProfile.HasLearnedCombatSkill(skill.Id))
            {
                error = "This character has not learned the skill.";
                return false;
            }
        }

        string skillId = skill != null ? skill.Id : null;

        if (string.Equals(loadout.skillIds[slotIndex], skillId, StringComparison.OrdinalIgnoreCase))
            return true;

        loadout.skillIds[slotIndex] = skillId;

        CharacterSaveSystem.SaveProfile(boundProfile);
        Changed?.Invoke();

        return true;
    }
}
