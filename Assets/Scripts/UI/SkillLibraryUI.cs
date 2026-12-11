using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using UnityEngine.EventSystems;

public sealed class SkillLibraryUI : MonoBehaviour
{
    [Header("Filtering")]
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private TMP_Dropdown filterDropdown;
    [SerializeField] private TMP_Dropdown sortDropdown;

    private enum SkillFilter
    {
        All,
        Learned,
        Locked
    }

    private enum SkillSort
    {
        NameAscending,
        NameDescending,
        AetherCost,
        CastTime,
        Cooldown
    }

    [Header("Data")]
    [SerializeField]
    private SkillDefinitionLibrary skillLibrary;

    [SerializeField]
    private Transform skillListParent;

    [SerializeField]
    private SkillButtonUI skillButtonPrefab;

    [Header("Selected Skill Details")]
    [SerializeField]
    private TMP_Text skillNameText;

    [SerializeField]
    private TMP_Text skillDescriptionText;

    [SerializeField]
    private TMP_Text skillStatsText;

    [SerializeField]
    private Image skillIconImage;

    [Header("Developer Tools")]
    [SerializeField] private Button devLearnSkillButton;

    [Header("Skill Assignment")]
    [SerializeField] private TMP_Text assignmentStatusText;

    private readonly List<SkillButtonUI> spawnedButtons = new();

    private PlayerCharacterProfile characterProfile;
    private CombatSkillLoadout combatSkillLoadout;
    private CombatSkillDefinition selectedSkill;
    private SkillBarUI skillBarUI;
    private InventoryMenuController inventoryMenuController;

