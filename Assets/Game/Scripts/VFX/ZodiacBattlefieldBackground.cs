using UnityEngine;
using UnityEngine.SceneManagement;

// The painted grid is not mathematically uniform. Piecewise UV mapping pins
// every painted boundary to a real cell boundary, without resizing gameplay.
[DefaultExecutionOrder(10000)]
public sealed class ZodiacBattlefieldBackground : MonoBehaviour
{
    public const string BalanceTestScene = "Scene_BalanceTest";
    public const string CampaignScene = "Scene_Game";
    public static bool IsBalanceTest => SceneManager.GetActiveScene().name == BalanceTestScene;
    public static bool UsesCampaignPresentation => IsBalanceTest || SceneManager.GetActiveScene().name == CampaignScene;

    public static int StageIndex { get; private set; }
    public static int StageCount => CampaignCatalog.Current.Count;
    public static int CurrentStage => IsBalanceTest ? StageIndex : GameSettings.SelectedLevel;
    public static bool HasNextStage => CurrentStage + 1 < StageCount;

    public static void AdvanceStage()
    {
        if (!HasNextStage) return;
        if (IsBalanceTest) StageIndex++;
        else GameSettings.SelectedLevel++;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStage() => StageIndex = 0;

    private Mesh mesh;
    private Material material;
    private SpriteRenderer source;
    private GameObject panorama;
    private Bounds worldBounds;
    private bool ready;

    // Also handles a scene that was already open when its saved transform was
    // edited on disk. Always derive geometry from the actual gameplay grid.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        FindBackground();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindBackground();

    private static void FindBackground()
    {
        if (!UsesCampaignPresentation) return;
        foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (renderer.sprite == null || renderer.sprite.name != "ZodiacSanctuary") continue;
            if (renderer.GetComponent<ZodiacBattlefieldBackground>() == null)
                renderer.gameObject.AddComponent<ZodiacBattlefieldBackground>();
        }
    }

    private void Start()
    {
        source = GetComponent<SpriteRenderer>();
        if (source == null || source.sprite == null) return;
        int stage = Mathf.Clamp(CurrentStage, 0, StageCount - 1);
        if (!BuildStage(stage)) BuildStage(0);
    }

    public bool SelectStage(int stage)
    {
        if (!IsBalanceTest || stage < 0 || stage >= StageCount ||
            GameFlowManager.Instance?.CurrentState != GameState.CardSelection) return false;
        if (stage == StageIndex) return true;
        if (!BuildStage(stage)) return false;
        StageIndex = stage;
        SunSpawner.Instance.RefreshStage();
        return true;
    }

