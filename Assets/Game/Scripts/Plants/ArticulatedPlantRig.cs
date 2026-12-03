using System;
using System.Collections.Generic;
using UnityEngine;

// Each sprite is a separate, complete cutout. Spine remains the gameplay clock.
public sealed class ArticulatedPlantRig : MonoBehaviour
{
    [Serializable] public class Part
    {
        public string name;
        public string sprite;
        public int parent = -1;
        public int order;
        public Vector2 anchor;
        public Vector2 center;
        public Vector2 size;
    }

    [Serializable] public class Definition
    {
        public string name;
        public string kind;
        public string signature;
        public float tempo = 2.8f;
        public float recoil = 1f;
        public float sway = 3f;
        public Part[] parts;
        public string accent;
    }

    private static readonly Dictionary<string, Definition> definitions = new();
    private static readonly Dictionary<string, Sprite> sprites = new();
    private readonly Transform[] joints = new Transform[5];
    private readonly SpriteRenderer[] images = new SpriteRenderer[5];
    private readonly SpriteRenderer[] motes = new SpriteRenderer[8];
    private Definition definition;
    private string currentProfile;
    private PlantType plant;
    private bool idle;
    private bool effects;
    private float phase;
    private float shotTime = -100f;
    private float windupTime = -100f;
    private int shotIndex;
    private bool rearShot;
    private Color tint = Color.white;
    private bool Pult => definition != null && definition.kind == "pult";
    private bool Gatling => definition != null && definition.kind == "gatling";