    private void OnDestroy()
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;

        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed -= HandleLoadoutChanged;
    }

    public void BindPlayer(PlayerCharacterProfile profile, CombatSkillLoadout loadout, SkillBarUI skillBar, InventoryMenuController inventoryMenu)
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;

        UnsubscribeAssignmentControls();

        characterProfile = profile;
        combatSkillLoadout = loadout;
        skillBarUI = skillBar;
        inventoryMenuController = inventoryMenu;

        if (characterProfile != null)
            characterProfile.CombatSkillsChanged += HandleCombatSkillsChanged;

        if (isActiveAndEnabled)
            SubscribeAssignmentControls();

        RefreshIfOpen();
    }

    private void SubscribeAssignmentControls()
    {
        if (skillBarUI != null)
            skillBarUI.SlotClicked += HandleSkillSlotClicked;

        if (inventoryMenuController != null)
            inventoryMenuController.InventoryOpenChanged += HandleInventoryOpenChanged;

        RefreshSkillBarInteraction();
    }

    private void UnsubscribeAssignmentControls()
    {
        if (skillBarUI != null)
        {
            skillBarUI.SlotClicked -= HandleSkillSlotClicked;
            skillBarUI.SetSlotInteractionEnabled(false);
        }

        if (inventoryMenuController != null)
            inventoryMenuController.InventoryOpenChanged -= HandleInventoryOpenChanged;
    }

    private bool CanEditSkillBar()
    {
        return isActiveAndEnabled &&
               inventoryMenuController != null &&
               inventoryMenuController.IsOpen &&
               combatSkillLoadout != null &&
               combatSkillLoadout.LoadoutCount > 0;
    }

    private void RefreshSkillBarInteraction()
    {
        if (skillBarUI != null)
            skillBarUI.SetSlotInteractionEnabled(CanEditSkillBar());
    }

    private void HandleInventoryOpenChanged(bool open)
    {
        RefreshSkillBarInteraction();
    }

    private void HandleCombatSkillsChanged()
    {
        RefreshIfOpen();
    }

    private void Awake()
    {
        if (devLearnSkillButton != null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            devLearnSkillButton.gameObject.SetActive(true);
#else
    devLearnSkillButton.gameObject.SetActive(false);
#endif
        }

        if (filterDropdown != null)
        {
            filterDropdown.ClearOptions();
            filterDropdown.AddOptions(new List<string>(Enum.GetNames(typeof(SkillFilter))));
            filterDropdown.SetValueWithoutNotify((int)SkillFilter.All);
            filterDropdown.RefreshShownValue();
        }

        if (sortDropdown != null)
        {
            List<string> options = new();

            foreach (SkillSort sort in Enum.GetValues(typeof(SkillSort)))
                options.Add(GetSortLabel(sort));

            sortDropdown.ClearOptions();
            sortDropdown.AddOptions(options);
            sortDropdown.SetValueWithoutNotify((int)SkillSort.NameAscending);
            sortDropdown.RefreshShownValue();
        }
    }

    private string GetSortLabel(SkillSort sort)
    {
        return sort switch
        {
            SkillSort.NameAscending => "Name: A-Z",
            SkillSort.NameDescending => "Name: Z-A",
            SkillSort.AetherCost => "Aether Cost",
            SkillSort.CastTime => "Cast Time",
            SkillSort.Cooldown => "Cooldown",
            _ => sort.ToString()
        };
    }

    private void RefreshIfOpen()
    {
        if (!isActiveAndEnabled)
            return;

        if (skillLibrary == null || skillListParent == null || skillButtonPrefab == null)
        {
            Debug.LogWarning("SkillLibraryUI has missing references.", this);
            return;
        }

        Rebuild();
    }

    private void OnEnable()
    {
        if (searchInput != null)
            searchInput.onValueChanged.AddListener(HandleSearchChanged);

        if (filterDropdown != null)
            filterDropdown.onValueChanged.AddListener(HandleFilterChanged);

        if (sortDropdown != null)
            sortDropdown.onValueChanged.AddListener(HandleSortChanged);

        if (devLearnSkillButton != null)
            devLearnSkillButton.onClick.AddListener(HandleDevLearnSkill);

        SubscribeAssignmentControls();
        RefreshIfOpen();
    }

    private void OnDisable()
    {
        if (searchInput != null)
            searchInput.onValueChanged.RemoveListener(HandleSearchChanged);

        if (filterDropdown != null)
            filterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);

        if (sortDropdown != null)
            sortDropdown.onValueChanged.RemoveListener(HandleSortChanged);

        if (devLearnSkillButton != null)
            devLearnSkillButton.onClick.RemoveListener(HandleDevLearnSkill);

        UnsubscribeAssignmentControls();
    }

    private void HandleSkillSlotClicked(int slotIndex, PointerEventData.InputButton button)
    {
        if (!CanEditSkillBar())
            return;

        CombatSkillDefinition skill = null;

        if (button == PointerEventData.InputButton.Left)
        {
            if (selectedSkill == null || GetLearnedStatus(selectedSkill) != true)
            {
                SetAssignmentStatus("Select a learned skill first.");
                return;
            }

            skill = selectedSkill;
        }
        else if (button != PointerEventData.InputButton.Right)
        {
            return;
        }

        if (!combatSkillLoadout.TryAssignSkill(combatSkillLoadout.ActiveLoadoutIndex, slotIndex, skill, out string error))
        {
            SetAssignmentStatus(error);
            return;
        }

        SetAssignmentStatus(skill != null ? $"{skill.name} assigned to slot {slotIndex + 1}." : $"Slot {slotIndex + 1} cleared.");
    }

    private void SetAssignmentStatus(string message)
    {
        if (assignmentStatusText != null)
            assignmentStatusText.text = message;
    }

    private bool CanDevLearnSelectedSkill()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return selectedSkill != null && skillLibrary != null && GetLearnedStatus(selectedSkill) == false;
#else
    return false;
#endif
    }

    private void HandleDevLearnSkill()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!CanDevLearnSelectedSkill())
            return;

        if (!characterProfile.TryGrantCombatSkill(selectedSkill, skillLibrary, out string error))
            Debug.LogWarning(error, this);
