using DG.Tweening;
using Spine.Unity;
using System.Collections;
using UnityEngine;

public class PlantVisualHandler : MonoBehaviour
{
    private SkeletonAnimation skeletonAnim;
    private MeshRenderer meshRenderer;
    private SpriteRenderer customSpriteRenderer;
    private SpriteRenderer cherryFlameRenderer;
    private Coroutine cherryFlameLoop;
    private CherryPlantRig cherryRig;
    private ArticulatedPlantRig articulatedRig;
    private bool UsingParts => articulatedRig != null && articulatedRig.gameObject.activeSelf;
    private bool UsingCherryRig => cherryRig != null && cherryRig.gameObject.activeSelf;
    private Material glowMaterial;
    private GameObject shadow;
    private Vector3 baseScale;
    private Tween fusionTween;
    private Tween idleBobTween;
    private Tween recoilTween;
    private bool usingCustomSprite;

    private Coroutine flashCoroutine;
    private const float flashDuration = 0.09f;
    private const float flashIntensity = 1f;

    private static readonly int PropGlowIntensity = Shader.PropertyToID("_GlowIntensity");

    private void OnDisable() => StopCherryFlame();

    private void Awake()
    {
        baseScale = transform.localScale;
        skeletonAnim = GetComponent<SkeletonAnimation>();
        meshRenderer = skeletonAnim != null ? skeletonAnim.GetComponent<MeshRenderer>() : null;
        var shadowTf = transform.Find("Shadow");
        if (shadowTf != null)
        {
            shadow = shadowTf.gameObject;
            shadow.GetComponent<SpriteRenderer>().sortingOrder = SortingOrderUtility.GetSortingOrder(LayerType.Shadow);
        }
        else
        {
            Debug.LogWarning($"[PlantBase] Not found Shadow Object!");
        }
    }

    private void EnsureCustomSpriteRenderer()
    {
        if (customSpriteRenderer != null) return;

        var child = new GameObject("CustomPlantSprite");
        child.transform.SetParent(transform, false);
        child.transform.localPosition = new Vector3(0f, -0.35f, 0f);
        child.transform.localScale = Vector3.one;
        customSpriteRenderer = child.AddComponent<SpriteRenderer>();
        customSpriteRenderer.enabled = false;
    }

    private bool ApplyCustomSpriteIfAvailable(PlantType? plantType, int sortingOrder)
    {
        if (cherryRig != null) cherryRig.gameObject.SetActive(false);
        if (articulatedRig != null) articulatedRig.gameObject.SetActive(false);
        if (plantType.HasValue && WordShooterVisuals.Profile(plantType.Value, PoolKey.PeaProjectile) != null)
        {
            if (articulatedRig == null)
            {
                var rigObject = new GameObject("ArticulatedPlantVisual");
                rigObject.transform.SetParent(transform, false);
                rigObject.transform.localPosition = new Vector3(0, -0.35f, 0);
                articulatedRig = rigObject.AddComponent<ArticulatedPlantRig>();
            }
            articulatedRig.gameObject.SetActive(true);
            if (articulatedRig.Initialize(plantType.Value, sortingOrder))
            {
                usingCustomSprite = true;
                if (meshRenderer != null) meshRenderer.enabled = false;
                if (customSpriteRenderer != null) customSpriteRenderer.enabled = false;
                return true;
            }
            articulatedRig.gameObject.SetActive(false);
        }
        if (plantType == PlantType.CherryPeashooter)
        {
            if (cherryRig == null)
            {
                var rigObject = new GameObject("CherryArticulatedVisual");
                rigObject.transform.SetParent(transform, false);
                rigObject.transform.localPosition = new Vector3(0, -0.35f, 0);
                cherryRig = rigObject.AddComponent<CherryPlantRig>();
            }
            cherryRig.gameObject.SetActive(true);
            if (cherryRig.Initialize(sortingOrder))
            {
                usingCustomSprite = true;
                if (meshRenderer != null) meshRenderer.enabled = false;
                if (customSpriteRenderer != null) customSpriteRenderer.enabled = false;
                return true;
            }
            cherryRig.gameObject.SetActive(false);
        }
        Sprite customSprite = plantType.HasValue ? RuntimeVisualLibrary.GetPlantSprite(plantType.Value) : null;
        if (customSprite != null)
        {
            EnsureCustomSpriteRenderer();
            usingCustomSprite = true;
            if (meshRenderer != null) meshRenderer.enabled = false;
            customSpriteRenderer.sprite = customSprite;
            customSpriteRenderer.color = Color.white;
            customSpriteRenderer.sortingOrder = sortingOrder;
            customSpriteRenderer.enabled = true;
            return true;
        }

        usingCustomSprite = false;
        if (meshRenderer != null)
        {
            meshRenderer.enabled = true;
            meshRenderer.sortingOrder = sortingOrder;
        }
        if (customSpriteRenderer != null)
            customSpriteRenderer.enabled = false;
        return false;
    }

