using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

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
    [SerializeField] private TMP_Dropdown loadoutDropdown;
    [SerializeField] private TMP_Dropdown slotDropdown;
    [SerializeField] private Button assignSkillButton;
    [SerializeField] private Button clearSlotButton;
    [SerializeField] private TMP_Text assignmentStatusText;

    private readonly List<SkillButtonUI> spawnedButtons = new();

    private PlayerCharacterProfile characterProfile;
    private CombatSkillLoadout combatSkillLoadout;
    private CombatSkillDefinition selectedSkill;

    private void OnDestroy()
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;

        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed -= HandleLoadoutChanged;
    }

    public void BindPlayer(PlayerCharacterProfile profile, CombatSkillLoadout loadout)
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;

        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed -= HandleLoadoutChanged;

        characterProfile = profile;
        combatSkillLoadout = loadout;

        if (characterProfile != null)
            characterProfile.CombatSkillsChanged += HandleCombatSkillsChanged;

        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed += HandleLoadoutChanged;

        RefreshIfOpen();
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

        if (loadoutDropdown != null)
            loadoutDropdown.onValueChanged.AddListener(HandleAssignmentLoadoutChanged);

        if (slotDropdown != null)
            slotDropdown.onValueChanged.AddListener(HandleAssignmentSlotChanged);

        if (assignSkillButton != null)
            assignSkillButton.onClick.AddListener(HandleAssignSkill);

        if (clearSlotButton != null)
            clearSlotButton.onClick.AddListener(HandleClearSlot);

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

        if (loadoutDropdown != null)
            loadoutDropdown.onValueChanged.RemoveListener(HandleAssignmentLoadoutChanged);

        if (slotDropdown != null)
            slotDropdown.onValueChanged.RemoveListener(HandleAssignmentSlotChanged);

        if (assignSkillButton != null)
            assignSkillButton.onClick.RemoveListener(HandleAssignSkill);

        if (clearSlotButton != null)
            clearSlotButton.onClick.RemoveListener(HandleClearSlot);
    }

    private void HandleLoadoutChanged()
    {
        if (isActiveAndEnabled)
            RefreshAssignmentControls();
    }

    private void HandleAssignmentLoadoutChanged(int value)
    {
        SetAssignmentStatus("");
        RefreshAssignmentControls();
    }

    private void HandleAssignmentSlotChanged(int value)
    {
        SetAssignmentStatus("");
        RefreshAssignmentButtons();
    }

    private void RefreshAssignmentControls()
    {
        if (loadoutDropdown == null || slotDropdown == null)
            return;

        int loadoutCount = combatSkillLoadout != null ? combatSkillLoadout.LoadoutCount : 0;
        int selectedLoadout = Mathf.Clamp(loadoutDropdown.value, 0, Mathf.Max(0, loadoutCount - 1));

        List<string> loadoutOptions = new();

        for (int i = 0; i < loadoutCount; i++)
            loadoutOptions.Add($"Loadout {i + 1}");

        loadoutDropdown.ClearOptions();
        loadoutDropdown.AddOptions(loadoutOptions);
        loadoutDropdown.SetValueWithoutNotify(selectedLoadout);
        loadoutDropdown.RefreshShownValue();
        loadoutDropdown.interactable = loadoutCount > 0;

        int slotCount = loadoutCount > 0 ? combatSkillLoadout.UnlockedSlotCount : 0;
        int selectedSlot = Mathf.Clamp(slotDropdown.value, 0, Mathf.Max(0, slotCount - 1));

        List<string> slotOptions = new();

        for (int i = 0; i < slotCount; i++)
        {
            CombatSkillDefinition skill = combatSkillLoadout.GetSkill(selectedLoadout, i);
            string skillName = skill != null ? skill.name : "Empty";

            slotOptions.Add($"Slot {i + 1} - {skillName}");
        }

        slotDropdown.ClearOptions();
        slotDropdown.AddOptions(slotOptions);
        slotDropdown.SetValueWithoutNotify(selectedSlot);
        slotDropdown.RefreshShownValue();
        slotDropdown.interactable = slotCount > 0;

        RefreshAssignmentButtons();
    }

    private bool HasValidAssignmentSlot()
    {
        return combatSkillLoadout != null &&
               loadoutDropdown != null &&
               slotDropdown != null &&
               loadoutDropdown.value >= 0 &&
               loadoutDropdown.value < combatSkillLoadout.LoadoutCount &&
               slotDropdown.value >= 0 &&
               slotDropdown.value < combatSkillLoadout.UnlockedSlotCount;
    }

    private void RefreshAssignmentButtons()
    {
        bool validSlot = HasValidAssignmentSlot();

        if (assignSkillButton != null)
            assignSkillButton.interactable = validSlot && selectedSkill != null && GetLearnedStatus(selectedSkill) == true;

        if (clearSlotButton != null)
            clearSlotButton.interactable = validSlot;
    }

    private void HandleAssignSkill()
    {
        if (selectedSkill == null || GetLearnedStatus(selectedSkill) != true)
            return;

        AssignSelectedSlot(selectedSkill);
    }

    private void HandleClearSlot()
    {
        AssignSelectedSlot(null);
    }

    private void AssignSelectedSlot(CombatSkillDefinition skill)
    {
        if (!HasValidAssignmentSlot())
            return;

        if (!combatSkillLoadout.TryAssignSkill(loadoutDropdown.value, slotDropdown.value, skill, out string error))
        {
            SetAssignmentStatus(error);
            return;
        }

        SetAssignmentStatus(skill != null ? $"{skill.name} assigned." : "Slot cleared.");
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

        SetAssignmentStatus("");
        RefreshAssignmentControls();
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
