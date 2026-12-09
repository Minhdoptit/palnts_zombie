using System;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Rendering;

// Animation is a visual follower of Spine. Movement, damage and pooling still
// use the existing Spine events; frozen/slow tracks drive this rig at the same rate.
public sealed class ArticulatedZombieRig : MonoBehaviour
{
    [Serializable] public class Part
    {
        public string name;
        public string sprite;
        public int parent = -1;
        public int order;
        public Vector2 anchor, center, size;
        public bool visible = true;
    }
    [Serializable] public class Definition
    {
        public string name, signature, accent;
        public float height, tempo;
        public bool armored, heavy;
        public Part[] parts;
    }

    private static readonly Dictionary<string, Definition> definitions = new();
    private static readonly Dictionary<string, Sprite> sprites = new();
    private readonly Transform[] joints = new Transform[15];
    private readonly SpriteRenderer[] images = new SpriteRenderer[15];
    private readonly SpriteRenderer[] motes = new SpriteRenderer[8];
    private readonly bool[] removed = new bool[15];
    private Definition definition;
    private ZombieBase owner;
    private SkeletonAnimation skeleton;
    private SortingGroup group;
    private TrackEntry previousTrack;
    private float previousTrackTime, clock, hitAt = -100, biteAt = -100, stepAt = -100;
    private bool effects, dying;
    private float deathAt;
    private Color tint = Color.white;

    public static string Profile(ZombiePoolKey key) => key switch
    {
        ZombiePoolKey.BasicZombie => "basic",
        ZombiePoolKey.ConeheadZombie => "cone",
        ZombiePoolKey.BucketheadZombie => "bucket",
        ZombiePoolKey.BrickheadZombie => "ironcone",
        ZombiePoolKey.Gargantuar => "gargantuar",
        ZombiePoolKey.Imp => "imp",
        _ => null
    };

    private static Sprite Load(string path)
    {
        if (!sprites.TryGetValue(path, out var sprite)) sprites[path] = sprite = Resources.Load<Sprite>(path);
        return sprite;
    }