#endif
    }

    private void RefreshDevLearnButton()
    {
        if (devLearnSkillButton != null)
            devLearnSkillButton.interactable = CanDevLearnSelectedSkill();
    }

    private List<CombatSkillDefinition> GetVisibleSkills()
    {
        List<CombatSkillDefinition> skills = new();

        foreach (CombatSkillDefinition skill in skillLibrary.SkillDefinitions)
        {
            if (skill != null && MatchesFilters(skill))
                skills.Add(skill);
        }

        SkillSort sort = sortDropdown != null ? (SkillSort)sortDropdown.value : SkillSort.NameAscending;

        skills.Sort((a, b) => CompareSkills(a, b, sort));

        return skills;
    }

    private int CompareSkills(CombatSkillDefinition a, CombatSkillDefinition b, SkillSort sort)
    {
        int comparison = sort switch
        {
            SkillSort.NameDescending => StringComparer.OrdinalIgnoreCase.Compare(b.name, a.name),
            SkillSort.AetherCost => a.aetherCost.CompareTo(b.aetherCost),
            SkillSort.CastTime => a.castTime.CompareTo(b.castTime),
            SkillSort.Cooldown => a.cooldown.CompareTo(b.cooldown),
            _ => StringComparer.OrdinalIgnoreCase.Compare(a.name, b.name)
        };

        if (comparison != 0)
            return comparison;

        return StringComparer.OrdinalIgnoreCase.Compare(a.name, b.name);
    }

    private void HandleSortChanged(int value)
    {
        RefreshIfOpen();
    }

    private void HandleSearchChanged(string value)
    {
        RefreshIfOpen();
    }

    private void HandleFilterChanged(int value)
    {
        RefreshIfOpen();
    }

    private bool? GetLearnedStatus(CombatSkillDefinition skill)
    {
        return characterProfile?.ProfileData?.HasLearnedCombatSkill(skill.Id);
    }

    private bool MatchesFilters(CombatSkillDefinition skill)
    {
        string search = searchInput != null ? searchInput.text.Trim() : "";

        if (!string.IsNullOrEmpty(search) &&
            skill.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
        {
            return false;
        }

        SkillFilter filter = filterDropdown != null
            ? (SkillFilter)filterDropdown.value
            : SkillFilter.All;

        bool? learned = GetLearnedStatus(skill);

        return filter switch
        {
            SkillFilter.Learned => learned == true,
            SkillFilter.Locked => learned == false,
            _ => true
        };
    }

    private void Rebuild()
    {
        ClearButtons();

        List<CombatSkillDefinition> visibleSkills = GetVisibleSkills();

        foreach (CombatSkillDefinition skill in visibleSkills)
        {
            SkillButtonUI button = Instantiate(skillButtonPrefab, skillListParent);
            button.Bind(skill, GetLearnedStatus(skill));
            button.Button.onClick.AddListener(() => SelectSkill(skill));

            spawnedButtons.Add(button);
        }

        SelectSkill(visibleSkills.Contains(selectedSkill) ? selectedSkill : visibleSkills.Count > 0 ? visibleSkills[0] : null);
    }

    private void SelectSkill(CombatSkillDefinition skill)
    {
        selectedSkill = skill;

        foreach (SkillButtonUI button in spawnedButtons)
        {
            if (button != null)
                button.SetSelected(button.Skill == selectedSkill);
        }

        if (skillNameText != null)
            skillNameText.text = skill != null ? skill.name : "No Skills";

        if (skillDescriptionText != null)
            skillDescriptionText.text = skill != null ? skill.description : "";

        if (skillStatsText != null)
            skillStatsText.text = skill != null ? GetSkillStatsText(skill) : "";

        if (skillIconImage != null)
        {
            skillIconImage.sprite = skill != null ? skill.icon : null;
            skillIconImage.enabled = skill != null && skill.icon != null;
        }

        RefreshDevLearnButton();

        SetAssignmentStatus(skill != null && GetLearnedStatus(skill) == true ? "Left-click a slot to assign. Right-click to clear." : "Select a learned skill to assign.");
    }

    private string GetSkillStatsText(CombatSkillDefinition skill)
    {
        string status = GetLearnedStatus(skill) switch
        {
            true => "Learned",
            false => "Locked",
            null => "No Character"
        };

        return $"Status: {status}\n" +
               $"Aether: {skill.aetherCost:0.#}\n" +
               $"Cast Time: {skill.castTime:0.#}s\n" +
               $"Cooldown: {skill.cooldown:0.#}s";
    }

    private void ClearButtons()
    {
        foreach (SkillButtonUI button in spawnedButtons)
        {
            if (button == null)
                continue;

            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }

        spawnedButtons.Clear();
    }
}
