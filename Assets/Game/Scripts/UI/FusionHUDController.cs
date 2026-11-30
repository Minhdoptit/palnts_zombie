using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FusionHUDController : MonoBehaviour
{
    private static FusionHUDController instance;

    private bool showRecipeBook;
    private bool showSandbox;
    private int speedIndex;
    private readonly float[] speedSteps = { 1f, 2f, 3f };

    private PlantType? hoveredFusionResult;
    private Vector3 hoveredWorldPos;

    private string bannerText;
    private float bannerTimer;
    private Coroutine swarmCoroutine;
    private int remainingSwarmToSpawn;

    private Vector2 recipeScrollPos;

    private GUIStyle barBtnStyle;
    private GUIStyle activeBtnStyle;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle recipeRowStyle;
    private GUIStyle cherryRowStyle;
    private GUIStyle tooltipStyle;
    private GUIStyle bannerStyle;
    private Texture2D darkBgTex;
    private Texture2D btnBgTex;
    private Texture2D activeBtnBgTex;
    private Texture2D goldBgTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("FusionHUDController");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FusionHUDController>();
    }

    public static void SetHoverFusion(PlantType result, Vector3 worldPos)
    {
        if (instance == null) return;
        instance.hoveredFusionResult = result;
        instance.hoveredWorldPos = worldPos;
    }

    public static void ClearHoverFusion()
    {
        if (instance == null) return;
        instance.hoveredFusionResult = null;
    }

    public static void ShowFusionBanner(PlantType result)
    {
        if (instance == null) return;
        string displayName = GetPlantDisplayName(result);
        instance.bannerText = $"FUSED: {displayName}!";
        instance.bannerTimer = 2.0f;
    }

    private void Update()
    {
        if (bannerTimer > 0f)
            bannerTimer -= Time.unscaledDeltaTime;

        if (!IsInBattle()) return;

        if (Input.GetKeyDown(KeyCode.F))
            showRecipeBook = !showRecipeBook;
    }

    private bool IsInBattle()
    {
        return GameFlowManager.Instance != null
            && GameFlowManager.Instance.CurrentState == GameState.Playing;
    }

    private void EnsureStyles()
    {
        if (barBtnStyle != null) return;

        darkBgTex = MakeTex(new Color(0.10f, 0.11f, 0.14f, 0.90f));
        btnBgTex = MakeTex(new Color(0.18f, 0.22f, 0.28f, 0.92f));
        activeBtnBgTex = MakeTex(new Color(0.78f, 0.22f, 0.18f, 0.95f));
        goldBgTex = MakeTex(new Color(0.95f, 0.72f, 0.12f, 0.96f));

        barBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        barBtnStyle.normal.textColor = Color.white;
        barBtnStyle.hover.textColor = new Color(1f, 0.92f, 0.55f);
        barBtnStyle.normal.background = btnBgTex;
        barBtnStyle.hover.background = darkBgTex;

        activeBtnStyle = new GUIStyle(barBtnStyle);
        activeBtnStyle.normal.background = activeBtnBgTex;
        activeBtnStyle.hover.background = activeBtnBgTex;

        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = darkBgTex;
        panelStyle.padding = new RectOffset(14, 14, 12, 12);

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);

        recipeRowStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Normal
        };
        recipeRowStyle.normal.textColor = new Color(0.92f, 0.94f, 0.97f);

        cherryRowStyle = new GUIStyle(recipeRowStyle)
        {
            fontStyle = FontStyle.Bold
        };
        cherryRowStyle.normal.textColor = new Color(1f, 0.52f, 0.48f);

        tooltipStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        tooltipStyle.normal.background = goldBgTex;
        tooltipStyle.normal.textColor = new Color(0.12f, 0.06f, 0.02f);

        bannerStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        bannerStyle.normal.background = activeBtnBgTex;
        bannerStyle.normal.textColor = new Color(1f, 0.94f, 0.55f);
    }

    private void OnGUI()
    {
        if (!IsInBattle()) return;
        EnsureStyles();

        DrawTopToolbar();
        if (showSandbox) DrawSandboxBar();
        if (showRecipeBook) DrawRecipeBook();
        DrawHoverTooltip();
        DrawFusionBanner();
    }

    private void DrawTopToolbar()
    {
        float y = 12f;
        float h = 34f;
        float rightEdge = Screen.width - 78f;

        // Sandbox toggle
        Rect sandboxRect = new Rect(rightEdge - 102f, y, 96f, h);
        if (GUI.Button(sandboxRect, "Sandbox", showSandbox ? activeBtnStyle : barBtnStyle))
            showSandbox = !showSandbox;

        // Recipe Book toggle
        Rect recipeRect = new Rect(sandboxRect.x - 122f, y, 116f, h);
        if (GUI.Button(recipeRect, "Recipes (F)", showRecipeBook ? activeBtnStyle : barBtnStyle))
            showRecipeBook = !showRecipeBook;

        // Speed 1x / 2x / 3x
        Rect speedRect = new Rect(recipeRect.x - 74f, y, 68f, h);
        string speedLabel = $"{speedSteps[speedIndex]:0}x";
        if (GUI.Button(speedRect, speedLabel, speedIndex > 0 ? activeBtnStyle : barBtnStyle))
        {
            speedIndex = (speedIndex + 1) % speedSteps.Length;
            Time.timeScale = speedSteps[speedIndex];
        }
    }

    private void DrawSandboxBar()
    {
        float h = 30f;
        float rightEdge = Screen.width - 78f;

        // Row 1: Utility (+500 Sun, Reset CD, Clear Lawn)
        float y1 = 50f;
        Rect clearRect = new Rect(rightEdge - 96f, y1, 90f, h);
        if (GUI.Button(clearRect, "Clear Lawn", barBtnStyle))
            PlantManager.Instance?.ClearAllPlants();

        Rect cdRect = new Rect(clearRect.x - 94f, y1, 88f, h);
        if (GUI.Button(cdRect, "Reset CD", barBtnStyle))
            BattleStarter.Instance?.ResetAllCooldowns();

        Rect sunRect = new Rect(cdRect.x - 96f, y1, 90f, h);
        if (GUI.Button(sunRect, "+500 Sun", barBtnStyle))
            SunManager.Instance?.CollectSun(500);

        // Row 2: Challenge Formations (Team Fire, Team Ice, Fire VS Ice)
        float y2 = 84f;
        Rect vsRect = new Rect(rightEdge - 102f, y2, 96f, h);
        if (GUI.Button(vsRect, "Fire VS Ice", activeBtnStyle))
            DeployFormation("Fire VS Ice");

        Rect iceRect = new Rect(vsRect.x - 94f, y2, 88f, h);
        if (GUI.Button(iceRect, "Team Ice", barBtnStyle))
            DeployFormation("Team Ice");

        Rect fireRect = new Rect(iceRect.x - 96f, y2, 90f, h);
        if (GUI.Button(fireRect, "Team Fire", activeBtnStyle))
            DeployFormation("Team Fire");

        // Row 3: Random Zombie Swarm (+15, +50, +100)
        float y3 = 118f;
        Rect z100Rect = new Rect(rightEdge - 106f, y3, 100f, h);
        if (GUI.Button(z100Rect, "+100 Random", activeBtnStyle))
            StartRandomSwarm(100);

        Rect z50Rect = new Rect(z100Rect.x - 96f, y3, 90f, h);
        if (GUI.Button(z50Rect, "+50 Random", barBtnStyle))
            StartRandomSwarm(50);

        Rect z15Rect = new Rect(z50Rect.x - 96f, y3, 90f, h);
        if (GUI.Button(z15Rect, "+15 Random", barBtnStyle))
            StartRandomSwarm(15);

        // Live Zombie counter badge
        int activeZombies = ZombieManager.Instance != null ? ZombieManager.Instance.ActiveZombies.Count : 0;
        if (activeZombies > 0 || remainingSwarmToSpawn > 0)
        {
            string status = remainingSwarmToSpawn > 0
                ? $"Zombies: {activeZombies} (+{remainingSwarmToSpawn} incoming)"
                : $"Active Zombies: {activeZombies}";
            GUI.Box(new Rect((Screen.width - 250f) * 0.5f, 12f, 250f, 30f), status, tooltipStyle);
        }
    }

    private void DeployFormation(string mode)
    {
        if (PlantManager.Instance == null || GridManager.Instance == null) return;
        PlantManager.Instance.ClearAllPlants();

        int rows = GridManager.Instance.Row;
        for (int r = 0; r < rows; r++)
        {
            if (mode == "Team Fire")
            {
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 1), PlantType.CherrySunflower);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 2), r % 2 == 0 ? PlantType.FireGatling : PlantType.CherryGatling);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 3), r % 2 == 0 ? PlantType.CherryRepeater : PlantType.Fireshooter);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 4), PlantType.Exonut);
            }
            else if (mode == "Team Ice")
            {
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 1), PlantType.Twinflower);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 2), PlantType.IceGatling);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 3), r % 2 == 0 ? PlantType.WinterMelon : PlantType.Snowpea);
                PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 4), PlantType.Tallnut);
            }
            else // Fire VS Ice
            {
                if (r < 2)
                {
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 1), PlantType.CherrySunflower);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 2), PlantType.FireGatling);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 3), PlantType.CherryGatling);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 4), PlantType.Exonut);
                }
                else if (r == 2)
                {
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 1), PlantType.CherrySunflower);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 2), PlantType.FrostfirePea);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 3), PlantType.CherryGatling);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 4), PlantType.Exonut);
                }
                else
                {
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 1), PlantType.Twinflower);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 2), PlantType.IceGatling);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 3), PlantType.Snowpea);
                    PlantManager.Instance.SpawnPlantDirect(GridManager.Instance.GetCell(r, 4), PlantType.Tallnut);
                }
            }
        }

        bannerText = $"DEPLOYED: {mode.ToUpper()}!";
        bannerTimer = 2.0f;
    }

    private void StartRandomSwarm(int count)
    {
        remainingSwarmToSpawn += count;
        if (swarmCoroutine == null)
            swarmCoroutine = StartCoroutine(SpawnSwarmRoutine());
        bannerText = $"INCOMING +{count} RANDOM ZOMBIES!";
        bannerTimer = 2.0f;
    }

    private IEnumerator SpawnSwarmRoutine()
    {
        ZombieType[] pool =
        {
            ZombieType.Basic,
            ZombieType.Basic,
            ZombieType.Conehead,
            ZombieType.Conehead,
            ZombieType.Bucket,
            ZombieType.Brickhead
        };

        while (remainingSwarmToSpawn > 0)
        {
            if (IsInBattle() && ZombieManager.Instance != null && GridManager.Instance != null)
            {
                int row = Random.Range(0, Mathf.Max(1, GridManager.Instance.Row));
                var type = pool[Random.Range(0, pool.Length)];
                ZombieManager.Instance.Spawn(type, row);
                remainingSwarmToSpawn--;
            }
            yield return new WaitForSeconds(0.18f);
        }

        swarmCoroutine = null;
    }

    private void DrawRecipeBook()
    {
        float width = Mathf.Min(440f, Screen.width - 40f);
        float height = Mathf.Min(420f, Screen.height - 170f);
        Rect panelRect = new Rect(Screen.width - width - 20f, showSandbox ? 156f : 56f, width, height);

        GUILayout.BeginArea(panelRect, panelStyle);
        GUILayout.BeginHorizontal();
        GUILayout.Label("PVZ FUSION 4.x - FUSION RECIPES", titleStyle);
        if (GUILayout.Button("X", activeBtnStyle, GUILayout.Width(30f), GUILayout.Height(26f)))
            showRecipeBook = false;
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        recipeScrollPos = GUILayout.BeginScrollView(recipeScrollPos);

        var recipes = FusionDatabaseMono.DB?.GetAllRecipes();
        if (recipes != null)
        {
            var cherryList = new List<string>();
            var normalList = new List<string>();

            foreach (var kv in recipes)
            {
                if (kv.Key.A == PlantType.GreenGourd || kv.Key.B == PlantType.GreenGourd) continue;

                string line = $"{GetPlantDisplayName(kv.Key.A)}  +  {GetPlantDisplayName(kv.Key.B)}  =  {GetPlantDisplayName(kv.Value)}";
                bool isCherry = kv.Key.A == PlantType.CherryBomb || kv.Key.B == PlantType.CherryBomb
                    || kv.Value == PlantType.CherryPeashooter || kv.Value == PlantType.CherryRepeater
                    || kv.Value == PlantType.CherryGatling || kv.Value == PlantType.CherrySunflower
                    || kv.Value == PlantType.Exonut;

                if (isCherry) cherryList.Add(line);
                else normalList.Add(line);
            }

            GUILayout.Label("[ CHERRY FUSION 4.x ]", cherryRowStyle);
            foreach (var line in cherryList)
                GUILayout.Label("  • " + line, cherryRowStyle);

            GUILayout.Space(8f);
            GUILayout.Label("[ OTHER FUSIONS ]", titleStyle);
            foreach (var line in normalList)
                GUILayout.Label("  • " + line, recipeRowStyle);
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawHoverTooltip()
    {
        if (!hoveredFusionResult.HasValue) return;
        if (Camera.main == null) return;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(hoveredWorldPos + new Vector3(0f, 0.9f, 0f));
        float guiX = screenPos.x;
        float guiY = Screen.height - screenPos.y;

        string text = $"FUSE -> {GetPlantDisplayName(hoveredFusionResult.Value)}";
        Vector2 size = tooltipStyle.CalcSize(new GUIContent(text));
        float w = size.x + 24f;
        float h = 30f;

        Rect rect = new Rect(
            Mathf.Clamp(guiX - w * 0.5f, 8f, Screen.width - w - 8f),
            Mathf.Clamp(guiY - h - 10f, 8f, Screen.height - h - 8f),
            w,
            h);

        GUI.Box(rect, text, tooltipStyle);
    }

    private void DrawFusionBanner()
    {
        if (bannerTimer <= 0f || string.IsNullOrEmpty(bannerText)) return;

        float w = 320f;
        float h = 42f;
        Rect rect = new Rect((Screen.width - w) * 0.5f, 58f, w, h);
        GUI.Box(rect, bannerText, bannerStyle);
    }

    private void SpawnShowcaseWave()
    {
        if (ZombieManager.Instance == null || GridManager.Instance == null) return;
        ZombieType[] showcaseTypes =
        {
            ZombieType.Basic,
            ZombieType.Conehead,
            ZombieType.Bucket,
            ZombieType.Brickhead,
            ZombieType.Conehead
        };

        int rows = Mathf.Max(1, GridManager.Instance.Row);
        for (int r = 0; r < rows; r++)
        {
            var type = showcaseTypes[r % showcaseTypes.Length];
            ZombieManager.Instance.Spawn(type, r);
        }
    }

    private static string GetPlantDisplayName(PlantType type)
    {
        if (PlantManager.Instance != null)
        {
            var data = PlantManager.Instance.TryGetPlantData(type);
            if (data != null && !string.IsNullOrEmpty(data.plantName))
                return data.plantName;
        }
        return type.ToString();
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
