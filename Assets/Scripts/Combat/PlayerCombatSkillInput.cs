using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputRouter))]
[RequireComponent(typeof(InventoryInteractionController))]
public sealed class PlayerCombatSkillInput : MonoBehaviour
{
    private PlayerInputRouter inputRouter;
    private InventoryInteractionController inventoryInteractionController;
    private PlayerWeaponDeployment weaponDeployment;

    [SerializeField] private CombatSkillController skillController;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();

        if (inputRouter == null)
            return;

        inputRouter.Skill1Action.started += HandleSkill1;
        inputRouter.Skill2Action.started += HandleSkill2;
        inputRouter.Skill3Action.started += HandleSkill3;
        inputRouter.Skill4Action.started += HandleSkill4;

        inputRouter.Skill1Action.canceled += ReleaseSkill1;
        inputRouter.Skill2Action.canceled += ReleaseSkill2;
        inputRouter.Skill3Action.canceled += ReleaseSkill3;
        inputRouter.Skill4Action.canceled += ReleaseSkill4;
    }

    private void OnDisable()
    {
        if (inputRouter != null)
        {
            inputRouter.Skill1Action.started -= HandleSkill1;
            inputRouter.Skill2Action.started -= HandleSkill2;
            inputRouter.Skill3Action.started -= HandleSkill3;
            inputRouter.Skill4Action.started -= HandleSkill4;

            inputRouter.Skill1Action.canceled -= ReleaseSkill1;
            inputRouter.Skill2Action.canceled -= ReleaseSkill2;
            inputRouter.Skill3Action.canceled -= ReleaseSkill3;
            inputRouter.Skill4Action.canceled -= ReleaseSkill4;
        }

        if (skillController != null)
            skillController.CancelChanneledSkill();
    }

    private void Update()
    {
        if (InventoryMenuController.IsInventoryOpen && skillController != null)
            skillController.CancelChanneledSkill();
    }

    private void HandleSkill1(InputAction.CallbackContext context) => RequestSkill(0);
    private void HandleSkill2(InputAction.CallbackContext context) => RequestSkill(1);
    private void HandleSkill3(InputAction.CallbackContext context) => RequestSkill(2);
    private void HandleSkill4(InputAction.CallbackContext context) => RequestSkill(3);

    private void ReleaseSkill1(InputAction.CallbackContext context) => ReleaseSkill(0);
    private void ReleaseSkill2(InputAction.CallbackContext context) => ReleaseSkill(1);
    private void ReleaseSkill3(InputAction.CallbackContext context) => ReleaseSkill(2);
    private void ReleaseSkill4(InputAction.CallbackContext context) => ReleaseSkill(3);

    private void ReleaseSkill(int slotIndex)
    {
        if (skillController != null)
            skillController.ReleaseSkill(slotIndex);
    }

    private void RequestSkill(int slotIndex)
    {
        if (InventoryMenuController.IsInventoryOpen || skillController == null)
            return;

        InventoryItemInstance sourceItem = null;

        if (weaponDeployment != null && weaponDeployment.TryGetPrimaryDeployedWeapon(out InventoryItemInstance deployedWeapon))
            sourceItem = deployedWeapon;
        else if (inventoryInteractionController != null)
            sourceItem = inventoryInteractionController.SelectedItem;

        skillController.TryRequestSkill(slotIndex, sourceItem);
    }

    private void ResolveReferences()
    {
        if (inputRouter == null)
            inputRouter = GetComponent<PlayerInputRouter>();

        if (skillController == null)
            skillController = GetComponent<CombatSkillController>();

        if (inventoryInteractionController == null)
            inventoryInteractionController = GetComponent<InventoryInteractionController>();

        if (weaponDeployment == null)
            weaponDeployment = GetComponent<PlayerWeaponDeployment>();
    }
}