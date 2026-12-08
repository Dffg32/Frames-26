using UnityEngine;
using UnityEngine.InputSystem;

// The admin panel: shown during the game while admin mode is on (see AdminMode). F1 opens and
// closes it; it's used with the mouse, so the keyboard stays free to play.
// It can drop power-ups and enemies in front of the player, jump to any world, change points,
// coins and lives, clear the enemies on screen and pause the game.
public class AdminPanel : MonoBehaviour
{
    static readonly (string label, PowerUpKind kind)[] PowerUps =
    {
        ("Baya", PowerUpKind.Berry), ("Guindilla", PowerUpKind.Pepper), ("Estrella", PowerUpKind.Star),
    };

    static readonly (string label, EnemyKind kind)[] Enemies =
    {
        ("Slime", EnemyKind.Slime), ("Erizo", EnemyKind.Spiky), ("Murciélago", EnemyKind.Bat),
        ("Rana", EnemyKind.Frog), ("Cactus", EnemyKind.Cactus), ("Fantasma", EnemyKind.Ghost),
    };

    bool open;
    Vector2 scroll;

    // Called when the admin logs in, so the panel is there right away.
    public void Show() => open = true;

    void Update()
    {
        var kb = Keyboard.current;
        if (AdminMode.Active && kb != null && kb.f1Key.wasPressedThisFrame) open = !open;
    }

    void OnGUI()
    {
        var game = Game.Instance;
        if (!AdminMode.Active || game == null || game.InMenu) return;

        var baseStyle = TextDrawing.BaseStyle();
        int size = Mathf.Max(14, baseStyle.fontSize * 11 / 20);
        if (!open)
        {
            var hint = new GUIStyle(baseStyle) { alignment = TextAnchor.LowerRight, fontSize = size };
            TextDrawing.Shadowed(new Rect(0, 0, Screen.width - 20, Screen.height - 34), "MODO ADMIN · F1: abrir panel", hint, TextDrawing.Gold);
            return;
        }

        var title = new GUIStyle(baseStyle) { fontSize = size + 4, alignment = TextAnchor.MiddleCenter };
        var label = new GUIStyle(baseStyle) { fontSize = size, alignment = TextAnchor.MiddleLeft };
        var button = new GUIStyle(GUI.skin.button) { fontSize = size, fontStyle = FontStyle.Bold };
        float rowHeight = size * 1.7f;

        float width = Mathf.Clamp(Screen.width * 0.28f, 340f, 560f);
        var area = new Rect(Screen.width - width - 16, baseStyle.fontSize * 2.2f, width, Screen.height - baseStyle.fontSize * 2.2f - 16);
        GUI.color = new Color(0.05f, 0.04f, 0.1f, 0.93f);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(area.x + 12, area.y + 8, area.width - 24, area.height - 16));
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("PANEL DE ADMINISTRADOR", title, GUILayout.Height(rowHeight));

        Section("Sacar power-up (delante del jugador)", label);
        GUILayout.BeginHorizontal();
        foreach (var (text, kind) in PowerUps)
            if (GUILayout.Button(text, button, GUILayout.Height(rowHeight))) game.AdminSpawnPowerUp(kind);
        GUILayout.EndHorizontal();

        Section("Sacar enemigo (delante del jugador)", label);
        for (int row = 0; row < Enemies.Length; row += 3)
        {
            GUILayout.BeginHorizontal();
            for (int i = row; i < row + 3 && i < Enemies.Length; i++)
                if (GUILayout.Button(Enemies[i].label, button, GUILayout.Height(rowHeight))) game.AdminSpawnEnemy(Enemies[i].kind);
            GUILayout.EndHorizontal();
        }
        if (GUILayout.Button("Eliminar todos los enemigos", button, GUILayout.Height(rowHeight))) game.AdminDefeatEnemies();

        Section($"Mundo (ahora: {game.CurrentWorld})", label);
        for (int row = 0; row < Worlds.All.Length; row += 2)
        {
            GUILayout.BeginHorizontal();
            for (int i = row; i < row + 2 && i < Worlds.All.Length; i++)
                if (GUILayout.Button($"{i + 1}. {Worlds.All[i].Name}", button, GUILayout.Height(rowHeight))) game.AdminGoToWorld(i + 1);
            GUILayout.EndHorizontal();
        }

        Section($"Puntos: {game.Score}", label);
        GUILayout.BeginHorizontal();
        foreach (int points in new[] { -1000, -100, 100, 1000 })
            if (GUILayout.Button(points > 0 ? $"+{points}" : points.ToString(), button, GUILayout.Height(rowHeight))) game.AdminChangeScore(points);
        GUILayout.EndHorizontal();

        Section($"Monedas: {game.Coins}      Vidas: {game.Lives}", label);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-10 monedas", button, GUILayout.Height(rowHeight))) game.AdminChangeCoins(-10);
        if (GUILayout.Button("+10 monedas", button, GUILayout.Height(rowHeight))) game.AdminChangeCoins(10);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-1 vida", button, GUILayout.Height(rowHeight))) game.AdminChangeLives(-1);
        if (GUILayout.Button("+1 vida", button, GUILayout.Height(rowHeight))) game.AdminChangeLives(1);
        GUILayout.EndHorizontal();

        Section("Partida", label);
        GUILayout.BeginHorizontal();
        bool paused = Time.timeScale == 0f;
        if (GUILayout.Button(paused ? "Reanudar" : "Pausar", button, GUILayout.Height(rowHeight))) Time.timeScale = paused ? 1f : 0f;
        if (GUILayout.Button("Cerrar panel (F1)", button, GUILayout.Height(rowHeight))) open = false;
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Salir del modo administrador", button, GUILayout.Height(rowHeight)))
        {
            Time.timeScale = 1f;
            open = false;
            AdminMode.Exit();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    static void Section(string text, GUIStyle style)
    {
        GUILayout.Space(style.fontSize * 0.3f);
        GUILayout.Label(text, style);
    }
}
