using System.Collections.Generic;
using UnityEngine;

// Keeps detached cutouts alive after the owning zombie returns to its pool.
public sealed class ZombieRigDebris : MonoBehaviour
{
    private static readonly Stack<ZombieRigDebris> available = new();
    private SpriteRenderer image;
    private Vector3 start, velocity;
    private float elapsed, spin, ground;
    private Color color;
    private Quaternion rotation;

    public static void Emit(SpriteRenderer source, Vector3 velocity, float spin, int order, int layer)
    {
        if (source == null || source.sprite == null) return;
        ZombieRigDebris item = null;
        while (available.Count > 0 && item == null) item = available.Pop();
        if (item == null)
        {
            var go = new GameObject("ZombieCutoutDebris");
            item = go.AddComponent<ZombieRigDebris>();
            item.image = go.AddComponent<SpriteRenderer>();
        }
        item.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        item.transform.localScale = source.transform.lossyScale;
        item.rotation = source.transform.rotation;
        item.start = source.transform.position;
        item.velocity = velocity;
        item.spin = spin;
        item.elapsed = 0;
        item.color = source.color;
        item.image.sprite = source.sprite;
        item.image.color = source.color;
        item.image.sortingOrder = order;
        item.image.sortingLayerID = layer;
        item.ground = source.GetComponentInParent<ArticulatedZombieRig>().transform.position.y;
        item.gameObject.SetActive(true);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed > .85f)
        {
            gameObject.SetActive(false);
            available.Push(this);
            return;
        }
        var pos = start + velocity * elapsed + Vector3.down * (2.5f * elapsed * elapsed);
        pos.y = Mathf.Max(ground, pos.y);
        transform.position = pos;
        transform.rotation = rotation * Quaternion.Euler(0, 0, spin * elapsed);
        image.color = new Color(color.r, color.g, color.b, color.a * (1f - Mathf.InverseLerp(.4f, .85f, elapsed)));
    }
}
