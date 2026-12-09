using Spine;
using UnityEngine;

public class Splitpea : Peashooter
{
    [SerializeField] private Transform backAtkPoint;

    protected override void OnSpineEvent(TrackEntry trackEntry, Spine.Event e)
    {
        if (IsGhost) return;
        base.OnSpineEvent(trackEntry, e);

        if (e.Data.Name == AnimEvents.EVENT_BACK_ATTACK)
        {
            onPlantAttack.Raise(attackType);
            VisualHandler?.PlayAttackRecoil(true);
            Vector3 spawnPos = backAtkPoint != null ? backAtkPoint.position : transform.position + Vector3.left * 0.4f;
            if (VisualHandler != null) spawnPos = VisualHandler.GetAttackPosition(spawnPos, true);
            var pea = PoolManager.Instance.Get<PeaProjectile>(projectileKey, spawnPos, Quaternion.identity);
            if (pea == null) return;
            var effect = pea.HasEffect ? Data.CreateOnHitEffect() : null;
            pea.Init(Vector3.left, OccupiedCell, effect);
            pea.SetShooterVisual(PlantType, true);
        }
    }
}
