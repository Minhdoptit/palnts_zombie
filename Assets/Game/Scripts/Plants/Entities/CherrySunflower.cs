using UnityEngine;

public class CherrySunflower : PlantBase
{
    [SerializeField] private PoolKey sunKey = PoolKey.Sun;
    [SerializeField] private float produceInterval = 9f;
    [SerializeField] private int sunsPerCycle = 2;

    private float timer;

    protected override void OnPlaced()
    {
        timer = produceInterval * 0.5f;
    }

    private void Update()
    {
        if (IsGhost || OccupiedCell == null) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = produceInterval;
            ProduceSuns();
        }
    }

    private void ProduceSuns()
    {
        VisualHandler?.PlayAttackRecoil();
        for (int i = 0; i < sunsPerCycle; i++)
        {
            var sun = PoolManager.Instance.Get<Sun>(sunKey, transform.position + new Vector3(0f, 0.35f, 0f), Quaternion.identity);
            if (sun == null) continue;
            float offsetX = Random.Range(-0.9f, 0.9f);
            float offsetY = Random.Range(-0.8f, -0.35f);
            sun.InitCurved(OccupiedCell.transform.position + new Vector3(offsetX, offsetY, 0f));
        }
    }

    protected override void Die(ZombieBase zombie = null)
    {
        if (!IsGhost && OccupiedCell != null)
            PlantActivator.Instance?.Activate(PlantType.CherryBomb, OccupiedCell);
        base.Die(zombie);
    }
}
