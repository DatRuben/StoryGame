using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SkillBarUI : MonoBehaviour
{
    [SerializeField] private Transform slotParent;
    [SerializeField] private SkillSlotUI slotPrefab;
    [SerializeField] private TMP_Text activeLoadoutText;
    [SerializeField] private CanvasGroup slotInteractionGroup;

    [Header("Casting Progress")]
    [SerializeField] private GameObject castingProgressRoot;
    [SerializeField] private Image castingProgressFill;
    [SerializeField] private TMP_Text castingSkillNameText;

    private readonly List<SkillSlotUI> slots = new();

    private CombatSkillLoadout combatSkillLoadout;
    private CombatSkillController combatSkillController;
    public event Action<int, PointerEventData.InputButton> SlotClicked;

    public void SetSlotInteractionEnabled(bool enabled)
    {
        if (slotInteractionGroup != null)
            slotInteractionGroup.blocksRaycasts = enabled;
    }

    private void HandleSlotClicked(int slotIndex, PointerEventData.InputButton button)
    {
        SlotClicked?.Invoke(slotIndex, button);
    }

    public void BindPlayer(CombatSkillLoadout loadout, CombatSkillController controller)
    {
        Unsubscribe();

        combatSkillLoadout = loadout;
        combatSkillController = controller;

        if (isActiveAndEnabled)
        {
            Subscribe();
            Refresh();
        }
    }

    private void Update()
    {
        RefreshCooldowns();
        RefreshCastingProgress();
    }

    private void RefreshCooldowns()
    {
        foreach (SkillSlotUI slot in slots)
        {
            if (combatSkillController != null && combatSkillController.TryGetCooldown(slot.Skill, out float remainingTime, out float remainingFraction))
                slot.SetCooldown(remainingTime, remainingFraction);
            else
                slot.SetCooldown(0f, 0f);
        }
    }

    private void RefreshCastingProgress()
    {
        bool isCasting = combatSkillController != null && combatSkillController.IsCasting;

        if (castingProgressRoot != null && castingProgressRoot.activeSelf != isCasting)
            castingProgressRoot.SetActive(isCasting);

        if (!isCasting)
            return;

        if (castingProgressFill != null)
            castingProgressFill.fillAmount = combatSkillController.CastingProgress01;

        if (castingSkillNameText != null)
            castingSkillNameText.text = combatSkillController.CastingSkill.name;
    }

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed += Refresh;
    }

    private void Unsubscribe()
    {
        if (combatSkillLoadout != null)
            combatSkillLoadout.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (slotParent == null || slotPrefab == null)
            return;

        bool hasLoadout = combatSkillLoadout != null && combatSkillLoadout.LoadoutCount > 0;
        int slotCount = hasLoadout ? combatSkillLoadout.UnlockedSlotCount : 0;

        ResizeSlots(slotCount);

        for (int i = 0; i < slots.Count; i++)
            slots[i].Bind(i, combatSkillLoadout.GetSkill(i));

        if (activeLoadoutText != null)
            activeLoadoutText.text = hasLoadout ? $"Loadout {combatSkillLoadout.ActiveLoadoutIndex + 1}" : "";

        RefreshCooldowns();
        RefreshCastingProgress();
    }

    private void ResizeSlots(int slotCount)
    {
        while (slots.Count > slotCount)
        {
            int lastIndex = slots.Count - 1;

            SkillSlotUI slot = slots[lastIndex];
            slots.RemoveAt(lastIndex);

            slot.Clicked -= HandleSlotClicked;
            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
        }

        while (slots.Count < slotCount)
        {
            SkillSlotUI slot = Instantiate(slotPrefab, slotParent);
            slot.Clicked += HandleSlotClicked;
            slots.Add(slot);
        }
    }
}