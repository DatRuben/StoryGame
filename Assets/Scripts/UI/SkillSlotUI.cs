using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillSlotUI : MonoBehaviour
{
    [SerializeField] private TMP_Text slotNumberText;
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private Image skillIconImage;

    public void Bind(int slotIndex, CombatSkillDefinition skill)
    {
        if (slotNumberText != null)
            slotNumberText.text = (slotIndex + 1).ToString();

        if (skillNameText != null)
            skillNameText.text = skill != null ? skill.name : "Empty";

        if (skillIconImage != null)
        {
            skillIconImage.sprite = skill != null ? skill.icon : null;
            skillIconImage.enabled = skill != null && skill.icon != null;
        }
    }
}