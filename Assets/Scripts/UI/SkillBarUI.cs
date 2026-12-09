using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class SkillBarUI : MonoBehaviour
{
    [SerializeField] private Transform slotParent;
    [SerializeField] private SkillSlotUI slotPrefab;
    [SerializeField] private TMP_Text activeLoadoutText;

    private readonly List<SkillSlotUI> slots = new();

    private CombatSkillLoadout combatSkillLoadout;

    public void BindPlayer(CombatSkillLoadout loadout)
    {
        Unsubscribe();

        combatSkillLoadout = loadout;

        if (isActiveAndEnabled)
        {
            Subscribe();
            Refresh();
        }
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
    }

    private void ResizeSlots(int slotCount)
    {
        while (slots.Count > slotCount)
        {
            int lastIndex = slots.Count - 1;

            SkillSlotUI slot = slots[lastIndex];
            slots.RemoveAt(lastIndex);

            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
        }

        while (slots.Count < slotCount)
        {
            SkillSlotUI slot = Instantiate(slotPrefab, slotParent);
            slots.Add(slot);
        }
    }
}