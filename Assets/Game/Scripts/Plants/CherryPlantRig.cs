using UnityEngine;

// Separate sprite parts keep the existing Spine attack timing intact.
public class CherryPlantRig : MonoBehaviour
{
    private static Sprite[] parts;
    private readonly SpriteRenderer[] renderers = new SpriteRenderer[4];
    private Transform headPivot;
    private Transform mouth;
    private Transform stalk;
    private Transform leaves;
    private bool idle;
    private float phase;
    private float recoilTime = -1f;
    private Vector3 mouthPosition;

    public bool Initialize(int sortingOrder)
    {
        if (!ZodiacBattlefieldBackground.UsesCampaignPresentation) return false;
        if (parts == null)
        {
            var texture = Resources.Load<Texture2D>("Plants/cherry_peashooter_parts");
            if (texture == null) return false;
            parts = new Sprite[4];
            int width = texture.width / 2;
            int height = texture.height / 2;
            for (int i = 0; i < parts.Length; i++)
                parts[i] = Sprite.Create(texture,
                    new Rect((i % 2) * width, (1 - i / 2) * height, width, height),
                    new Vector2(0.5f, 0.5f), width);
        }

        if (headPivot == null)
        {
            phase = Random.Range(0f, Mathf.PI * 2f);
            headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(transform, false);
            headPivot.localPosition = new Vector3(0, 0.65f, 0);
            CreatePart(0, "Head", headPivot, new Vector3(0, 0.21f, 0), new Vector3(0.95f, 0.95f, 1));
            mouth = CreatePart(1, "Mouth", headPivot, new Vector3(0.42f, 0.2f, 0), new Vector3(0.6f, 0.6f, 1));
            mouthPosition = mouth.localPosition;
            stalk = CreatePart(2, "Stalk", transform, new Vector3(0, 0.43f, 0), new Vector3(0.7f, 0.8f, 1));
            leaves = CreatePart(3, "Leaves", transform, new Vector3(0, 0.14f, 0), new Vector3(1.05f, 0.7f, 1));
        }
        renderers[0].sortingOrder = sortingOrder + 2;
        renderers[1].sortingOrder = sortingOrder + 3;
        renderers[2].sortingOrder = sortingOrder;
        renderers[3].sortingOrder = sortingOrder + 1;
        ResetPose();
        SetColor(Color.white);
        return true;
    }

    private Transform CreatePart(int index, string partName, Transform parent, Vector3 position, Vector3 scale)
    {
        var renderer = new GameObject(partName).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.localPosition = position;
        renderer.transform.localScale = scale;
        renderer.sprite = parts[index];
        renderers[index] = renderer;
        return renderer.transform;
    }

    public void SetIdle(bool value) => idle = value;
    public void PlayAttack() => recoilTime = Time.time;

    public void SetColor(Color color)
    {
        foreach (var renderer in renderers)
            if (renderer != null) renderer.color = color;
    }

    public void SetAlpha(float alpha)
    {
        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;
            var color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }
    }

    private void LateUpdate()
    {
        if (headPivot == null) return;
        float wave = idle ? Mathf.Sin(Time.time * 2.8f + phase) : 0;
        float attack = recoilTime < 0 ? 0 : 1f - Mathf.Clamp01((Time.time - recoilTime) / 0.22f);
        attack *= attack;
        headPivot.localPosition = new Vector3(-0.06f * attack, 0.65f + wave * 0.025f, 0);
        headPivot.localRotation = Quaternion.Euler(0, 0, wave * 3f + attack * 7f);
        mouth.localPosition = mouthPosition + Vector3.left * (attack * 0.035f);
        mouth.localScale = new Vector3(0.6f * (1f - attack * 0.2f), 0.6f * (1f + attack * 0.2f), 1);
        stalk.localRotation = Quaternion.Euler(0, 0, wave * 1.5f);
        leaves.localRotation = Quaternion.Euler(0, 0, idle ? Mathf.Sin(Time.time * 3.4f + phase + 1f) * 2f : 0);
        leaves.localScale = new Vector3(1.05f * (1 + wave * 0.025f), 0.7f * (1 - wave * 0.035f), 1);
    }

    private void ResetPose()
    {
        idle = false;
        recoilTime = -1;
        if (headPivot == null) return;
        headPivot.localPosition = new Vector3(0, 0.65f, 0);
        headPivot.localRotation = Quaternion.identity;
        mouth.localPosition = mouthPosition;
        mouth.localScale = new Vector3(0.6f, 0.6f, 1);
        stalk.localRotation = Quaternion.identity;
        leaves.localRotation = Quaternion.identity;
        leaves.localScale = new Vector3(1.05f, 0.7f, 1);
    }

    private void OnDisable() => ResetPose();
}
