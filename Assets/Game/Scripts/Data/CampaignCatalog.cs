using UnityEngine;

[CreateAssetMenu(menuName = "PVZF/Campaign Catalog", fileName = "CampaignCatalog")]
public sealed class CampaignCatalog : ScriptableObject
{
    [SerializeField] private WaveData[] stages;
    private static CampaignCatalog cached;

    public static CampaignCatalog Current => cached != null
        ? cached : (cached = Resources.Load<CampaignCatalog>("CampaignCatalog"));

    public int Count => stages?.Length ?? 0;
    public WaveData GetStage(int index) => Count > 0 ? stages[Mathf.Clamp(index, 0, Count - 1)] : null;
}
