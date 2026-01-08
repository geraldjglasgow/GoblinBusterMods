using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace QoLMod
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static new ManualLogSource Logger;
        private Harmony _harmony;

        private bool _showMenu = false;
        private Rect _windowRect = new Rect(350, 20, 280, 200);

        public static bool InstantSpawnEnabled = false;
        public static bool AutoStartWaveEnabled = false;
        public static bool SpeedControlEnabled = false;
        private int _selectedSpeed = 0;
        private bool _showSpeedDropdown = false;
        private Rect _speedButtonRect;

        private readonly string[] _speedNames = { "1x (Normal)", "2x", "3x", "5x", "10x" };
        private readonly float[] _speedValues = { 1f, 2f, 3f, 5f, 10f };

        private Vector2 _speedScrollPos;
        private Rect _speedDropdownRect;

        private const float MIN_WIDTH = 250f;
        private const float MIN_HEIGHT = 180f;

        private bool _isResizing = false;

        private void Awake()
        {
            Logger = base.Logger;
            Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_GUID} is loaded!");

            _harmony = new Harmony(PluginInfo.PLUGIN_GUID);
            _harmony.PatchAll();
            Logger.LogInfo("Harmony patches applied!");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F6))
            {
                _showMenu = !_showMenu;
                if (!_showMenu)
                {
                    _showSpeedDropdown = false;
                }
                Logger.LogInfo($"QoL menu toggled: {_showMenu}");
            }
        }

        private void OnGUI()
        {
            if (!_showMenu) return;

            GUI.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.95f);
            _windowRect = GUI.Window(12346, _windowRect, DrawWindow, "QoL Mod Menu");

            _windowRect.width = Mathf.Max(_windowRect.width, MIN_WIDTH);
            _windowRect.height = Mathf.Max(_windowRect.height, MIN_HEIGHT);
        }

        private void DrawWindow(int windowId)
        {
            if (GUI.Button(new Rect(_windowRect.width - 25, 3, 20, 18), "X"))
            {
                _showMenu = false;
                _showSpeedDropdown = false;
            }

            GUILayout.Space(10);

            GUILayout.Label("=== Quality of Life ===");

            InstantSpawnEnabled = GUILayout.Toggle(InstantSpawnEnabled, " Instant Enemy Spawn (all at once)");

            AutoStartWaveEnabled = GUILayout.Toggle(AutoStartWaveEnabled, " Auto-Start Next Wave");

            GUILayout.Space(5);
            bool wasSpeedEnabled = SpeedControlEnabled;
            SpeedControlEnabled = GUILayout.Toggle(SpeedControlEnabled, " Game Speed Control");

            if (wasSpeedEnabled && !SpeedControlEnabled)
            {
                Time.timeScale = 1f;
                _selectedSpeed = 0;
            }

            if (SpeedControlEnabled)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Speed:", GUILayout.Width(45));
                if (GUILayout.Button(_speedNames[_selectedSpeed], GUILayout.Height(22)))
                {
                    _showSpeedDropdown = !_showSpeedDropdown;
                }
                if (Event.current.type == EventType.Repaint)
                {
                    _speedButtonRect = GUILayoutUtility.GetLastRect();
                }
                GUILayout.EndHorizontal();

                var levelManager = FindObjectOfType<LevelManager>();
                if (levelManager != null && !levelManager.IsGameOver && IsWaveActive(levelManager))
                {
                    Time.timeScale = _speedValues[_selectedSpeed];
                }
                else
                {
                    Time.timeScale = 1f;
                }
            }

            GUILayout.FlexibleSpace();

            GUILayout.Label("Drag edges to resize", GUI.skin.label);

            GUI.DragWindow(new Rect(0, 0, _windowRect.width - 30, 20));

            var resizeRect = new Rect(_windowRect.width - 20, _windowRect.height - 20, 20, 20);
            GUI.Box(resizeRect, "//");

            if (Event.current.type == EventType.MouseDown && resizeRect.Contains(Event.current.mousePosition))
            {
                _isResizing = true;
            }

            DrawDropdownOverlay();
        }

        private void DrawDropdownOverlay()
        {
            if (_showSpeedDropdown)
            {
                float dropdownHeight = 110f;
                _speedDropdownRect = new Rect(
                    _speedButtonRect.x,
                    _speedButtonRect.y + _speedButtonRect.height,
                    _speedButtonRect.width,
                    dropdownHeight
                );

                GUI.Box(_speedDropdownRect, "");

                GUILayout.BeginArea(_speedDropdownRect);
                _speedScrollPos = GUILayout.BeginScrollView(_speedScrollPos);
                for (int i = 0; i < _speedNames.Length; i++)
                {
                    if (GUILayout.Button(_speedNames[i]))
                    {
                        _selectedSpeed = i;
                        _showSpeedDropdown = false;
                    }
                }
                GUILayout.EndScrollView();
                GUILayout.EndArea();

                if (Event.current.type == EventType.MouseDown)
                {
                    if (!_speedDropdownRect.Contains(Event.current.mousePosition) &&
                        !_speedButtonRect.Contains(Event.current.mousePosition))
                    {
                        _showSpeedDropdown = false;
                        Event.current.Use();
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (_isResizing)
            {
                if (Input.GetMouseButton(0))
                {
                    var currentMousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                    var windowPos = new Vector2(_windowRect.x, _windowRect.y);

                    _windowRect.width = Mathf.Max(MIN_WIDTH, currentMousePos.x - windowPos.x + 10);
                    _windowRect.height = Mathf.Max(MIN_HEIGHT, currentMousePos.y - windowPos.y + 10);
                }
                else
                {
                    _isResizing = false;
                }
            }
        }

        private bool IsWaveActive(LevelManager levelManager)
        {
            var isSpawningField = AccessTools.Field(typeof(LevelManager), "isSpawning");
            var aliveEnemiesField = AccessTools.Field(typeof(LevelManager), "aliveEnemies");

            bool isSpawning = (bool)isSpawningField.GetValue(levelManager);
            int aliveEnemies = (int)aliveEnemiesField.GetValue(levelManager);

            return isSpawning || aliveEnemies > 0;
        }
    }

    [HarmonyPatch(typeof(WaitForSeconds))]
    [HarmonyPatch(MethodType.Constructor)]
    [HarmonyPatch(new System.Type[] { typeof(float) })]
    public static class WaitForSecondsPatch
    {
        [HarmonyPrefix]
        public static void Prefix(ref float seconds)
        {
            if (Plugin.InstantSpawnEnabled && seconds > 0f && seconds <= 2f)
            {
                seconds = 0.001f;
            }
        }
    }

    [HarmonyPatch(typeof(LevelManager), "EnemyKilled")]
    public static class AutoStartWavePatch
    {
        [HarmonyPostfix]
        public static void Postfix(LevelManager __instance)
        {
            if (!Plugin.AutoStartWaveEnabled)
            {
                return;
            }

            var aliveEnemiesField = AccessTools.Field(typeof(LevelManager), "aliveEnemies");
            int aliveEnemies = (int)aliveEnemiesField.GetValue(__instance);

            if (aliveEnemies <= 0 && !__instance.IsGameOver)
            {
                __instance.StartCoroutine(DelayedStartWave(__instance));
            }
        }

        private static System.Collections.IEnumerator DelayedStartWave(LevelManager levelManager)
        {
            yield return new WaitForSeconds(0.5f);

            if (!levelManager.IsGameOver && Plugin.AutoStartWaveEnabled)
            {
                levelManager.StartNextWave();
            }
        }
    }

    [HarmonyPatch(typeof(LevelManager), "EnemyBlewUp")]
    public static class AutoStartWaveOnExplosionPatch
    {
        [HarmonyPostfix]
        public static void Postfix(LevelManager __instance)
        {
            if (!Plugin.AutoStartWaveEnabled)
            {
                return;
            }

            var aliveEnemiesField = AccessTools.Field(typeof(LevelManager), "aliveEnemies");
            int aliveEnemies = (int)aliveEnemiesField.GetValue(__instance);

            if (aliveEnemies <= 0 && !__instance.IsGameOver)
            {
                __instance.StartCoroutine(DelayedStartWave(__instance));
            }
        }

        private static System.Collections.IEnumerator DelayedStartWave(LevelManager levelManager)
        {
            yield return new WaitForSeconds(0.5f);

            if (!levelManager.IsGameOver && Plugin.AutoStartWaveEnabled)
            {
                levelManager.StartNextWave();
            }
        }
    }
}
