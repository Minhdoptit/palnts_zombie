using DG.Tweening;
using UnityEngine;

public static class CharacterEffects
{
    private const float SparkLifetime = 0.32f;
    private const float SparkSpeed = 1.35f;
    private const float SparkSize = 0.095f;
    private static Sprite diamond;
    private static Sprite[] melonFragments;

    public static void PlayMelonBurst(Vector3 position, int order)
    {
        if (melonFragments == null)
        {
            var texture = Resources.Load<Texture2D>("Projectiles/melon_particles");
            if (texture == null)
            {
                PlayBurst(position, 0, order, new Color(0.9f, 0.25f, 0.25f), 12, 1.55f);
                return;
            }

            // The original texture contains nine fragments in one horizontal row.
            melonFragments = new Sprite[9];
            float cellWidth = texture.width / 9f;
            for (int i = 0; i < melonFragments.Length; i++)
            {
                float left = Mathf.Round(i * cellWidth);
                float right = Mathf.Round((i + 1) * cellWidth);
                melonFragments[i] = Sprite.Create(texture,
                    new Rect(left, 0, right - left, texture.height),
                    new Vector2(0.5f, 0.5f), 100f);
            }
        }

        const float lifetime = 0.55f;
        const int count = 14;
        var burst = new GameObject("MelonImpact");
        burst.transform.position = position;
        var fragments = new SpriteRenderer[count];
        var velocities = new Vector3[count];
        var spins = new float[count];
        for (int i = 0; i < count; i++)
        {
            var fragment = new GameObject("MelonFragment").AddComponent<SpriteRenderer>();
            fragment.transform.SetParent(burst.transform, false);
            fragment.sprite = melonFragments[i % melonFragments.Length];
            fragment.sortingOrder = order;
            fragments[i] = fragment;
            float angle = i * Mathf.PI * 2f / count;
            velocities[i] = new Vector3(Mathf.Cos(angle) * Random.Range(1f, 2.2f),
                Mathf.Sin(angle) * 1.3f + 1f, 0f);
            spins[i] = Random.Range(-300f, 300f);
        }

        DOVirtual.Float(0f, 1f, lifetime, progress =>
        {
            float time = progress * lifetime;
            for (int i = 0; i < count; i++)
            {
                var fragment = fragments[i];
                fragment.transform.localPosition = velocities[i] * time + Vector3.down * (3f * time * time);
                fragment.transform.localRotation = Quaternion.Euler(0, 0, spins[i] * time);
                fragment.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(0.45f, 1f, progress));
            }
        }).SetEase(Ease.Linear).SetLink(burst).OnComplete(() => Object.Destroy(burst));
    }

    public const float CherryFlameFrameDuration = 0.03f;
    private static Sprite[] cherryFlameFrames;

    public static Sprite[] GetCherryFlameFrames()
    {
        if (cherryFlameFrames == null)
        {
            var atlas = Resources.Load<Texture2D>("VFX/cherry_repeater_flame");
            if (atlas == null) return null;

            const int columns = 5;
            const int rows = 4;
            int width = atlas.width / columns;
            int height = atlas.height / rows;
            var frames = new Sprite[columns * rows];
            for (int i = 0; i < frames.Length; i++)
            {
                int x = (i % columns) * width;
                int y = (rows - 1 - i / columns) * height;
                frames[i] = Sprite.Create(atlas, new Rect(x, y, width, height),
                    new Vector2(0.5f, 0f), width, 0, SpriteMeshType.FullRect);
            }
            cherryFlameFrames = frames;
        }
        return cherryFlameFrames;
    }

    public static void PlayFusion(PlantType result, Vector3 position, int row)
    {
        Color tint = result switch
        {
            PlantType.CherryPeashooter or PlantType.CherryRepeater or PlantType.CherryGatling
                or PlantType.CherrySunflower or PlantType.Exonut => new Color(1f, 0.3f, 0.42f),
            PlantType.Fireshooter or PlantType.FireGatling or PlantType.PepperPult => new Color(1f, 0.56f, 0.15f),
            PlantType.Snowpea or PlantType.IceStorm or PlantType.IceGatling
                or PlantType.WinterMelon => new Color(0.33f, 0.85f, 1f),
            PlantType.GooPeashooter => new Color(0.84f, 0.48f, 1f),
            PlantType.FrostfirePea => new Color(0.65f, 0.84f, 1f),
            PlantType.Twinflower or PlantType.Tallnut => new Color(1f, 0.85f, 0.39f),
            _ => new Color(0.71f, 1f, 0.48f)
        };

        var effectPosition = position + Vector3.up * 0.25f;
        int order = SortingOrderUtility.GetSortingOrder(LayerType.TopPlantEffect, row);
        if (result == PlantType.FrostfirePea)
            PlayBurst(effectPosition, 0, order, new Color(1f, 0.56f, 0.15f), 7, 1.35f);
        PlayBurst(effectPosition, 0, order + 1, tint, 11, 1.65f);
    }

    // Adapted from the radial diamond particles in LaneDefenseDemo.
    public static void PlayBurst(Vector3 position, int sortingLayer, int order, Color color,
        int count, float sizeMultiplier = 1f)
    {
        if (diamond == null) diamond = MakeDiamond();

        var burst = new GameObject("LaneDefenseBurst");
        burst.transform.position = position;
        var sparks = new Transform[count];
        var velocities = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            float angle = i * (Mathf.PI * 2f / count);
            velocities[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (SparkSpeed * sizeMultiplier);
            var renderer = new GameObject("Spark").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(burst.transform, false);
            renderer.transform.localScale = Vector3.one * (SparkSize * sizeMultiplier);
            renderer.sprite = diamond;
            renderer.color = color;
            renderer.sortingLayerID = sortingLayer;
            renderer.sortingOrder = order;
            sparks[i] = renderer.transform;
        }

        DOVirtual.Float(0f, 1f, SparkLifetime, progress =>
        {
            float size = SparkSize * sizeMultiplier * Mathf.Sqrt(1f - progress);
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].localPosition = velocities[i] * (SparkLifetime * progress);
                sparks[i].localScale = new Vector3(size, size, 1f);
            }
        }).SetEase(Ease.Linear).SetLink(burst).OnComplete(() => Object.Destroy(burst));
    }

    private static Sprite MakeDiamond()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
            float dy = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
            byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01((1f - dx - dy) * 32f) * 255f);
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
