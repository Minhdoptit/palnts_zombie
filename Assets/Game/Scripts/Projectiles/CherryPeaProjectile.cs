using System.Collections.Generic;
using UnityEngine;

public class CherryPeaProjectile : PeaProjectile
{
    [Header("Cherry Explosion")]
    [SerializeField] private float splashRadius = 1.6f;

    public override void Init(Vector3 direction, Cell cell, IEffect effect = null)
    {
        base.Init(direction, cell, effect);
        TintSprites(Color.white);
        transform.localScale = Vector3.one * 1.15f;
    }

    protected override void OnHitZombie(ZombieBase directTarget)
    {
        base.OnHitZombie(directTarget);
        if (!HasWordVisual && ProjectileKey != PoolKey.CherryPeashooterProjectile)
            SpawnMiniExplosion(transform.position, spawnCell != null ? spawnCell.Row : 0);

        if (data == null || data.aoeDamage <= 0 || spawnCell == null) return;

        var hits = Physics2D.OverlapCircleAll(transform.position, splashRadius);
        var damaged = new HashSet<ZombieBase> { directTarget };

        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Zombie")) continue;

            var zombie = hit.GetComponent<ZombieBase>();
            if (zombie == null || zombie.IsDead || damaged.Contains(zombie)) continue;

            int diffRow = Mathf.Abs(zombie.CellTracker.Row - spawnCell.Row);
            if (diffRow > data.rangeRow) continue;

            damaged.Add(zombie);
            if (onHitEffect != null)
                zombie.EffectController.ApplyEffect(new BurnInstantEffect());

            zombie.TakeDamage(data.aoeDamage, data.damageSource);
        }
    }

    protected override void OnImpact()
    {
        if (HasWordVisual)
        {
            base.OnImpact();
            return;
        }
        if (ProjectileKey == PoolKey.CherryPeashooterProjectile && spawnCell != null)
        {
            CharacterEffects.PlayMelonBurst(transform.position,
                SortingOrderUtility.GetSortingOrder(LayerType.TopPlantEffect, spawnCell.Row));
            return;
        }
        base.OnImpact();
    }

    private static void SpawnMiniExplosion(Vector3 position, int row)
    {
        CharacterEffects.PlayBurst(position, 0,
            SortingOrderUtility.GetSortingOrder(LayerType.TopPlantEffect, row),
            new Color(1f, 0.38f, 0.28f), 9, 1.55f);
    }
}
