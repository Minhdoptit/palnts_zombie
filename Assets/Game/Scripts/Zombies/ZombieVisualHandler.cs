using Spine.Unity;
using System.Collections;
using UnityEngine;

public enum GlowType { None, Freeze, Poison, Mix }

public class ZombieVisualHandler : MonoBehaviour
{
    [System.Serializable]
    private struct GlowPreset
    {
        public Color skeletonTint;
        public Color glowColor;
        [Range(0, 10)] public float glowIntensity;
        [Range(0, 10)] public float flashIntensity;
        [Range(1, 5)] public float glowContrast;
    }

    [Header("Glow Presets")]
    [SerializeField]
    private GlowPreset freezeGlow = new GlowPreset
    {
        skeletonTint = new Color(0.09f, 0.44f, 0.8f),
        glowColor = new Color(0.19f, 0.62f, 0.87f),
        glowIntensity = 5f,
        flashIntensity = 9f,
        glowContrast = 1f
    };
    [SerializeField]
    private GlowPreset poisonGlow = new GlowPreset
    {
        skeletonTint = Color.magenta,
        glowColor = new Color(1f, 0.7f, 0.9f),
        glowIntensity = 0.4f,
        flashIntensity = 6f,
        glowContrast = 1f
    };
    [SerializeField]
    private GlowPreset mixGlow = new GlowPreset
    {
        skeletonTint = new Color(0.26f, 0.19f, 0.92f),
        glowColor = new Color(0.34f, 0.34f, 1f),
        glowIntensity = 2f,
        flashIntensity = 6f,
        glowContrast = 1f
    };

    [SerializeField] private SpriteRenderer freezeEffect;
    [SerializeField] private SpriteRenderer shadow;

    public GameObject FreezeEffect => freezeEffect.gameObject;
    public GameObject Shadow => shadow.gameObject;

    private SkeletonAnimation skeletonAnim;
    private MeshRenderer meshRenderer;
    private Material glowMaterial;
    private SpriteRenderer characterRenderer;
    private SpriteRenderer burnRenderer;
    private Coroutine burnAnimation;
    private float burnUntil;
    private ArticulatedZombieRig articulatedRig;
    public bool UsesArticulatedRig => articulatedRig != null && articulatedRig.gameObject.activeSelf;
    public bool UsesCharacterSprite => characterRenderer != null && characterRenderer.enabled;

    private GlowType currentGlow = GlowType.None;
    private Coroutine flashCoroutine;
    private const float flashDuration = 0.09f;
    private const float baseFlashIntensity = 3f;

    private static readonly int PropGlowColor = Shader.PropertyToID("_GlowColor");
    private static readonly int PropGlowIntensity = Shader.PropertyToID("_GlowIntensity");
    private static readonly int PropGlowContrast = Shader.PropertyToID("_GlowContrast");

    private void Awake()
    {
        skeletonAnim = GetComponent<SkeletonAnimation>();
        meshRenderer = skeletonAnim.GetComponent<MeshRenderer>();
        shadow.sortingOrder = SortingOrderUtility.GetSortingOrder(LayerType.Shadow);
    }

    public void Init(Cell cell)
    {
        FreezeEffect.SetActive(false);
        meshRenderer.sortingOrder = SortingOrderUtility.GetSortingOrder(LayerType.Zombie, cell.Row);
        if (UsesCharacterSprite)
            characterRenderer.sortingOrder = meshRenderer.sortingOrder;
        if (UsesArticulatedRig) articulatedRig.SetSorting(meshRenderer.sortingOrder);
        freezeEffect.sortingOrder = SortingOrderUtility.GetSortingOrder(LayerType.ZombieEffect, cell.Row);
        if (burnRenderer != null)
            burnRenderer.sortingOrder = freezeEffect.sortingOrder + 1;
    }

    public void PlayBurn()
    {
        if (TryPlayRigBurn()) return;
        var frames = CharacterEffects.GetCherryFlameFrames();
        if (frames == null) return;

        if (burnRenderer == null)
        {
            var flame = new GameObject("ZombieHitFlame");
            flame.transform.SetParent(transform, false);
            flame.transform.position = shadow.transform.position + transform.up * 0.30f;
            flame.transform.localScale = Vector3.one * 0.85f;
            burnRenderer = flame.AddComponent<SpriteRenderer>();
        }

        burnRenderer.sortingLayerID = meshRenderer.sortingLayerID;
        burnRenderer.sortingOrder = Mathf.Max(meshRenderer.sortingOrder, freezeEffect.sortingOrder) + 1;
        burnUntil = Time.time + 0.85f;
        if (burnAnimation == null)
            burnAnimation = StartCoroutine(AnimateBurn(frames));
    }

