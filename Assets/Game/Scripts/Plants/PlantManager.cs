using System.Collections.Generic;
using System;
using UnityEngine;

public class PlantManager : Singleton<PlantManager>
{
    [Serializable]
    private struct PlantEntry
    {
        public PlantData data;
        public PoolKey plantKey;
    }

    [SerializeField] private PlantEntry[] plantEntries;

    [Header("Events")]
    [SerializeField] private SunCollectedEvent onSunCollected;
    [SerializeField] private OnPlantPlacedEvent OnPlantPlaced;

    public GameObject GhostPlant => ghostPlant?.gameObject;
    public PlantType? CurrentPlantType => dragContext?.PlantType;
    public IReadOnlyList<PlantData> AllPlantData => dataList;

    private Dictionary<PlantType, PoolKey> plantKeyLookup = new();
    private Dictionary<PlantType, PlantData> dataLookup = new();
    private List<PlantData> dataList = new();
    private DragContext dragContext;
    private PlantBase ghostPlant;

    protected override void Awake()
    {
        base.Awake();
        foreach (var entry in plantEntries)
        {
            plantKeyLookup[entry.data.plantType] = entry.plantKey;
            dataLookup[entry.data.plantType] = entry.data;
            dataList.Add(entry.data);
        }

        RegisterRuntimeCherryPlant(
            PlantType.CherryPeashooter,
            PoolKey.CherryPeashooter,
            "Cherry Peashooter",
            250,
            300,
            2,
            EffectHitType.Burn,
            "Fusion: Peashooter + Cherry Bomb. Fires explosive cherry peas that deal AoE burn damage.");

        RegisterRuntimeCherryPlant(
            PlantType.CherryRepeater,
            PoolKey.CherryRepeater,
            "Cherry Repeater",
            350,
            350,
            2,
            EffectHitType.Burn,
            "Fusion: Cherry Peashooter + Peashooter (or Repeater + Cherry Bomb). Fires a double burst of explosive cherry peas.");

        RegisterRuntimeCherryPlant(
            PlantType.CherryGatling,
            PoolKey.CherryGatling,
            "Cherry Gatling",
            500,
            450,
            3,
            EffectHitType.Burn,
            "Fusion: Cherry Repeater + Cherry Peashooter (or Repeater). Fires a 4-shot rapid barrage of explosive cherry peas.");

        RegisterRuntimeCherryPlant(
            PlantType.CherrySunflower,
            PoolKey.CherrySunflower,
            "Cherry Sunflower",
            200,
            350,
            2,
            EffectHitType.Burn,
            "Fusion: Sunflower + Cherry Bomb. Produces double Sun and explodes like a Cherry Bomb when eaten.");

        RegisterRuntimeCherryPlant(
            PlantType.FireGatling,
            PoolKey.FireGatling,
            "Fire Gatling",
            450,
            420,
            3,
            EffectHitType.Burn,
            "Fusion: Fireshooter + Repeater (or Cherry Repeater + Jalapeno). Fires a 4-shot blazing fire barrage.");

        RegisterRuntimeCherryPlant(
            PlantType.IceGatling,
            PoolKey.IceGatling,
            "Ice Gatling",
            450,
            420,
            3,
            EffectHitType.Chill,
            "Fusion: Snowpea + Repeater (or Snowpea + IceStorm). Fires a 4-shot frost barrage that chills zombies.");

        RegisterRuntimeCherryPlant(
            PlantType.FrostfirePea,
            PoolKey.FrostfirePea,
            "Frostfire Pea",
            375,
            380,
            3,
            EffectHitType.Burn,
            "Fusion: Fireshooter + Snowpea. Fires alternating Fire and Ice projectiles.");
    }

    private void RegisterRuntimeCherryPlant(PlantType plantType, PoolKey poolKey, string plantName, int sunCost, int maxHP, int tier, EffectHitType hitType, string description)
    {
        if (plantKeyLookup.ContainsKey(plantType) && dataLookup.ContainsKey(plantType)) return;

        var data = ScriptableObject.CreateInstance<PlantData>();
        data.name = plantName;
        data.plantName = plantName;
        data.plantType = plantType;
        data.tier = tier;
        data.maxHP = maxHP;
        data.sunCost = sunCost;
        data.description = description;
        data.effectHitType = hitType;
        data.effectDuration = 5f;
        data.damageSource = hitType == EffectHitType.Burn ? DamageSource.Burn : DamageSource.Normal;
        data.rangeRow = 1;
        data.aoeDamage = 30;

        var customCardSprite = RuntimeVisualLibrary.GetPlantSprite(plantType);
        if (customCardSprite != null)
            data.cardSprite = customCardSprite;
        else if (dataLookup.TryGetValue(PlantType.CherryBomb, out var cherryData))
            data.cardSprite = cherryData.cardSprite;

        plantKeyLookup[plantType] = poolKey;
        dataLookup[plantType] = data;
        dataList.Add(data);
    }

    public void OnCardClicked(PlantType plantType)
    {
        dragContext = new DragContext
        {
            DragSource = DragSource.Deck,
            PlantType = plantType
        };
        SpawnGhost(plantType);
    }

    public void OnCellClicked(PlantBase plant, Cell cell)
    {
        dragContext = new DragContext
        {
            Plant = plant,
            DragSource = DragSource.Cell,
            SourceCell = cell,
            PlantType = plant.PlantType
        };
        SpawnGhost(plant.PlantType, cell);
    }

