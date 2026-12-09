using UnityEngine;

public sealed class BalanceCombatHUD : MonoBehaviour
{
    private void OnGUI()
    {
        var flow = GameFlowManager.Instance;
        if (flow.CurrentState == GameState.CardSelection)
        {
            DrawTrialToggle(flow);
            return;
        }
        if (flow.CurrentState == GameState.Win)
        {
            DrawVictory(flow);
            return;
        }
        if (Event.current.type != EventType.Repaint || flow.CurrentState != GameState.Playing) return;

        var camera = Camera.main;
        if (camera == null) return;
        Color previousColor = GUI.color;
        var boss = WaveManager.Instance.ActiveBoss;
        if (boss != null && !boss.IsDead)
            DrawBossBar(boss, previousColor);
        foreach (var zombie in ZombieManager.Instance.ActiveZombies)
        {
            if (zombie == null || zombie.IsDead) continue;
            var data = zombie.Data;
            if (zombie.CurrentHP == data.maxHP && zombie.ArmorHP == data.armorHP) continue;

            float offset = data.zombieType switch
            {
                ZombieType.Gargantuar => 2.3f,
                ZombieType.Imp => 1.1f,
                _ => 1.55f
            };
            Vector3 screen = camera.WorldToScreenPoint(zombie.transform.position + Vector3.up * offset);
            if (screen.z <= 0) continue;

            float width = Mathf.Clamp(Screen.height * .052f, 30f, 55f);
            var bar = new Rect(screen.x - width / 2f, Screen.height - screen.y, width, 6f);
            DrawBar(bar, (float)zombie.CurrentHP / data.maxHP, new Color(.34f, .84f, .42f));
            if (zombie.ArmorHP > 0)
            {
                bar.y -= 4f;
                bar.height = 4f;
                DrawBar(bar, (float)zombie.ArmorHP / data.armorHP, new Color(.92f, .69f, .29f));
            }
        }
        GUI.color = previousColor;
    }

    private static void DrawBossBar(ZombieBase boss, Color textColor)
    {
        float width = Mathf.Min(380f, Screen.width * .56f);
        float left = (Screen.width - width) * .5f;
        float bottom = Screen.height - 55f;
        GUI.color = textColor;
        GUI.Box(new Rect(left, bottom, width, 48f), $"{boss.Data.zombieName}   {boss.CurrentHP}/{boss.Data.maxHP} HP   +{boss.ArmorHP}");
        DrawBar(new Rect(left + 10f, bottom + 25f, width - 20f, 10f),
            (float)boss.CurrentHP / boss.Data.maxHP, new Color(.83f, .25f, .29f));
    }

    private static void DrawTrialToggle(GameFlowManager flow)
    {
        float width = Mathf.Min(Screen.width - 16f, 312f);
        GUILayout.BeginArea(new Rect((Screen.width - width) * .5f, Screen.height - 105f, width, 40f), GUI.skin.box);
        string label = flow.UseVolleyTrial ? "Mode: Elemental volley trial" : "Mode: Standard battle";
        if (GUILayout.Button(label, GUILayout.Height(24)))
            flow.ToggleVolleyTrial();
        GUILayout.EndArea();
    }

    private static void DrawVictory(GameFlowManager flow)
    {
        bool next = ZodiacBattlefieldBackground.HasNextStage && !flow.UseVolleyTrial;
        GUILayout.BeginArea(new Rect(Screen.width * .5f - 140, Screen.height * .72f, 280, 100), GUI.skin.box);
        GUILayout.Label("Victory");
        if (GUILayout.Button(next ? "Next battlefield" : "Finish test", GUILayout.Height(30)))
            flow.OnWinChanged();
        if (GUILayout.Button("Replay battlefield", GUILayout.Height(26)))
            flow.OnRestartClicked();
        GUILayout.EndArea();
    }

    private static void DrawBar(Rect bar, float fraction, Color fill)
    {
        GUI.color = new Color(.05f, .07f, .11f, .92f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = fill;
        var inner = new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * Mathf.Clamp01(fraction), bar.height - 2);
        GUI.DrawTexture(inner, Texture2D.whiteTexture);
    }
}
