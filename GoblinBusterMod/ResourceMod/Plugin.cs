using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace ResourceMod
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static new ManualLogSource Logger;

        private bool _showMenu = false;
        private Rect _windowRect = new Rect(20, 20, 320, 380);
        private string _amountInput = "100";
        private int _selectedResource = 0;

        private bool _showResourceDropdown = false;
        private bool _showAmountDropdown = false;
        private Vector2 _resourceScrollPos;
        private Vector2 _amountScrollPos;
        private Rect _resourceButtonRect;
        private Rect _amountButtonRect;
        private Rect _resourceDropdownRect;
        private Rect _amountDropdownRect;

        private readonly string[] _resourceNames = {
            "Wood",
            "Iron",
            "Crystals (Amethysts)",
            "Mana",
            "Soul Shards",
            "Ectoplasm",
            "Raw Runes",
            "Gold (In-Level)"
        };

        private readonly string[] _quickAmounts = {
            "100",
            "500",
            "1,000",
            "5,000",
            "10,000",
            "50,000",
            "100,000",
            "500,000",
            "1,000,000"
        };

        private readonly int[] _quickAmountValues = {
            100, 500, 1000, 5000, 10000, 50000, 100000, 500000, 1000000
        };

        private const int MAX_RESOURCE_VALUE = 2000000000;

        private const float MIN_WIDTH = 280f;
        private const float MIN_HEIGHT = 320f;

        private bool _isResizing = false;

        private void Awake()
        {
            Logger = base.Logger;
            Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_GUID} is loaded!");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F5))
            {
                _showMenu = !_showMenu;
                if (!_showMenu)
                {
                    _showResourceDropdown = false;
                    _showAmountDropdown = false;
                }
                Logger.LogInfo($"Resource menu toggled: {_showMenu}");
            }
        }

        private void OnGUI()
        {
            if (!_showMenu) return;

            GUI.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.95f);
            _windowRect = GUI.Window(12345, _windowRect, DrawWindow, "Resource Mod Menu");

            _windowRect.width = Mathf.Max(_windowRect.width, MIN_WIDTH);
            _windowRect.height = Mathf.Max(_windowRect.height, MIN_HEIGHT);
        }

        private void DrawWindow(int windowId)
        {
            if (GUI.Button(new Rect(_windowRect.width - 25, 3, 20, 18), "X"))
            {
                _showMenu = false;
                _showResourceDropdown = false;
                _showAmountDropdown = false;
            }

            GUILayout.Space(10);

            GUILayout.Label("=== Give Resources ===");

            GUILayout.Label("Select Resource:");
            if (GUILayout.Button(_resourceNames[_selectedResource], GUILayout.Height(25)))
            {
                _showResourceDropdown = !_showResourceDropdown;
                _showAmountDropdown = false;
            }
            if (Event.current.type == EventType.Repaint)
            {
                _resourceButtonRect = GUILayoutUtility.GetLastRect();
            }

            GUILayout.Space(10);

            GUILayout.Label("Amount to Give:");
            GUILayout.BeginHorizontal();
            _amountInput = GUILayout.TextField(_amountInput, 12, GUILayout.Width(_windowRect.width - 80));
            if (GUILayout.Button("Presets", GUILayout.Width(55)))
            {
                _showAmountDropdown = !_showAmountDropdown;
                _showResourceDropdown = false;
            }
            if (Event.current.type == EventType.Repaint)
            {
                _amountButtonRect = GUILayoutUtility.GetLastRect();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);

            if (GUILayout.Button("Give Resources", GUILayout.Height(35)))
            {
                GiveResources();
            }

            GUILayout.Space(10);

            GUILayout.Label("--- Current Resources ---");
            if (AccountManager.Instance != null)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"Wood: {AccountManager.Instance.Wood:N0}");
                GUILayout.Label($"Iron: {AccountManager.Instance.Iron:N0}");
                GUILayout.Label($"Crystals: {AccountManager.Instance.Crystals:N0}");
                GUILayout.Label($"Mana: {AccountManager.Instance.Mana:N0}");
                GUILayout.Label($"Soul Shards: {AccountManager.Instance.SoulShards:N0}");
                GUILayout.Label($"Ectoplasm: {AccountManager.Instance.Ectoplasm:N0}");
                GUILayout.Label($"Raw Runes: {AccountManager.Instance.RawRunes:N0}");

                var levelManager = FindObjectOfType<LevelManager>();
                if (levelManager != null)
                {
                    GUILayout.Label($"Gold (In-Level): {levelManager.PlayerGold:N0}");
                }
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.Label("AccountManager not found - not in game?");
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

            DrawDropdownOverlays();
        }

        private void DrawDropdownOverlays()
        {
            if (_showResourceDropdown)
            {
                float dropdownHeight = 140f;
                _resourceDropdownRect = new Rect(
                    _resourceButtonRect.x,
                    _resourceButtonRect.y + _resourceButtonRect.height,
                    _resourceButtonRect.width,
                    dropdownHeight
                );

                GUI.Box(_resourceDropdownRect, "");

                GUILayout.BeginArea(_resourceDropdownRect);
                _resourceScrollPos = GUILayout.BeginScrollView(_resourceScrollPos);
                for (int i = 0; i < _resourceNames.Length; i++)
                {
                    if (GUILayout.Button(_resourceNames[i]))
                    {
                        _selectedResource = i;
                        _showResourceDropdown = false;
                    }
                }
                GUILayout.EndScrollView();
                GUILayout.EndArea();

                if (Event.current.type == EventType.MouseDown)
                {
                    if (!_resourceDropdownRect.Contains(Event.current.mousePosition) &&
                        !_resourceButtonRect.Contains(Event.current.mousePosition))
                    {
                        _showResourceDropdown = false;
                        Event.current.Use();
                    }
                }
            }

            if (_showAmountDropdown)
            {
                float dropdownHeight = 120f;
                _amountDropdownRect = new Rect(
                    _amountButtonRect.x,
                    _amountButtonRect.y + _amountButtonRect.height,
                    _amountButtonRect.width + 30,
                    dropdownHeight
                );

                GUI.Box(_amountDropdownRect, "");

                GUILayout.BeginArea(_amountDropdownRect);
                _amountScrollPos = GUILayout.BeginScrollView(_amountScrollPos);
                for (int i = 0; i < _quickAmounts.Length; i++)
                {
                    if (GUILayout.Button(_quickAmounts[i]))
                    {
                        _amountInput = _quickAmountValues[i].ToString();
                        _showAmountDropdown = false;
                    }
                }
                GUILayout.EndScrollView();
                GUILayout.EndArea();

                if (Event.current.type == EventType.MouseDown)
                {
                    if (!_amountDropdownRect.Contains(Event.current.mousePosition) &&
                        !_amountButtonRect.Contains(Event.current.mousePosition))
                    {
                        _showAmountDropdown = false;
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

        private void GiveResources()
        {
            _showResourceDropdown = false;
            _showAmountDropdown = false;

            if (!int.TryParse(_amountInput.Replace(",", ""), out int amount))
            {
                Logger.LogWarning("Invalid amount entered - must be a number");
                return;
            }

            if (amount < 0)
            {
                Logger.LogWarning("Amount cannot be negative");
                return;
            }

            if (amount == 0)
            {
                Logger.LogWarning("Amount must be greater than 0");
                return;
            }

            if (AccountManager.Instance == null)
            {
                Logger.LogWarning("AccountManager not available - are you in a game?");
                return;
            }

            switch (_selectedResource)
            {
                case 0:
                    AccountManager.Instance.Wood = SafeAdd(AccountManager.Instance.Wood, amount, "Wood");
                    break;
                case 1:
                    AccountManager.Instance.Iron = SafeAdd(AccountManager.Instance.Iron, amount, "Iron");
                    break;
                case 2:
                    AccountManager.Instance.Crystals = SafeAdd(AccountManager.Instance.Crystals, amount, "Crystals");
                    break;
                case 3:
                    AccountManager.Instance.Mana = SafeAdd(AccountManager.Instance.Mana, amount, "Mana");
                    break;
                case 4:
                    AccountManager.Instance.SoulShards = SafeAdd(AccountManager.Instance.SoulShards, amount, "Soul Shards");
                    break;
                case 5:
                    AccountManager.Instance.Ectoplasm = SafeAdd(AccountManager.Instance.Ectoplasm, amount, "Ectoplasm");
                    break;
                case 6:
                    AccountManager.Instance.RawRunes = SafeAdd(AccountManager.Instance.RawRunes, amount, "Raw Runes");
                    break;
                case 7:
                    var levelManager = FindObjectOfType<LevelManager>();
                    if (levelManager != null)
                    {
                        levelManager.PlayerGold = SafeAdd(levelManager.PlayerGold, amount, "Gold");
                    }
                    else
                    {
                        Logger.LogWarning("LevelManager not found - you need to be in a level to give gold");
                    }
                    break;
            }

            AccountManager.Instance.SaveResources();

            if (AccountManager.Instance.UpgradeManager != null &&
                AccountManager.Instance.UpgradeManager.isActiveAndEnabled)
            {
                AccountManager.Instance.UpgradeManager.WoodAmount = AccountManager.Instance.Wood;
                AccountManager.Instance.UpgradeManager.IronAmount = AccountManager.Instance.Iron;
                AccountManager.Instance.UpgradeManager.CrystalsAmount = AccountManager.Instance.Crystals;
                AccountManager.Instance.UpgradeManager.ManaAmount = AccountManager.Instance.Mana;
                AccountManager.Instance.UpgradeManager.SoulShardsAmount = AccountManager.Instance.SoulShards;
                AccountManager.Instance.UpgradeManager.EctoplasmAmount = AccountManager.Instance.Ectoplasm;
                AccountManager.Instance.UpgradeManager.RawRunesAmount = AccountManager.Instance.RawRunes;
                AccountManager.Instance.UpgradeManager.UpdateResourcesViews();
            }

            Logger.LogInfo($"Gave {amount} {_resourceNames[_selectedResource]}");
        }

        private int SafeAdd(int current, int toAdd, string resourceName)
        {
            if (current > MAX_RESOURCE_VALUE - toAdd)
            {
                Logger.LogWarning($"Capping {resourceName} at {MAX_RESOURCE_VALUE} to prevent overflow");
                return MAX_RESOURCE_VALUE;
            }

            long result = (long)current + toAdd;
            if (result > int.MaxValue)
            {
                Logger.LogWarning($"Capping {resourceName} at {MAX_RESOURCE_VALUE} to prevent overflow");
                return MAX_RESOURCE_VALUE;
            }

            return current + toAdd;
        }
    }
}