    public bool Initialize(ZombiePoolKey key, int order, int layer)
    {
        if (!ZodiacBattlefieldBackground.UsesCampaignPresentation) return false;
        string profile = Profile(key);
        if (profile == null) return false;
        if (!definitions.TryGetValue(profile, out var config))
        {
            var json = Resources.Load<TextAsset>("ZombieRigs/" + profile + "/rig");
            if (json == null) return false;
            config = JsonUtility.FromJson<Definition>(json.text);
            if (config?.parts == null || config.parts.Length != joints.Length) return false;
            definitions[profile] = config;
        }
        foreach (var p in config.parts) if (Load(p.sprite) == null) return false;
        owner = GetComponentInParent<ZombieBase>();
        skeleton = owner.GetComponent<SkeletonAnimation>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = layer;
        group.sortingOrder = order;
        if (definition != config)
        {
            definition = config;
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] == null)
                {
                    joints[i] = new GameObject(config.parts[i].name + "Pivot").transform;
                    images[i] = new GameObject("Cutout").AddComponent<SpriteRenderer>();
                    images[i].transform.SetParent(joints[i], false);
                }
                joints[i].SetParent(transform, false);
            }
            for (int i = 0; i < joints.Length; i++)
            {
                var p = config.parts[i];
                joints[i].SetParent(p.parent >= 0 ? joints[p.parent] : transform, false);
                images[i].sprite = Load(p.sprite);
                images[i].transform.localPosition = p.center;
                float fit = Mathf.Min(p.size.x / images[i].sprite.bounds.size.x, p.size.y / images[i].sprite.bounds.size.y);
                images[i].transform.localScale = new Vector3(fit, fit, 1);
                images[i].sortingOrder = p.order;
            }
            for (int i = 0; i < motes.Length; i++)
            {
                if (motes[i] == null)
                {
                    motes[i] = new GameObject("SignatureMote" + i).AddComponent<SpriteRenderer>();
                    motes[i].transform.SetParent(transform, false);
                }
                motes[i].sprite = Load(config.accent);
                motes[i].sortingOrder = 7;
            }
        }
        ResetPose();
        SetTint(Color.white);
        return true;
    }

    public void SetSorting(int order) { if (group != null) group.sortingOrder = order; }
    public void SetEffects(bool value) => effects = value;
    public void Hit() => hitAt = clock;
    public void Bite() => biteAt = clock;
    public void Step() { if (effects) stepAt = clock; }
    public void BeginDeath() { dying = true; deathAt = clock; }

    public void SetTint(Color value)
    {
        tint = value;
        foreach (var image in images) if (image != null) image.color = tint;
    }

    private void Drop(int index, Vector3 velocity, float spin)
    {
        if (removed[index] || !definition.parts[index].visible) return;
        ZombieRigDebris.Emit(images[index], velocity, spin, group.sortingOrder + 1, group.sortingLayerID);
        removed[index] = true;
        images[index].enabled = false;
    }

    public void DropArm()
    {
        Drop(4, new Vector3(-0.35f, 0.9f, 0) * definition.height, 120);
        if (definition.heavy)
        {
            var velocity = new Vector3(-0.2f, .6f, 0) * definition.height;
            Drop(9, velocity, 45);
            Drop(13, velocity, 45);
            Drop(14, velocity, 45);
        }
    }
    public void DropHead()
    {
        var velocity = new Vector3(-.32f, .7f, 0) * definition.height;
        Drop(0, velocity, 95);
        Drop(1, velocity, 95);
        if (definition.armored || definition.name == "imp") Drop(9, velocity, 95);
    }
    public bool DropArmor()
    {
        if (!definition.armored || removed[9]) return false;
        Drop(9, new Vector3(.25f, .95f, 0) * definition.height, -160);
        hitAt = clock;
        return true;
    }
    public void Burn()
    {
        for (int i = 0; i < images.Length; i++)
        {
            if (!images[i].enabled) continue;
            images[i].color = new Color(.20f, .14f, .12f, 1);
            Drop(i, new Vector3(Mathf.Sin(i * 2.3f) * .22f, .35f + i * .025f, 0) * definition.height, (i - 5) * 15f);
        }
    }

    private void LateUpdate()
    {
        if (definition == null) return;
        var track = skeleton.AnimationState.GetCurrent(0);
        if (track != null)
        {
            if (track == previousTrack) clock += Mathf.Max(0, track.TrackTime - previousTrackTime);
            previousTrack = track;
            previousTrackTime = track.TrackTime;
        }
        string state = track?.Animation?.Name;
        bool walk = !dying && state == AnimEvents.ANIM_WALK;
        bool eat = !dying && state == AnimEvents.ANIM_EAT;
        float phase = clock * definition.tempo * 1.65f;
        float stride = walk ? Mathf.Sin(phase) : 0;
        float breathe = !dying ? Mathf.Sin(phase * .65f) : 0;
        float bite = eat ? Mathf.Max(0, Mathf.Sin(phase * 1.7f)) : 0;
        float impact = Mathf.Clamp01(1f - (clock - hitAt) / .22f);
        float snap = Mathf.Clamp01(1f - (clock - biteAt) / .16f);
        float h = definition.height;
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i].localPosition = definition.parts[i].anchor;
            joints[i].localRotation = Quaternion.identity;
        }
        joints[2].localPosition += Vector3.up * (Mathf.Abs(stride) * .008f * h);
        Rotate(2, stride * (definition.heavy ? .6f : 1.2f) + bite * 2f);
        Rotate(0, -stride * 1.2f + breathe * .6f + impact * 2f);
        joints[0].localPosition += Vector3.left * ((bite * .012f + snap * .015f) * h);
        Rotate(1, bite * 7f + snap * 5f);
        float swing = definition.heavy ? 9f : definition.name == "imp" ? 20f : 15f;
        Rotate(3, -stride * swing + bite * 3f);
        Rotate(4, stride * swing * .45f - bite * 6f);
        Rotate(5, stride * swing);
        Rotate(6, stride * swing);
        float knee = Mathf.Max(0, -stride) * swing * 1.1f;
        Rotate(7, knee);
        Rotate(8, -stride * swing);
        // Counter-rotate shoes so a planted foot does not spin with the shin.
        Rotate(11, -stride * swing - knee);
        Rotate(12, stride * swing);
        if (definition.name == "basic") Rotate(9, -stride * 7f + breathe * 2f);
        else if (definition.name == "cone") Rotate(9, -stride * 2f + impact * 5f);
        else if (definition.name == "bucket") Rotate(9, stride * 1.2f + Mathf.Sin(clock * 50f) * impact * 3f);
        else if (definition.name == "ironcone") Rotate(9, -stride * .7f + impact * 1.5f);
        else if (definition.heavy)
        {
            Rotate(4, stride * 2f + bite * 12f + snap * 4f);
            Rotate(9, -stride * 1.2f);
            Rotate(10, -stride * 2.5f);
        }
        else if (definition.name == "imp")
        {
            Rotate(3, -stride * swing + bite * 4f);
            Rotate(5, stride * swing);
            Rotate(9, stride * 3f);
        }
        if (dying)
        {
            float duration = Mathf.Max(.1f, track?.Animation?.Duration ?? .8f);
            float t = Mathf.Clamp01((clock - deathAt) / (duration * .85f));
            Rotate(2, -65f * t * t);
            joints[2].localPosition += Vector3.down * (.18f * h * t);
            SetTint(new Color(tint.r, tint.g, tint.b, 1f - Mathf.InverseLerp(.7f, 1f, t)));
        }
        AnimateMotes(phase, h, impact);
    }

    private void Rotate(int i, float degrees) => joints[i].localRotation = Quaternion.Euler(0, 0, degrees);

    private void AnimateMotes(float phase, float height, float hit)
    {
        float age = clock - stepAt;
        float step = Mathf.Clamp01(age / .38f);
        bool burst = age >= 0 && age < .38f;
        for (int i = 0; i < motes.Length; i++)
        {
            var image = motes[i];
            image.enabled = effects && !dying && image.sprite != null && (burst || hit > 0);
            if (!image.enabled) continue;
            float theta = i * Mathf.PI * 2 / motes.Length;
            Vector3 center = hit > 0 && definition.armored
                ? joints[9].TransformPoint(definition.parts[9].center) : transform.TransformPoint(new Vector3(.03f, .035f, 0) * height);
            float spread = burst ? step : 1f - hit;
            float radius = definition.heavy ? .25f : definition.name == "imp" ? .14f : .10f;
            image.transform.position = center + new Vector3(Mathf.Cos(theta) * spread * radius,
                Mathf.Abs(Mathf.Sin(theta)) * spread * radius * .5f, 0) * height;
            float size = (definition.heavy ? .07f : .035f) * height * (1f - spread * .65f);
            float fit = size / Mathf.Max(image.sprite.bounds.size.x, image.sprite.bounds.size.y);
            image.transform.localScale = new Vector3(fit, fit, 1);
            image.transform.localRotation = Quaternion.Euler(0, 0, theta * Mathf.Rad2Deg + phase * 12f);
            image.color = new Color(1, 1, 1, (1f - spread) * .65f * tint.a);
        }
    }

    private void ResetPose()
    {
        if (definition == null) return;
        clock = previousTrackTime = 0;
        previousTrack = null;
        hitAt = biteAt = stepAt = -100;
        dying = false;
        effects = false;
        for (int i = 0; i < joints.Length; i++)
        {
            removed[i] = false;
            joints[i].localPosition = definition.parts[i].anchor;
            joints[i].localRotation = Quaternion.identity;
            images[i].enabled = definition.parts[i].visible;
        }
        foreach (var mote in motes) if (mote != null) mote.enabled = false;
    }
    private void OnDisable() => ResetPose();
}
