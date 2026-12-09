using System.Collections;
using UnityEngine;

public class CherryPeashooter : Peashooter
{
    [Header("Cherry Burst")]
    [SerializeField] private int shotsPerBurst = 1;
    [SerializeField] private float burstInterval = 0.14f;
    [SerializeField] private bool useSecondaryProjectile;
    [SerializeField] private PoolKey secondaryProjectileKey;

    private Coroutine burstCoroutine;

    public void ConfigureCherry(int shots, float interval, PoolKey cherryProjectileKey, PoolKey? altProjectileKey = null)
    {
        shotsPerBurst = Mathf.Max(1, shots);
        burstInterval = Mathf.Max(0.05f, interval);
        projectileKey = cherryProjectileKey;
        useSecondaryProjectile = altProjectileKey.HasValue;
        if (altProjectileKey.HasValue)
            secondaryProjectileKey = altProjectileKey.Value;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
            burstCoroutine = null;
        }
    }

    protected override void FireProjectile()
    {
        if (shotsPerBurst <= 1)
        {
            base.FireProjectile();
            return;
        }

        if (burstCoroutine != null)
            StopCoroutine(burstCoroutine);
        burstCoroutine = StartCoroutine(FireBurstRoutine());
    }

    protected override IEffect CreateProjectileEffect()
    {
        if (PlantType == PlantType.FrostfirePea && projectileKey == PoolKey.SnowpeaProjectile)
        {
            var snowpea = PlantManager.Instance.TryGetPlantData(PlantType.Snowpea);
            return snowpea?.CreateOnHitEffect();
        }
        return base.CreateProjectileEffect();
    }

    private IEnumerator FireBurstRoutine()
    {
        PoolKey primaryKey = projectileKey;
        for (int i = 0; i < shotsPerBurst; i++)
        {
            if (IsGhost || OccupiedCell == null || !gameObject.activeInHierarchy)
            {
                projectileKey = primaryKey;
                yield break;
            }

            projectileKey = (useSecondaryProjectile && i % 2 == 1) ? secondaryProjectileKey : primaryKey;
            base.FireProjectile();

            if (i < shotsPerBurst - 1)
                yield return new WaitForSeconds(burstInterval);
        }

        projectileKey = primaryKey;
        burstCoroutine = null;
    }
}