    public void PlacePlant(Cell cell, PlantType result)
    {
        DragContext ctx = dragContext;
        bool isFusion = ctx.PlantType != result;

        if (ctx.DragSource == DragSource.Cell)
        {
            if (isFusion)
            {
                TriggerFusionIngredientEffects(ctx.PlantType, cell, result.GetFieldType());
                PoolManager.Instance.Release(ctx.Plant.PlantKey, ctx.Plant);
                DestroyPlantAt(cell, result.GetFieldType());
            }
            ctx.SourceCell.ClearPlant(ctx.SourceFieldType);
            OnPlantPlaced?.Raise();
        }
        else if (ctx.DragSource == DragSource.Deck)
        {
            if (isFusion)
            {
                TriggerFusionIngredientEffects(ctx.PlantType, cell, result.GetFieldType());
                DestroyPlantAt(cell, result.GetFieldType());
            }

            var card = BattleStarter.Instance.GetCard(dragContext.PlantType);
            card?.TriggerCooldown();

            if (card != null)
                onSunCollected?.Raise(-card.Cost);
        }

        PlantBase plantToPlace;
        bool isMoved = false; // Moving by Glove
        if (!isFusion && ctx.DragSource == DragSource.Cell)
        {
            isMoved = true;
            plantToPlace = ctx.Plant;
        }
        else
        {
            if (!plantKeyLookup.TryGetValue(result, out var key)) return;
            plantToPlace = PoolManager.Instance.Get<PlantBase>(key, transform.position, Quaternion.identity);
            if (plantToPlace == null) return;
            plantToPlace.Init(dataLookup[result]);
        }

        plantToPlace.transform.position = cell.transform.position;
        plantToPlace.SetupAsReal(cell, result.GetFieldType(), isMoved);
        cell.SetPlant(result.GetFieldType(), result, plantToPlace);

        if (isFusion)
        {
            plantToPlace.VisualHandler?.PlayFusionFeedback();
            CharacterEffects.PlayFusion(result, cell.transform.position, cell.Row);
            FusionHUDController.ShowFusionBanner(result);
        }

        EndDrag();
    }

    private void TriggerFusionIngredientEffects(PlantType incomingType, Cell cell, FieldType resultFieldType)
    {
        PlantActivator.Instance?.Activate(incomingType, cell);
        var existingPlant = cell.GetPlantInstance(resultFieldType);
        if (existingPlant != null && existingPlant.PlantType != incomingType)
            PlantActivator.Instance?.Activate(existingPlant.PlantType, cell);
    }

    public void EndDrag()
    {
        if (ghostPlant != null) { PoolManager.Instance.Release(ghostPlant.PlantKey, ghostPlant); ghostPlant = null; }
        dragContext = null;
    }

    public bool IsDraggingFromCell(Cell cell) => dragContext?.DragSource == DragSource.Cell && dragContext?.SourceCell == cell;

    public void DestroyPlantAt(Cell cell, FieldType fieldType)
    {
        var oldPlant = cell.GetPlantInstance(fieldType);
        if (oldPlant == null) return;
        FieldType actualField = oldPlant.OccupiedFieldType;
        PoolManager.Instance.Release(oldPlant.PlantKey, oldPlant);
        cell.ClearPlant(actualField);
    }

    public void ToggleGhostPlantVisual(bool show)
    {
        ghostPlant?.gameObject.SetActive(show);
    }

    private void SpawnGhost(PlantType plantType, Cell cell = null)
    {
        if (!plantKeyLookup.TryGetValue(plantType, out var key)) return;
        ghostPlant = PoolManager.Instance.Get<PlantBase>(key, transform.position, Quaternion.identity);
        if (ghostPlant == null) return;
        if (dataLookup.TryGetValue(plantType, out var data))
            ghostPlant.Init(data);
        ghostPlant.SetupAsGhost(cell, plantType.GetFieldType());
    }

    public PlantBase SpawnPlantDirect(Cell cell, PlantType plantType)
    {
        if (cell == null || !cell.CanPlant()) return null;
        if (!plantKeyLookup.TryGetValue(plantType, out var key)) return null;
        if (!dataLookup.TryGetValue(plantType, out var data)) return null;

        FieldType fieldType = plantType.GetFieldType();
        if (cell.GetPlantInstance(fieldType) != null)
            DestroyPlantAt(cell, fieldType);

        var plant = PoolManager.Instance.Get<PlantBase>(key, cell.transform.position, Quaternion.identity);
        if (plant == null) return null;

        plant.Init(data);
        plant.transform.position = cell.transform.position;
        plant.SetupAsReal(cell, fieldType, false);
        cell.SetPlant(fieldType, plantType, plant);
        plant.VisualHandler?.PlayFusionFeedback();
        return plant;
    }

    public void ClearAllPlants()
    {
        if (GridManager.Instance == null) return;
        for (int r = 0; r < GridManager.Instance.Row; r++)
        {
            for (int c = 0; c < GridManager.Instance.Col; c++)
            {
                var cell = GridManager.Instance.GetCell(r, c);
                if (cell == null) continue;
                if (cell.NormalPlantInstance != null) DestroyPlantAt(cell, FieldType.Normal);
                if (cell.SupportPlantInstance != null) DestroyPlantAt(cell, FieldType.Support);
            }
        }
    }

    public PlantData GetPlantData(PlantType plantType) => dataLookup[plantType];
    public PlantData TryGetPlantData(PlantType plantType) => dataLookup.TryGetValue(plantType, out var d) ? d : null;
    public PoolKey GetPoolKey(PlantType plantType) => plantKeyLookup[plantType];
}
