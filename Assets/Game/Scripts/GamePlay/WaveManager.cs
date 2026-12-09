using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WaveManager : Singleton<WaveManager>
{
    [SerializeField] private WaveData[] waveDatas;
    //TODO: Variable Conventions
    [SerializeField] private int recentRowMemorySize = 3;
    [SerializeField] private float progressSize = 1.1f;
    [Header("Elemental Volley Trial")]
    [SerializeField, Min(0.1f)] private float volleySpawnInterval = 1f;
    [SerializeField, Min(0f)] private float volleyGroupMaxWait = 17f;

    public int BigWaveCount { get; private set; }
    private int LevelIndex => waveDatas != null && waveDatas.Length > 0
        ? Mathf.Clamp(ZodiacBattlefieldBackground.CurrentStage, 0, waveDatas.Length - 1)
        : 0;
    public WaveData WaveLevelData => ZodiacBattlefieldBackground.UsesCampaignPresentation
        ? CampaignCatalog.Current.GetStage(ZodiacBattlefieldBackground.CurrentStage)
        : waveDatas[LevelIndex];
    public ZombieBase ActiveBoss { get; private set; }

    public event System.Action<float, int> OnWaveChanged;

    private List<ZombieBase> lastSmallWaveZombies = new();
    private Queue<int> rowQueue = new();
    private WaveData currentWaveData;
    private int smallWaveCount;
    private int bigWaveIndex;
    private int smallWaveIndex;

    protected override void Awake()
    {
        base.Awake();
    }

    public void StartLevel() => StartLevel(LevelIndex);

    public void StartVolleyTrial() => StartCoroutine(RunVolleyTrial());

    private IEnumerator RunVolleyTrial()
    {
        var formation = new[] { PlantType.FireGatling, PlantType.IceGatling, PlantType.FrostfirePea };
        for (int lane = 0; lane < formation.Length; lane++)
            for (int col = 2; col <= 4; col++)
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(lane + 1, col), formation[lane]);

        var groups = new[]
        {
            new[] { ZombieType.Basic, ZombieType.Conehead, ZombieType.Basic },
            new[] { ZombieType.Bucket, ZombieType.Imp, ZombieType.Conehead },
            new[] { ZombieType.Brickhead, ZombieType.Gargantuar, ZombieType.Imp }
        };
        BigWaveCount = groups.Length;
        var zombies = ZombieManager.Instance;
        yield return new WaitForSeconds(2f);
        for (int wave = 0; wave < groups.Length; wave++)
        {
            OnWaveChanged?.Invoke((float)wave / (groups.Length - 1), wave);
            foreach (var type in groups[wave])
            {
                for (int lane = 1; lane <= formation.Length; lane++)
                    zombies.Spawn(type, lane);
                yield return new WaitForSeconds(volleySpawnInterval);
            }

            if (wave < groups.Length - 1)
            {
                float remaining = volleyGroupMaxWait;
                while (zombies.ActiveZombies.Count > 0 && remaining > 0)
                {
                    remaining -= Time.deltaTime;
                    yield return null;
                }
                yield return new WaitForSeconds(1.5f);
            }
        }
        zombies.NotifyAllWavesSpawned();
    }

    private void StartLevel(int level)
    {
        if (!ZodiacBattlefieldBackground.UsesCampaignPresentation &&
            (waveDatas == null || level >= waveDatas.Length)) return;
        currentWaveData = WaveLevelData;
        if (currentWaveData == null) return;
        StartCoroutine(RunWave());
    }

    IEnumerator RunWave()
    {
        yield return new WaitForSeconds(currentWaveData.prepareTime);

        BigWaveCount = currentWaveData.bigWaves.Count;
        for (int i = 0; i < BigWaveCount; i++)
        {
            var bigwave = currentWaveData.bigWaves[i];
            yield return RunBigWave(bigwave.smallWaves);
            smallWaveIndex = 0;
            bigWaveIndex++;
        }

        if (currentWaveData.boss != null)
        {
            yield return new WaitForSeconds(2f);
            ActiveBoss = ZombieManager.Instance.Spawn(currentWaveData.boss.zombieType, GridManager.Instance.Row / 2);
            if (ActiveBoss == null)
            {
                Debug.LogError($"Campaign boss is missing from the zombie pool: {currentWaveData.boss.zombieName}");
                yield break;
            }
        }
        ZombieManager.Instance.NotifyAllWavesSpawned();
    }

    IEnumerator RunBigWave(List<SmallWave> smallWaves)
    {
        smallWaveCount = smallWaves.Count;
        for (int i = 0; i < smallWaves.Count; i++)
        {
            OnWaveChanged?.Invoke(CalculateProgress(), bigWaveIndex);
            yield return RunSmallWave(smallWaves[i]);
            yield return WaitingForNextSmallWave(smallWaves[i]);
            smallWaveIndex++;
        }
    }

    IEnumerator RunSmallWave(SmallWave smallWave)
    {
        lastSmallWaveZombies.Clear();
        for (int i = 0; i < smallWave.spawnCount; i++)
        {
            int row = PickRow();
            var zombie = ZombieManager.Instance.Spawn(PickZombieType(smallWave.entries), row);
            if (zombie != null) lastSmallWaveZombies.Add(zombie);
            yield return new WaitForSeconds(smallWave.spawnInterval);
        }
    }

    IEnumerator WaitingForNextSmallWave(SmallWave smallWave)
    {
        float elapsed = 0;
        while (elapsed < smallWave.maxWaveDuration)
        {
            if (AnyZombieDied(lastSmallWaveZombies)) yield break;
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private ZombieType PickZombieType(List<ZombieSpawnEntry> entries)
    {
        if (ZodiacBattlefieldBackground.UsesCampaignPresentation)
        {
            float total = entries.Sum(entry => GetAdjustedWeight(entry));
            float rollByCost = Random.value * total;
            foreach (var entry in entries)
            {
                rollByCost -= GetAdjustedWeight(entry);
                if (rollByCost < 0f) return entry.zombieType;
            }
            return entries[entries.Count - 1].zombieType;
        }

        var sorted = entries.ToList();
        sorted.Sort((a, b) => b.weight.CompareTo(a.weight));

        int totalWeight = 0;
        foreach (var e in sorted) totalWeight += e.weight;

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;
        foreach (var e in sorted)
        {
            cumulative += e.weight;
            if (roll < cumulative) return e.zombieType;
        }
        return entries[entries.Count - 1].zombieType;
    }

    private static float GetAdjustedWeight(ZombieSpawnEntry entry) =>
        (float)entry.weight / ZombieManager.Instance.GetSpawnCost(entry.zombieType);

    private int PickRow()
    {
        //TODO: Variable Conventions
        if (recentRowMemorySize >= 5) return Random.Range(0, 5);

        var available = new List<int>();
        for (int i = 0; i < 5; i++)
            if (!rowQueue.Contains(i)) available.Add(i);

        int roll = available[Random.Range(0, available.Count)];
        rowQueue.Enqueue(roll);

        if (rowQueue.Count > recentRowMemorySize)
            rowQueue.Dequeue();

        return roll;
    }

    private bool AnyZombieDied(List<ZombieBase> zombies)
    {
        foreach (var z in zombies)
            if (z == null || z.IsDead) return true;
        return false;
    }

    private float CalculateProgress()
    {
        if (bigWaveIndex + 1 >= BigWaveCount) return 1f;

        float perBigProgress = progressSize / (BigWaveCount - 1);

        float progress = smallWaveIndex * perBigProgress / smallWaveCount
                        + bigWaveIndex * perBigProgress;
        return progress;
    }
}
