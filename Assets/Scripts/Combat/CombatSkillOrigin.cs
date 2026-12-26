using UnityEngine;

public abstract class CombatSkillOrigin
{
    public abstract string Name { get; }

    public abstract bool TryGetPose(
        out Pose pose);
}

public sealed class TransformCombatSkillOrigin :
    CombatSkillOrigin
{
    private readonly Transform point;

    public override string Name =>
        point != null
            ? point.name
            : "Missing";

    public TransformCombatSkillOrigin(
        Transform point)
    {
        this.point = point;
    }

    public override bool TryGetPose(
        out Pose pose)
    {
        pose = default;

        if (point == null)
            return false;

        pose =
            new Pose(
                point.position,
                point.rotation
            );

        return true;
    }

    public sealed class HeldItemCombatSkillOrigin : CombatSkillOrigin
    {
        private readonly PlayerHeldItemPresenter presenter;
        private readonly InventoryItemInstance sourceItem;

        public override string Name => "Held Item Cast Point";

        public HeldItemCombatSkillOrigin(PlayerHeldItemPresenter presenter, InventoryItemInstance sourceItem)
        {
            this.presenter = presenter;
            this.sourceItem = sourceItem;
        }

        public override bool TryGetPose(out Pose pose)
        {
            pose = default;

            if (presenter == null || sourceItem == null || sourceItem.IsEmpty)
                return false;

            if (!presenter.TryGetHeldItemCastPoint(sourceItem, out Transform point) || point == null)
                return false;

            pose = new Pose(point.position, point.rotation);

            return true;
        }
    }
}