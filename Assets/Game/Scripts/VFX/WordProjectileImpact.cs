using System.Collections.Generic;
using UnityEngine;

// Reuses instances and plays the two impact moments extracted from the Word reference.
public class WordProjectileImpact : MonoBehaviour
{
    private static readonly Stack<WordProjectileImpact> available = new();
    private SpriteRenderer image;
    private Sprite debris;
    private float elapsed;
    private float visualSize = 1f;
    private const float Duration = 0.32f;

    public static bool Play(string profile, Vector3 position, int order)
    {
        var impact = WordShooterVisuals.Load(profile, "impact");
        if (impact == null) return false;
        WordProjectileImpact instance = null;
        while (available.Count > 0 && instance == null) instance = available.Pop();
        if (instance == null)
        {
            var go = new GameObject("WordProjectileImpact");
            instance = go.AddComponent<WordProjectileImpact>();
            instance.image = go.AddComponent<SpriteRenderer>();
        }
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        instance.visualSize = (WordShooterVisuals.Size(profile)?.impact ?? 1f) * 0.85f;
        instance.transform.localScale = Vector3.one * (0.8f * instance.visualSize);
        instance.image.sprite = impact;
        instance.image.color = Color.white;
        instance.image.sortingOrder = order;
        instance.debris = WordShooterVisuals.Load(profile, "debris");
        instance.elapsed = 0f;
        instance.gameObject.SetActive(true);
        return true;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = elapsed / Duration;
        if (t >= 1f)
        {
            gameObject.SetActive(false);
            available.Push(this);
            return;
        }
        if (t > 0.62f && debris != null) image.sprite = debris;
        float growth = Mathf.Lerp(0.8f, 1.1f, Mathf.Clamp01(t / 0.28f));
        transform.localScale = Vector3.one * (growth * visualSize);
        image.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(0.65f, 1f, t));
    }
}