    private void OnGUI()
    {
        if (!UsesCampaignPresentation || GameFlowManager.Instance?.CurrentState != GameState.CardSelection) return;
        float width = Mathf.Min(Screen.width - 16f, 400f);
        GUILayout.BeginArea(new Rect((Screen.width - width) * .5f, Screen.height - 56f, width, 42f), GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (IsBalanceTest && GUILayout.Button("<", GUILayout.Width(30)))
            SelectStage((StageIndex + StageCount - 1) % StageCount);
        int waves = WaveManager.Instance.WaveLevelData.bigWaves.Count;
        int stage = Mathf.Clamp(CurrentStage, 0, StageCount - 1);
        GUILayout.Label($"{stage + 1}/{StageCount}   {CampaignCatalog.Current.GetStage(stage).displayName}   |   {waves} waves");
        if (IsBalanceTest && GUILayout.Button(">", GUILayout.Width(30)))
            SelectStage((StageIndex + 1) % StageCount);
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private bool BuildStage(int stage)
    {
        var grid = GridManager.Instance;
        var profile = CampaignCatalog.Current.GetStage(stage);
        var sprite = profile.battlefield;
        if (sprite == null || grid == null) return false;
        var columns = profile.boardColumns;
        var rows = profile.boardRows;
        if (columns == null || columns.Length != 10 || rows == null || rows.Length != 6)
        {
            Debug.LogError($"Expected 10 column and 6 row boundaries for {profile.displayName}.", profile);
            return false;
        }
        float sourceWidth = sprite.rect.width;
        float sourceHeight = sprite.rect.height;
        ReleasePanorama();
        Vector2 step = grid.CellSize;
        Vector3 origin = grid.transform.position;
        float left = origin.x + step.x * .5f;
        float top = origin.y + step.y * 4.5f;
        float xPixel = step.x * 9f / (columns[9] - columns[0]);
        float yPixel = step.y * 5f / (rows[5] - rows[0]);
        float[] x = new float[12];
        float[] y = new float[8];
        float[] u = new float[12];
        float[] v = new float[8];
        x[0] = left - columns[0] * xPixel;
        x[11] = left + (sourceWidth - columns[0]) * xPixel;
        u[0] = 0; u[11] = 1;
        y[0] = top + rows[0] * yPixel;
        y[7] = top - (sourceHeight - rows[0]) * yPixel;
        v[0] = 1; v[7] = 0;
        for (int i = 0; i < 10; i++)
        {
            x[i + 1] = left + i * step.x;
            u[i + 1] = columns[i] / sourceWidth;
        }
        for (int i = 0; i < 6; i++)
        {
            y[i + 1] = top - i * step.y;
            v[i + 1] = 1f - rows[i] / sourceHeight;
        }
        var vertices = new Vector3[96];
        var uv = new Vector2[96];
        var colors = new Color[96];
        Rect rect = sprite.textureRect;
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 12; col++)
            {
                int i = row * 12 + col;
                vertices[i] = transform.InverseTransformPoint(new Vector3(x[col], y[row], transform.position.z));
                uv[i] = new Vector2((rect.x + u[col] * rect.width) / sprite.texture.width,
                    (rect.y + v[row] * rect.height) / sprite.texture.height);
                colors[i] = Color.white;
            }
        int[] triangles = new int[11 * 7 * 6];
        int t = 0;
        for (int row = 0; row < 7; row++)
            for (int col = 0; col < 11; col++)
            {
                int i = row * 12 + col;
                triangles[t++] = i; triangles[t++] = i + 1; triangles[t++] = i + 12;
                triangles[t++] = i + 1; triangles[t++] = i + 13; triangles[t++] = i + 12;
            }
        mesh = new Mesh { name = "ZodiacGridAlignedMesh" };
        mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.triangles = triangles;
        mesh.RecalculateBounds();
        panorama = new GameObject("GridAlignedPanorama");
        panorama.transform.SetParent(transform, false);
        panorama.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = panorama.AddComponent<MeshRenderer>();
        material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = sprite.texture;
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        source.enabled = false;
        worldBounds = new Bounds(new Vector3((x[0] + x[11]) * .5f, (y[0] + y[7]) * .5f, 0),
            new Vector3(x[11] - x[0], y[0] - y[7], 1));
        ready = true;
        FitCamera();
        return true;
    }

    private void LateUpdate() { if (ready) FitCamera(); }

    private void FitCamera()
    {
        var camera = Camera.main;
        if (camera == null || !camera.orthographic) return;
        // Enforce the real play camera, even if an open Editor scene retained
        // the previous zoom. Clamp after the intro camera tween each frame.
        float half = Mathf.Min(5.6f, worldBounds.extents.y - .01f,
            (worldBounds.extents.x - .01f) / camera.aspect);
        camera.orthographicSize = half;
        float width = half * camera.aspect;
        Vector3 p = camera.transform.position;
        p.x = Mathf.Clamp(p.x, worldBounds.min.x + width, worldBounds.max.x - width);
        p.y = Mathf.Clamp(p.y, worldBounds.min.y + half, worldBounds.max.y - half);
        camera.transform.position = p;
    }

    private void OnDestroy() => ReleasePanorama();

    private void ReleasePanorama()
    {
        if (panorama != null) { panorama.SetActive(false); Destroy(panorama); }
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}