    private void EnsureGlowMaterial()
    {
        if (glowMaterial != null) return;
        if (meshRenderer == null || skeletonAnim == null) return;

        var originalMaterial = meshRenderer.sharedMaterial;
        if (originalMaterial == null) return;

        glowMaterial = new Material(originalMaterial);
        skeletonAnim.CustomMaterialOverride[originalMaterial] = glowMaterial;
    }

    public void FlashHit()
    {
        if (!gameObject.activeInHierarchy) return;
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    public void PlayFusionFeedback()
    {
        FlashHit();
        fusionTween?.Kill();
        idleBobTween?.Kill();
        transform.localScale = baseScale * 0.7f;
        fusionTween = transform.DOScale(baseScale, 0.28f)
            .SetEase(Ease.OutBack)
            .OnComplete(StartIdleBobIfCustom);
    }

    public Vector3 GetAttackPosition(Vector3 fallback, bool facingLeft = false)
        => UsingParts ? articulatedRig.GetEmissionPosition(facingLeft) : fallback;

    public void BeginAttackWindup()
    {
        if (UsingParts) articulatedRig.Windup();
    }

    public void PlayAttackRecoil(bool facingLeft = false)
    {
        if (UsingParts)
        {
            articulatedRig.PlayAttack(facingLeft);
            return;
        }
        if (UsingCherryRig)
        {
            cherryRig.PlayAttack();
            return;
        }
        if (!usingCustomSprite || customSpriteRenderer == null) return;
        recoilTween?.Kill();
        customSpriteRenderer.transform.localScale = new Vector3(1.16f, 0.88f, 1f);
        recoilTween = customSpriteRenderer.transform.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack);
    }

