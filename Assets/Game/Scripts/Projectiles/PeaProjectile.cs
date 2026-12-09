using UnityEngine;

public class PeaProjectile : ProjectileBase
{
    private Vector3 direction = Vector3.right;
    private float turnAroundX;
    private float exitX;

    public override void Init(Vector3 direction, Cell cell, IEffect effect = null)
    {
        base.Init(direction, cell, effect);
        this.direction = direction;
        var grid = GridManager.Instance;
        turnAroundX = grid.GetHousePositionX();
        float spawnX = grid.GetCell(cell.Row, GridManager.ZombieSpawnCol).Position.x +
            ZombieManager.Instance.SpawnDistance;
        exitX = Mathf.Max(spawnX, grid.GetScreenPositionX()) + grid.ProjectileExitPadding;
    }

    void Update()
    {
        if (spawnCell == null) return;
        if (direction == Vector3.left && transform.position.x < turnAroundX)
            direction = Vector3.right;

        transform.Translate(direction * data.linearSpeed * Time.deltaTime);

        if (transform.position.x > exitX)
        {
            ReturnPool(playImpact: false);
            return;
        }
        UpdateShadow();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isReturned || spawnCell == null) return;
        if (!other.CompareTag("Zombie")) return;

        var zombie = other.GetComponent<ZombieBase>();
        if (zombie == null || zombie.IsDead || zombie.CellTracker.Row != spawnCell.Row) return;

        OnHitZombie(zombie);

        PlayHitSound(zombie);
        ReturnPool();
    }

    protected virtual void OnHitZombie(ZombieBase zombie)
    {
        if (onHitEffect != null)
            zombie.EffectController.ApplyEffect(onHitEffect);

        zombie.TakeDamage(data.damage, data.damageSource);
    }
}
