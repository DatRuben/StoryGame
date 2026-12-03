using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class SkillButtonUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private Image skillIconImage;
    [SerializeField] private GameObject selectedIndicator;

    public Button Button => button;
    public CombatSkillDefinition Skill { get; private set; }

    public void Bind(CombatSkillDefinition skill, bool? learned)
    {
        Skill = skill;

        if (skillNameText != null)
        {
            skillNameText.text = skill.name;

            if (learned.HasValue)
                skillNameText.text += learned.Value ? " (Learned)" : " (Locked)";
        }

        if (skillIconImage != null)
        {
            skillIconImage.sprite = skill.icon;
            skillIconImage.enabled = skill.icon != null;
        }

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectedIndicator != null)
            selectedIndicator.SetActive(selected);
    }
}