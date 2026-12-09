using UnityEngine;

[CreateAssetMenu(fileName = "ZombieData", menuName = "PVZF/Zombie Data")]
public class ZombieData : ScriptableObject
{
    [Header("Identity")]
    public string zombieName;
    public int zombieID;
    public ZombieType zombieType;

    [Header("Stats")]
    [Min(1)] public int spawnCost = 1;
    public int maxHP;
    public int armorHP;
    public int attackDamage;
    public float baseSpeedMultiplier;
    public bool isEatAnim;
    [Min(1f)] public float rageSpeedMultiplier = 1f;

    [Header("Resistances")]
    public bool immuneToFreeze;
    public bool weakToElectric;

    [Header("UI")]
    public Sprite cardSprite;
}


