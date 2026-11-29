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

    private enum SkillFilter
    {
        All,
        Learned,
        Locked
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

    private readonly List<SkillButtonUI> spawnedButtons = new();

    private PlayerCharacterProfile characterProfile;
    private CombatSkillDefinition selectedSkill;

    private void OnDestroy()
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;
    }

    public void BindPlayer(PlayerCharacterProfile profile)
    {
        if (characterProfile != null)
            characterProfile.CombatSkillsChanged -= HandleCombatSkillsChanged;

        characterProfile = profile;

        if (characterProfile != null)
            characterProfile.CombatSkillsChanged += HandleCombatSkillsChanged;

        RefreshIfOpen();
    }

    private void HandleCombatSkillsChanged()
    {
        RefreshIfOpen();
    }

    private void Awake()
    {
        if (filterDropdown == null)
            return;

        filterDropdown.ClearOptions();
        filterDropdown.AddOptions(new List<string>(Enum.GetNames(typeof(SkillFilter))));
        filterDropdown.SetValueWithoutNotify((int)SkillFilter.All);
        filterDropdown.RefreshShownValue();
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

        RefreshIfOpen();
    }

    private void OnDisable()
    {
        if (searchInput != null)
            searchInput.onValueChanged.RemoveListener(HandleSearchChanged);

        if (filterDropdown != null)
            filterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);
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

        CombatSkillDefinition firstSkill = null;
        bool selectedSkillExists = false;

        foreach (CombatSkillDefinition skill in skillLibrary.SkillDefinitions)
        {
            if (skill == null || !MatchesFilters(skill))
                continue;

            if (firstSkill == null)
                firstSkill = skill;

            if (skill == selectedSkill)
                selectedSkillExists = true;

            SkillButtonUI button = Instantiate(skillButtonPrefab, skillListParent);
            button.Bind(skill, GetLearnedStatus(skill));

            CombatSkillDefinition capturedSkill = skill;
            button.Button.onClick.AddListener(() => SelectSkill(capturedSkill));

            spawnedButtons.Add(button);
        }

        SelectSkill(selectedSkillExists ? selectedSkill : firstSkill);
    }

    private void SelectSkill(
        CombatSkillDefinition skill)
    {
        selectedSkill = skill;

        foreach (SkillButtonUI button in spawnedButtons)
        {
            if (button != null)
                button.SetSelected(button.Skill == selectedSkill);
        }

        if (skillNameText != null)
        {
            skillNameText.text =
                skill != null
                    ? skill.name
                    : "No Skills";
        }

        if (skillDescriptionText != null)
        {
            skillDescriptionText.text =
                skill != null
                    ? skill.description
                    : "";
        }

        if (skillStatsText != null)
        {
            if (skill == null)
            {
                skillStatsText.text = "";
            }
            else
            {
                string status = "No Character";

                if (characterProfile?.ProfileData != null)
                {
                    status = characterProfile.ProfileData.HasLearnedCombatSkill(skill.Id)
                        ? "Learned"
                        : "Locked";
                }

                skillStatsText.text =
                    $"Status: {status}\n" +
                    $"Aether: {skill.aetherCost:0.#}\n" +
                    $"Cast Time: {skill.castTime:0.#}s\n" +
                    $"Cooldown: {skill.cooldown:0.#}s";
            }
        }

        if (skillIconImage != null)
        {
            skillIconImage.sprite =
                skill != null ? skill.icon : null;

            skillIconImage.enabled =
                skill != null && skill.icon != null;
        }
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
