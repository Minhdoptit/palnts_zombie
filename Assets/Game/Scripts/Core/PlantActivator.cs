using System.Collections.Generic;
using UnityEngine;

public enum VisualEffectType { CherryTop, CherryRear, Jalapeno, Potato, Storm}

public class PlantActivator : Singleton<PlantActivator>
{
    [System.Serializable]
    private struct ActivatorEntry
    {
        public PlantType plantType;
        public PlantEffectType effectType;
        public TargetingHelper targetingHelper;
    }

    [System.Serializable]
    private struct EffectEntry
    {
        public VisualEffectType visualType;
        public PoolKey effectKey;
        public Vector3 spawnOffset;
    }

    [Header("Events")]
    [SerializeField] private PlantEffectActivateEvent onEffectActivate;

    [Header("References")]
    [SerializeField] private List<ActivatorEntry> entries;
    private Dictionary<PlantType, ActivatorEntry> actLookup = new();

    [SerializeField] private List<EffectEntry> effects;
    private Dictionary<VisualEffectType, EffectEntry> effectLookup = new();

    protected override void Awake()
    {
        base.Awake();
        foreach (var entry in entries)
            actLookup[entry.plantType] = entry;
        foreach (var e in effects)
            effectLookup[e.visualType] = e;
    }

    public void Activate(PlantType plantType, Cell cell)
    {
        if (cell == null) return;
        if (!actLookup.TryGetValue(plantType, out var entry)) return;
        onEffectActivate?.Raise(entry.effectType);
        switch (plantType)
        {
            case PlantType.CherryBomb:
                CherryBurst(plantType, cell, entry.targetingHelper);
                break;
            case PlantType.Jalapeno:
                EffectPlantResolver.DamageRow(plantType, cell.Row);
                SpawnAtRow(effectLookup[VisualEffectType.Jalapeno], cell, LayerType.TopPlantEffect);
                break;
            case PlantType.PotatoMine:
                EffectPlantResolver.DamageRadius(plantType, cell, entry.targetingHelper);
                SpawnAt(effectLookup[VisualEffectType.Potato],cell, LayerType.TopPlantEffect);
                break;
            case PlantType.IceStorm:
                EffectPlantResolver.FreezeAll(plantType);
                SpawnAt(effectLookup[VisualEffectType.Storm],cell, LayerType.TopPlantEffect);
                break;
        }
    }

    public void ActivateCherrySunflower(Cell cell)
    {
        if (!ZodiacBattlefieldBackground.UsesCampaignPresentation)
        {
            Activate(PlantType.CherryBomb, cell);
            return;
        }
        if (cell == null || !actLookup.TryGetValue(PlantType.CherryBomb, out var entry)) return;
        onEffectActivate?.Raise(entry.effectType);
        CherryBurst(PlantType.CherrySunflower, cell, entry.targetingHelper);
    }

    private static void CherryBurst(PlantType plantType, Cell cell, TargetingHelper targetingHelper)
    {
        EffectPlantResolver.DamageRadius(plantType, cell, targetingHelper);
        CharacterEffects.PlayBurst(cell.transform.position + Vector3.up * 0.5f, 0,
            SortingOrderUtility.GetSortingOrder(LayerType.TopPlantEffect, cell.Row),
            new Color(1f, 0.31f, 0.27f), 15, 3.2f);
    }

    private void SpawnAt(EffectEntry entry, Cell cell, LayerType layerType)
    {
        var effect = PoolManager.Instance.Get<PlantEffect>(entry.effectKey, cell.transform.position + entry.spawnOffset, Quaternion.identity);
        if (effect != null)
            effect.Init(SortingOrderUtility.GetSortingOrder(layerType, cell.Row));
    }

    private void SpawnAtRow(EffectEntry entry, Cell cell, LayerType layer)
    {
        for (int col = 0; col < GridManager.Instance.Col; col++)
        {
            var cellSpawn = GridManager.Instance.GetCell(cell.Row, col);
            if (cellSpawn == null) continue;
            SpawnAt(entry, cellSpawn, layer);
        }
    }
}