    private IEnumerator AnimateBurn(Sprite[] frames)
    {
        float startedAt = Time.time;
        burnRenderer.enabled = true;
        while (Time.time < burnUntil)
        {
            int frame = Mathf.FloorToInt((Time.time - startedAt) / CharacterEffects.CherryFlameFrameDuration) % frames.Length;
            burnRenderer.sprite = frames[frame];
            burnRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01((burnUntil - Time.time) / 0.18f));
            yield return null;
        }
        burnRenderer.enabled = false;
        burnAnimation = null;
    }

    private void StopBurn()
    {
        if (burnAnimation != null)
        {
            StopCoroutine(burnAnimation);
            burnAnimation = null;
        }
        if (burnRenderer != null) burnRenderer.enabled = false;
    }

    private void OnDisable() => StopBurn();

    public void SetCharacterSprite(Sprite sprite)
    {
        if (sprite == null) return;
        if (articulatedRig != null) articulatedRig.gameObject.SetActive(false);
        if (characterRenderer == null)
        {
            var art = new GameObject("ZombieSprite").transform;
            art.SetParent(transform, false);
            characterRenderer = art.gameObject.AddComponent<SpriteRenderer>();
        }

        // The source sprites have a bottom pivot at the feet.
        characterRenderer.transform.position = shadow.transform.position;
        characterRenderer.sortingLayerID = meshRenderer.sortingLayerID;
        characterRenderer.sortingOrder = meshRenderer.sortingOrder;
        characterRenderer.sprite = sprite;
        characterRenderer.enabled = true;
        meshRenderer.enabled = false;
    }

    public void SetCharacter(ZombiePoolKey key)
    {
        if (articulatedRig == null)
        {
            var child = new GameObject("ArticulatedZombieVisual");
            child.transform.SetParent(transform, false);
            articulatedRig = child.AddComponent<ArticulatedZombieRig>();
        }
        articulatedRig.gameObject.SetActive(true);
        articulatedRig.transform.position = shadow.transform.position;
        if (articulatedRig.Initialize(key, meshRenderer.sortingOrder, meshRenderer.sortingLayerID))
        {
            if (characterRenderer != null) characterRenderer.enabled = false;
            meshRenderer.enabled = false;
            return;
        }
        articulatedRig.gameObject.SetActive(false);
        SetCharacterSprite(RuntimeVisualLibrary.GetZombieSprite(key));
    }

    public void SetGhostEffects(bool ghost) { if (UsesArticulatedRig) articulatedRig.SetEffects(!ghost); }
    public void OnStep() { if (UsesArticulatedRig) articulatedRig.Step(); }
    public void OnBite() { if (UsesArticulatedRig) articulatedRig.Bite(); }
    public bool DropArm()
    {
        if (!UsesArticulatedRig) return false;
        articulatedRig.DropArm();
        return true;
    }
    public bool DropHead()
    {
        if (!UsesArticulatedRig) return false;
        articulatedRig.DropHead();
        return true;
    }
    public bool DropArmor() => UsesArticulatedRig && articulatedRig.DropArmor();
    public bool TryPlayRigBurn()
    {
        if (!UsesArticulatedRig) return false;
        articulatedRig.Burn();
        return true;
    }

    public void UseDeathAnimation()
    {
        StopBurn();
        if (UsesArticulatedRig)
        {
            articulatedRig.BeginDeath();
            return;
        }
        if (characterRenderer != null)
            characterRenderer.enabled = false;
        meshRenderer.enabled = true;
    }

    private void EnsureGlowMaterial()
    {
        if (glowMaterial != null) return;

        if (meshRenderer == null) return;

        var originalMaterial = meshRenderer.sharedMaterial;
        if (originalMaterial == null) return;

        glowMaterial = new Material(originalMaterial);
        skeletonAnim.CustomMaterialOverride[originalMaterial] = glowMaterial;
    }

    public void ApplyGlowPreset(GlowType glowType)
    {
        GlowPreset glow = GetGlowPreset(glowType);
        if (UsesArticulatedRig)
        {
            articulatedRig.SetTint(Color.Lerp(Color.white, glow.skeletonTint, .55f));
            return;
        }
        if (UsesCharacterSprite)
        {
            characterRenderer.color = Color.Lerp(Color.white, glow.skeletonTint, 0.55f);
            return;
        }

        EnsureGlowMaterial();
        if (glowMaterial == null) return;
        skeletonAnim.Skeleton.SetColor(glow.skeletonTint);
        glowMaterial.SetColor(PropGlowColor, glow.glowColor);
        glowMaterial.SetFloat(PropGlowIntensity, glow.glowIntensity);
        glowMaterial.SetFloat(PropGlowContrast, glow.glowContrast);
    }

    public void ResetGlowPreset()
    {
        currentGlow = GlowType.None;
        if (UsesArticulatedRig)
        {
            articulatedRig.SetTint(Color.white);
            return;
        }
        if (UsesCharacterSprite)
        {
            characterRenderer.color = Color.white;
            return;
        }

        EnsureGlowMaterial();
        if (glowMaterial == null) return;

        skeletonAnim.Skeleton.SetColor(Color.white);
        glowMaterial.SetColor(PropGlowColor, Color.white);
        glowMaterial.SetFloat(PropGlowIntensity, 0f);
        glowMaterial.SetFloat(PropGlowContrast, 1f);
    }

    private GlowPreset GetGlowPreset(GlowType type)
    {
        if (currentGlow == GlowType.Mix || (currentGlow != GlowType.None && currentGlow != type))
        {
            currentGlow = GlowType.Mix;
            return mixGlow;
        }

        currentGlow = type;
        return type switch
        {
            GlowType.Freeze => freezeGlow,
            GlowType.Poison => poisonGlow,
            _ => mixGlow
        };
    }

    public void FlashHit()
    {
        if (UsesArticulatedRig) articulatedRig.Hit();
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        if (UsesArticulatedRig)
        {
            articulatedRig.SetTint(new Color(1f, .82f, .65f));
            yield return new WaitForSeconds(flashDuration);
            if (UsesArticulatedRig) articulatedRig.SetTint(currentGlow == GlowType.None ? Color.white :
                Color.Lerp(Color.white, GetGlowPreset(currentGlow).skeletonTint, .55f));
            flashCoroutine = null;
            yield break;
        }
        if (UsesCharacterSprite)
        {
            characterRenderer.color = Color.Lerp(characterRenderer.color, new Color(1f, 0.78f, 0.55f), 0.6f);
            yield return new WaitForSeconds(flashDuration);
            characterRenderer.color = currentGlow == GlowType.None ? Color.white :
                Color.Lerp(Color.white, GetGlowPreset(currentGlow).skeletonTint, 0.55f);
            flashCoroutine = null;
            yield break;
        }

        EnsureGlowMaterial();
        if (glowMaterial == null) yield break;

        glowMaterial.SetFloat(PropGlowIntensity, GetInsensity(true));

        yield return new WaitForSeconds(flashDuration);

        glowMaterial.SetFloat(PropGlowIntensity, GetInsensity(false));
        flashCoroutine = null;
    }

    private float GetInsensity(bool isFlash)
    {
        return currentGlow switch
        {
            GlowType.Freeze => isFlash ? freezeGlow.flashIntensity : freezeGlow.glowIntensity,
            GlowType.Poison => isFlash ? poisonGlow.flashIntensity : poisonGlow.glowIntensity,
            GlowType.Mix => isFlash ? mixGlow.flashIntensity : mixGlow.glowIntensity,
            _ => isFlash ? baseFlashIntensity : 0,
        };
    }

    public void ResetAll()
    {
        StopBurn();
        if (articulatedRig != null)
        {
            articulatedRig.SetTint(Color.white);
            articulatedRig.gameObject.SetActive(false);
        }
        if (characterRenderer != null)
        {
            characterRenderer.enabled = false;
            characterRenderer.color = Color.white;
            characterRenderer.sprite = null;
        }
        meshRenderer.enabled = true;
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        FreezeEffect.SetActive(false);
        Shadow.SetActive(true);
        ResetGlowPreset();
    }
}
