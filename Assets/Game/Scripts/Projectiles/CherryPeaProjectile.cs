using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CherryPeaProjectile : PeaProjectile
{
    [Header("Cherry Explosion")]
    [SerializeField] private float splashRadius = 1.6f;
    private static Sprite[] fireFrames;

    public override void Init(Vector3 direction, Cell cell, IEffect effect = null)
    {
        base.Init(direction, cell, effect);
        TintSprites(Color.white);
        transform.localScale = Vector3.one * 1.15f;
        if (ProjectileKey == PoolKey.CherryRepeaterFireProjectile)
            StartCoroutine(AnimateFire());
    }

    private IEnumerator AnimateFire()
    {
        if (fireFrames == null)
        {
            var atlas = Resources.Load<Texture2D>("VFX/cherry_repeater_fire_pea");
            if (atlas == null) yield break;

            const int frameCount = 3;
            int width = atlas.width / frameCount;
            fireFrames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
                fireFrames[i] = Sprite.Create(atlas, new Rect(i * width, 0, width, atlas.height),
                    new Vector2(0.74f, 0.55f), width / 0.58f, 0, SpriteMeshType.FullRect);
        }

        var delay = new WaitForSeconds(0.045f);
        int frame = 0;
        while (true)
        {
            SetFlightSprite(fireFrames[frame]);
            frame = (frame + 1) % fireFrames.Length;
            yield return delay;
        }
    }

    protected override void OnHitZombie(ZombieBase directTarget)
    {
        bool leavesFlame = ProjectileKey == PoolKey.CherryRepeaterFireProjectile;
        base.OnHitZombie(directTarget);
        if (leavesFlame && !directTarget.IsDead)
            directTarget.VisualHandler.PlayBurn();
        if (!HasWordVisual || leavesFlame)
            SpawnMiniExplosion(transform.position, spawnCell != null ? spawnCell.Row : 0, leavesFlame);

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
            if (leavesFlame && !zombie.IsDead)
                zombie.VisualHandler.PlayBurn();
        }
    }

    private static void SpawnMiniExplosion(Vector3 position, int row, bool leavesFlame)
    {
        CharacterEffects.PlayBurst(position, 0,
            SortingOrderUtility.GetSortingOrder(LayerType.TopPlantEffect, row),
            leavesFlame ? new Color(1f, 0.69f, 0.17f) : new Color(1f, 0.38f, 0.28f), 9, 1.55f);
    }
}
