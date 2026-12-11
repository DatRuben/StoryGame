using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class SkillSlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TMP_Text slotNumberText;
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private Image skillIconImage;

    private int slotIndex;

    public event Action<int, PointerEventData.InputButton> Clicked;

    public void Bind(int slotIndex, CombatSkillDefinition skill)
    {
        this.slotIndex = slotIndex;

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

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left || eventData.button == PointerEventData.InputButton.Right)
            Clicked?.Invoke(slotIndex, eventData.button);
    }
}