    private void StartIdleBobIfCustom()
    {
        idleBobTween?.Kill();
        if (UsingParts)
        {
            articulatedRig.SetIdle(true, true);
            return;
        }
        if (UsingCherryRig)
        {
            cherryRig.SetIdle(true);
            return;
        }
        if (!usingCustomSprite || customSpriteRenderer == null) return;
        customSpriteRenderer.transform.localScale = Vector3.one;
        idleBobTween = customSpriteRenderer.transform
            .DOScale(new Vector3(1.04f, 0.96f, 1f), 0.55f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private IEnumerator FlashRoutine()
    {
        if (UsingParts)
        {
            articulatedRig.SetColor(new Color(1f, 0.95f, 0.55f));
            yield return new WaitForSeconds(flashDuration);
            if (UsingParts) articulatedRig.SetColor(Color.white);
            flashCoroutine = null;
            yield break;
        }
        if (UsingCherryRig)
        {
            cherryRig.SetColor(new Color(1f, 0.95f, 0.55f));
            yield return new WaitForSeconds(flashDuration);
            if (UsingCherryRig) cherryRig.SetColor(Color.white);
            flashCoroutine = null;
            yield break;
        }
        if (usingCustomSprite && customSpriteRenderer != null)
        {
            var prev = customSpriteRenderer.color;
            customSpriteRenderer.color = new Color(1f, 0.95f, 0.55f, prev.a);
            yield return new WaitForSeconds(flashDuration);
            if (customSpriteRenderer != null)
                customSpriteRenderer.color = new Color(1f, 1f, 1f, prev.a);
            flashCoroutine = null;
            yield break;
        }

        EnsureGlowMaterial();
        if (glowMaterial == null) yield break;

        glowMaterial.SetFloat(PropGlowIntensity, flashIntensity);
        yield return new WaitForSeconds(flashDuration);
        ResetGlow();
        flashCoroutine = null;
    }

    private void ResetGlow()
    {
        EnsureGlowMaterial();
        if (glowMaterial == null) return;

        glowMaterial.SetFloat(PropGlowIntensity, 0f);
    }

    public void SetGhostVisual(PlantType? plantType = null)
    {
        StopCherryFlame();
        if (shadow != null) shadow.SetActive(false);
        int order = SortingOrderUtility.GetSortingOrder(LayerType.GhostPlant);
        idleBobTween?.Kill();
        ApplyCustomSpriteIfAvailable(plantType, order);
        SetAlpha(0.7f);
    }

    public void SetRealVisual(PlantType plantType, int row)
    {
        StopCherryFlame();
        if (shadow != null) shadow.SetActive(true);
        var layerSorting = plantType.GetFieldType() == FieldType.Normal
                         ? LayerType.NormalPlant : LayerType.SupportPlant;
        int order = SortingOrderUtility.GetSortingOrder(layerSorting, row);
        if (!ApplyCustomSpriteIfAvailable(plantType, order))
            ApplyPlantTint(plantType);
        else
        {
            StartIdleBobIfCustom();
            if (plantType == PlantType.CherryRepeater) StartCherryFlame();
        }
        SetAlpha(1f);
    }

    public void SetDisplayVisual(PlantType? plantType = null)
    {
        StopCherryFlame();
        if (shadow != null) shadow.SetActive(false);
        int order = SortingOrderUtility.GetSortingOrder(LayerType.DisplayPlant);
        idleBobTween?.Kill();
        if (!ApplyCustomSpriteIfAvailable(plantType, order) && plantType.HasValue)
            ApplyPlantTint(plantType.Value);
        if (UsingParts) articulatedRig.SetIdle(true);
        SetAlpha(1f);
    }

    private void StartCherryFlame()
    {
        var frames = CharacterEffects.GetCherryFlameFrames();
        if (frames == null) return;

        if (cherryFlameRenderer == null)
        {
            var flame = new GameObject("CherryRepeaterFlame");
            flame.transform.SetParent(customSpriteRenderer.transform, false);
            cherryFlameRenderer = flame.AddComponent<SpriteRenderer>();
        }

        var bounds = customSpriteRenderer.sprite.bounds;
        cherryFlameRenderer.transform.localPosition = new Vector3(
            bounds.min.x + bounds.size.x * 0.53f, bounds.min.y + bounds.size.y * 0.69f, 0f);
        cherryFlameRenderer.transform.localScale = Vector3.one * (bounds.size.x * 0.80f);
        cherryFlameRenderer.sortingLayerID = customSpriteRenderer.sortingLayerID;
        cherryFlameRenderer.sortingOrder = customSpriteRenderer.sortingOrder - 1;
        cherryFlameRenderer.enabled = true;
        cherryFlameLoop = StartCoroutine(AnimateCherryFlame(frames));
    }

    private IEnumerator AnimateCherryFlame(Sprite[] frames)
    {
        float startedAt = Time.time;
        while (true)
        {
            int frame = Mathf.FloorToInt((Time.time - startedAt) / CharacterEffects.CherryFlameFrameDuration) % frames.Length;
            cherryFlameRenderer.sprite = frames[frame];
            yield return null;
        }
    }

    private void StopCherryFlame()
    {
        if (cherryFlameLoop != null)
        {
            StopCoroutine(cherryFlameLoop);
            cherryFlameLoop = null;
        }
        if (cherryFlameRenderer != null) cherryFlameRenderer.enabled = false;
    }

    public void SetAlpha(float alpha)
    {
        if (UsingParts)
        {
            articulatedRig.SetAlpha(alpha);
            return;
        }
        if (UsingCherryRig)
        {
            cherryRig.SetAlpha(alpha);
            return;
        }
        if (usingCustomSprite && customSpriteRenderer != null)
        {
            var c = customSpriteRenderer.color;
            c.a = alpha;
            customSpriteRenderer.color = c;
            return;
        }

        if (skeletonAnim == null || skeletonAnim.Skeleton == null) return;
        var color = skeletonAnim.Skeleton.GetColor();
        color.a = alpha;
        skeletonAnim.Skeleton.SetColor(color);
    }

    private void ApplyPlantTint(PlantType plantType)
    {
        if (skeletonAnim == null || skeletonAnim.Skeleton == null) return;
        Color tint = plantType switch
        {
            PlantType.Peashooter => Color.white,
            PlantType.Sunflower => new Color(1f, 0.92f, 0.25f, 1f),
            PlantType.Twinflower => new Color(1f, 0.72f, 0.15f, 1f),
            PlantType.Wallnut => new Color(0.75f, 0.52f, 0.28f, 1f),
            PlantType.Tallnut => new Color(0.55f, 0.36f, 0.18f, 1f),
            PlantType.Exonut => new Color(0.9f, 0.35f, 0.25f, 1f),
            PlantType.Repeater => new Color(0.45f, 0.95f, 0.45f, 1f),
            PlantType.Splitpea => new Color(0.3f, 0.85f, 0.65f, 1f),
            PlantType.Snowpea => new Color(0.4f, 0.85f, 1f, 1f),
            PlantType.Iceberg => new Color(0.6f, 0.95f, 1f, 1f),
            PlantType.IceStorm => new Color(0.3f, 0.65f, 1f, 1f),
            PlantType.Fireshooter => new Color(1f, 0.45f, 0.2f, 1f),
            PlantType.Jalapeno => new Color(1f, 0.25f, 0.2f, 1f),
            PlantType.CherryBomb => new Color(0.95f, 0.2f, 0.3f, 1f),
            PlantType.GooPeashooter => new Color(0.75f, 0.35f, 0.95f, 1f),
            PlantType.BooShroom => new Color(0.65f, 0.4f, 0.85f, 1f),
            PlantType.CabbagePult => new Color(0.6f, 1f, 0.45f, 1f),
            PlantType.KernelPult => new Color(1f, 0.88f, 0.45f, 1f),
            PlantType.MelonPult => new Color(0.45f, 0.85f, 0.35f, 1f),
            PlantType.WinterMelon => new Color(0.45f, 0.9f, 1f, 1f),
            PlantType.PepperPult => new Color(1f, 0.4f, 0.25f, 1f),
            PlantType.Pumpkin => new Color(1f, 0.6f, 0.15f, 1f),
            PlantType.PeaVine => new Color(0.55f, 1f, 0.7f, 1f),
            PlantType.CherryPeashooter => new Color(1f, 0.28f, 0.32f, 1f),
            PlantType.CherryRepeater => new Color(0.92f, 0.12f, 0.22f, 1f),
            _ => new Color(0.85f, 0.85f, 0.95f, 1f)
        };
        skeletonAnim.Skeleton.SetColor(tint);
    }

    public void ResetAll()
    {
        StopCherryFlame();
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        if (cherryRig != null) cherryRig.gameObject.SetActive(false);
        if (articulatedRig != null) articulatedRig.gameObject.SetActive(false);
        fusionTween?.Kill();
        idleBobTween?.Kill();
        recoilTween?.Kill();
        transform.localScale = baseScale;
        if (customSpriteRenderer != null)
        {
            customSpriteRenderer.transform.localScale = Vector3.one;
            customSpriteRenderer.color = Color.white;
            customSpriteRenderer.enabled = false;
        }
        usingCustomSprite = false;
        if (meshRenderer != null) meshRenderer.enabled = true;
        ResetGlow();
        if (skeletonAnim != null && skeletonAnim.Skeleton != null)
            skeletonAnim.Skeleton.SetColor(Color.white);
    }
}