    public bool Initialize(PlantType type, int sortingOrder)
    {
        string profile = WordShooterVisuals.Profile(type, PoolKey.PeaProjectile);
        if (profile == null) return false;
        if (!definitions.TryGetValue(profile, out var config))
        {
            var json = Resources.Load<TextAsset>("PlantRigs/" + profile + "/rig");
            if (json == null) return false;
            config = JsonUtility.FromJson<Definition>(json.text);
            if (config == null || config.parts == null || config.parts.Length != 5) return false;
            definitions[profile] = config;
        }
        // Validate before hiding the existing rendering, so missing art has a safe fallback.
        foreach (var part in config.parts)
            if (Load(part.sprite) == null) return false;

        plant = type;
        definition = config;
        if (currentProfile != profile)
        {
            currentProfile = profile;
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null)
                {
                    joints[i] = new GameObject("PartPivot" + i).transform;
                    images[i] = new GameObject("Cutout" + i).AddComponent<SpriteRenderer>();
                    images[i].transform.SetParent(joints[i], false);
                }
                joints[i].SetParent(transform, false);
            }
            // Attach in a second pass; the head can refer to a stem created later.
            for (int i = 0; i < joints.Length; i++)
            {
                var part = config.parts[i];
                joints[i].name = part.name + "Pivot";
                joints[i].SetParent(part.parent >= 0 ? joints[part.parent] : transform, false);
                images[i].sprite = Load(part.sprite);
                images[i].transform.localPosition = part.center;
                float scale = Mathf.Min(part.size.x / images[i].sprite.bounds.size.x,
                                        part.size.y / images[i].sprite.bounds.size.y);
                images[i].transform.localScale = new Vector3(scale, scale, 1f);
            }
            phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }
        for (int i = 0; i < images.Length; i++) images[i].sortingOrder = sortingOrder + config.parts[i].order;
        for (int i = 0; i < motes.Length; i++)
        {
            if (motes[i] == null)
            {
                motes[i] = new GameObject("SignatureMote" + i).AddComponent<SpriteRenderer>();
                motes[i].transform.SetParent(transform, false);
            }
            motes[i].sprite = Load(config.accent);
            motes[i].sortingOrder = sortingOrder + 4;
        }
        ResetPose();
        SetColor(Color.white);
        return true;
    }

    private static Sprite Load(string path)
    {
        if (!sprites.TryGetValue(path, out var sprite))
        {
            sprite = Resources.Load<Sprite>(path);
            sprites[path] = sprite;
        }
        return sprite;
    }

    public void SetIdle(bool value, bool showEffects = false)
    {
        idle = value;
        effects = showEffects;
    }

    public void Windup() => windupTime = Time.time;

    public void PlayAttack(bool facingLeft = false)
    {
        shotTime = Time.time;
        windupTime = -100f;
        shotIndex++;
        rearShot = facingLeft;
    }

    public Vector3 GetEmissionPosition(bool facingLeft)
    {
        if (Pult) return joints[2].TransformPoint(definition.parts[2].center);
        if (facingLeft && plant == PlantType.Splitpea)
        {
            var rear = images[4];
            return rear.transform.TransformPoint(new Vector3(-rear.sprite.bounds.extents.x * 0.9f, 0, 0));
        }
        var action = images[1];
        return action.transform.TransformPoint(new Vector3(action.sprite.bounds.extents.x * 0.9f, 0, 0));
    }

    public void SetColor(Color color)
    {
        tint = color;
        foreach (var image in images) if (image != null) image.color = color;
    }

    public void SetAlpha(float alpha)
    {
        tint.a = alpha;
        SetColor(tint);
    }

    private void LateUpdate()
    {
        if (definition == null) return;
        float time = Time.time;
        float wave = idle ? Mathf.Sin(time * definition.tempo + phase) : 0f;
        float age = time - shotTime;
        float kick = age < 0.34f ? Mathf.Sin(Mathf.Clamp01(age / 0.34f) * Mathf.PI) : 0f;
        float bounce = Mathf.Sin(Mathf.Clamp01(age / 0.4f) * Mathf.PI * 2f) * Mathf.Exp(-age * 7f);
        float charge = Mathf.Clamp01((time - windupTime) / 0.28f);
        if (time - windupTime > 0.8f) charge = 0;
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i].localPosition = definition.parts[i].anchor;
            joints[i].localRotation = Quaternion.identity;
            joints[i].localScale = Vector3.one;
        }

        if (Pult)
        {
            // A true throwing arm, payload and body move independently.
            joints[0].localScale = new Vector3(1f + kick * 0.075f, 1f - kick * 0.06f, 1f);
            joints[1].localRotation = Quaternion.Euler(0, 0,
                wave * definition.sway + charge * (14f + definition.recoil * 2f)
                - kick * (28f + definition.recoil * 7f));
            images[2].enabled = age > 0.48f; // release/reload the visible basket payload
            joints[2].localRotation = Quaternion.Euler(0, 0, wave * -5f);
        }
        else
        {
            float strength = definition.recoil;
            joints[0].localPosition += new Vector3(-kick * 0.055f * strength, wave * 0.018f, 0);
            joints[0].localRotation = Quaternion.Euler(0, 0, wave * definition.sway + bounce * 5f * strength);
            joints[1].localPosition += Vector3.left * (kick * 0.06f * strength);
            joints[1].localScale = new Vector3(1f - kick * 0.22f, 1f + kick * 0.12f, 1f);
            if (Gatling)
            {
                // Barrel vibration stays small so the firing direction remains readable.
                joints[1].localRotation = Quaternion.Euler(0, 0,
                    Mathf.Sin(time * 90f) * kick * 3f + wave * 0.6f);
                joints[1].localPosition += Vector3.up * (Mathf.Sin(time * 110f) * kick * 0.012f);
            }
            if (plant == PlantType.GooPeashooter)
            {
                joints[0].localScale = new Vector3(1f + wave * 0.035f + kick * 0.05f,
                    1f - wave * 0.025f - kick * 0.05f, 1f);
            }
            if (plant == PlantType.Repeater || plant == PlantType.CherryRepeater)
                joints[1].localPosition += Vector3.left * (Mathf.Abs(bounce) * 0.035f);
            if (plant == PlantType.CherryPeashooter || plant == PlantType.CherryRepeater)
            {
                float heartbeat = idle ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 4f + phase)), 8f) : 0;
                joints[0].localScale = new Vector3(1f + heartbeat * 0.018f, 1f - heartbeat * 0.012f, 1f);
            }
            if (plant == PlantType.Splitpea)
                joints[4].localRotation = Quaternion.Euler(0, 0, -wave * 3f - (rearShot ? kick * 9f : 0));
            if (plant == PlantType.PeaVine)
                joints[0].localScale = new Vector3(1f + kick * 0.07f, 1f - kick * 0.06f, 1f);
            joints[2].localRotation = Quaternion.Euler(0, 0, wave * 1.8f + kick * 2f);
        }
        joints[3].localRotation = Quaternion.Euler(0, 0, wave * 3f - kick * 5f);
        if (plant != PlantType.Splitpea)
            joints[4].localRotation = Quaternion.Euler(0, 0, -wave * 3.8f + kick * 5f);
        AnimateSignature(time, age);
    }

    private void AnimateSignature(float time, float age)
    {
        bool burst = effects && age < 0.5f;
        Vector3 origin = transform.InverseTransformPoint(GetEmissionPosition(rearShot));
        float direction = rearShot ? -1f : 1f;
        float progress = Mathf.Clamp01(age / 0.5f);
        for (int i = 0; i < motes.Length; i++)
        {
            var image = motes[i];
            image.enabled = effects && image.sprite != null && (burst || (idle && i < 3));
            if (!image.enabled) continue;
            float angle = i * Mathf.PI * 2f / motes.Length;
            float spin = time * (0.7f + (int)plant % 4 * 0.14f) + angle + phase;
            Vector3 offset;
            float alpha;
            float size;
            if (burst)
            {
                float spread = progress * (0.32f + (i % 3) * 0.09f);
                if (Pult)
                    offset = new Vector3(direction * progress * (0.25f + i * 0.045f),
                        Mathf.Sin(progress * Mathf.PI) * 0.28f - progress * progress * i * 0.018f, 0);
                else if (Gatling)
                    offset = new Vector3(direction * spread * 0.7f,
                        Mathf.Sin(angle + shotIndex * 0.5f) * spread * 0.65f, 0);
                else if (plant == PlantType.PeaVine || plant == PlantType.GooPeashooter)
                    offset = new Vector3(direction * spread, Mathf.Sin(angle + progress * 7f) * spread * 0.5f, 0);
                else
                    offset = new Vector3(direction * (0.05f + spread), Mathf.Sin(angle) * spread * 0.6f, 0);
                image.transform.localPosition = origin + offset;
                alpha = 0.85f * (1f - progress);
                size = Mathf.Lerp(0.11f, 0.035f, progress);
            }
            else
            {
                float cycle = Mathf.Repeat(time * 0.33f + i / 3f + phase, 1f);
                if (plant == PlantType.Fireshooter || plant == PlantType.FireGatling || plant == PlantType.PepperPult)
                    offset = new Vector3(Mathf.Sin(spin) * 0.28f, 0.6f + cycle * 0.6f, 0);
                else if (plant == PlantType.GooPeashooter)
                    offset = new Vector3(Mathf.Cos(spin) * 0.35f, 0.8f - cycle * 0.55f, 0);
                else if (plant == PlantType.PeaVine)
                    offset = new Vector3(Mathf.Cos(spin) * 0.46f, 0.22f + Mathf.Sin(spin) * 0.12f, 0);
                else
                    offset = new Vector3(Mathf.Cos(spin) * 0.42f, 0.75f + Mathf.Sin(spin) * 0.22f, 0);
                image.transform.localPosition = offset;
                alpha = Mathf.Sin(cycle * Mathf.PI) * 0.35f;
                size = 0.065f;
            }
            if (plant == PlantType.FrostfirePea)
                image.color = (i + shotIndex) % 2 == 0
                    ? new Color(1f, 0.58f, 0.25f, alpha * tint.a)
                    : new Color(0.4f, 0.9f, 1f, alpha * tint.a);
            else image.color = new Color(1f, 1f, 1f, alpha * tint.a);
            float fit = size / Mathf.Max(image.sprite.bounds.size.x, image.sprite.bounds.size.y);
            image.transform.localScale = new Vector3(fit, fit, 1);
            image.transform.localRotation = Quaternion.Euler(0, 0, spin * Mathf.Rad2Deg);
        }
    }

    private void ResetPose()
    {
        idle = false;
        effects = false;
        shotTime = windupTime = -100f;
        shotIndex = 0;
        rearShot = false;
        if (definition == null) return;
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i].localPosition = definition.parts[i].anchor;
            joints[i].localRotation = Quaternion.identity;
            joints[i].localScale = Vector3.one;
            images[i].enabled = true;
        }
        foreach (var mote in motes) if (mote != null) mote.enabled = false;
    }

    private void OnDisable() => ResetPose();
}
