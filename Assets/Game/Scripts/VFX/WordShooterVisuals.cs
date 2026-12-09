using System.Collections.Generic;
using UnityEngine;

// Art profiles follow the firing plant, since several plants share a projectile pool.
public static class WordShooterVisuals
{
    private static readonly Dictionary<string, Sprite> cache = new();

    [System.Serializable] public class SizeEntry
    {
        public string profile;
        public float projectile = 1f;
        public float impact = 1f;
    }
    [System.Serializable] private class SizeCatalogue { public SizeEntry[] entries; }
    private static Dictionary<string, SizeEntry> sizes;

    public static SizeEntry Size(string profile)
    {
        if (sizes == null)
        {
            sizes = new Dictionary<string, SizeEntry>();
            var json = Resources.Load<TextAsset>("WordShooterArt/visual_sizes");
            var catalogue = json != null ? JsonUtility.FromJson<SizeCatalogue>(json.text) : null;
            if (catalogue?.entries != null)
                foreach (var entry in catalogue.entries) sizes[entry.profile] = entry;
        }
        return profile != null && sizes.TryGetValue(profile, out var size) ? size : null;
    }

    public static string Profile(PlantType plant, PoolKey projectile)
    {
        if (!ZodiacBattlefieldBackground.UsesCampaignPresentation) return null;
        string name = plant switch
        {
            PlantType.Peashooter => "peashooter",
            PlantType.Repeater => "repeater",
            PlantType.Splitpea => "splitpea",
            PlantType.PeaVine => "pea_vine",
            PlantType.Snowpea => "snowpea",
            PlantType.Fireshooter => "fireshooter",
            PlantType.GooPeashooter => "goo_peashooter",
            PlantType.CherryPeashooter => "cherry_peashooter",
            PlantType.CherryRepeater => "cherry_repeater",
            PlantType.CherryGatling => "cherry_gatling",
            PlantType.FireGatling => "fire_gatling",
            PlantType.IceGatling => "ice_gatling",
            PlantType.FrostfirePea => projectile == PoolKey.SnowpeaProjectile ? "frostfire_pea_ice" : "frostfire_pea",
            PlantType.CabbagePult => "cabbage_pult",
            PlantType.KernelPult => projectile == PoolKey.ButterProjectile ? "kernel_pult_butter" : "kernel_pult",
            PlantType.MelonPult => "melon_pult",
            PlantType.WinterMelon => "wintermelon",
            PlantType.PepperPult => "pepperpult",
            _ => null
        };
        return name;
    }

    public static Sprite Load(string profile, string stage)
    {
        if (profile == null) return null;
        string path = "WordShooterArt/" + profile + "_" + stage;
        if (!cache.TryGetValue(path, out var sprite))
        {
            sprite = Resources.Load<Sprite>(path);
            cache[path] = sprite;
        }
        return sprite;
    }

    public static Sprite Plant(PlantType plant)
    {
        // Frostfire/Kernel use their primary profile for the plant image.
        return Load(Profile(plant, PoolKey.PeaProjectile), "plant");
    }
}

