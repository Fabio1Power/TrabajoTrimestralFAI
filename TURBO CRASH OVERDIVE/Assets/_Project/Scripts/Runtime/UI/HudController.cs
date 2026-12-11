using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TurboCrash
{
    /// <summary>
    /// HUD del nivel, construido por código: puntuación, monedas, vida/escudo, turbo, velocidad,
    /// enfriamiento del tonel, progreso, mensajes, mira, pausa, Game Over y panel de depuración
    /// (F1) con los valores de Game Feel en tiempo real.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        public PlayerShipController player;

        Text _score, _coins, _speed, _message, _bigCenter, _debug, _hint, _rapid;
        RectTransform _boostFill, _dashFill, _progressFill, _progressShip, _crosshair;
        Image _boostFillImg;
        readonly List<Image> _hpPips = new List<Image>();
        readonly List<Image> _shieldPips = new List<Image>();
        GameObject _pausePanel, _gameOverPanel, _debugPanel;
        float _messageTimer;
        bool _showDebug;
        float _boostWidth, _dashWidth, _progressWidth;
        Image _damageFlash;
        float _damageFlashT;

        void Start()
        {
            Build();
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnMessage += ShowMessage;
                gm.OnStateChanged += OnState;
            }
            if (player != null && player.health != null)
                player.health.OnDamaged += _ => _damageFlashT = 0.35f;
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) { gm.OnMessage -= ShowMessage; gm.OnStateChanged -= OnState; }
        }

        void Build()
        {
            var canvas = UiFactory.CreateCanvas("HUD_Canvas", transform, 10);
            var root = canvas.transform;
            UiFactory.EnsureEventSystem();

            _damageFlash = UiFactory.Stretch("DamageFlash", root, new Color(1f, 0.12f, 0.26f, 0f));

            // --- Arriba izquierda: puntuación y monedas ---
            var tl = new Vector2(0f, 1f);
            _score = UiFactory.Label("Score", root, "0", 46, TextAnchor.UpperLeft, Color.white, tl, tl, new Vector2(40, -30), new Vector2(500, 60));
            _coins = UiFactory.Label("Coins", root, "", 30, TextAnchor.UpperLeft, UiFactory.Cyan, tl, tl, new Vector2(42, -88), new Vector2(500, 40));
            _rapid = UiFactory.Label("Rapid", root, "", 26, TextAnchor.UpperLeft, UiFactory.Orange, tl, tl, new Vector2(42, -126), new Vector2(500, 40));

            // --- Arriba derecha: progreso del nivel ---
            var tr = new Vector2(1f, 1f);
            UiFactory.Label("ProgressLabel", root, "SECTOR 51", 22, TextAnchor.UpperRight, UiFactory.Cyan, tr, tr, new Vector2(-40, -30), new Vector2(400, 30));
            _progressWidth = 420f;
            _progressFill = UiFactory.Bar("Progress", root, new Color(0f, 0f, 0f, 0.5f), new Color(0f, 0.94f, 1f, 0.35f), tr, tr, new Vector2(-40, -64), new Vector2(_progressWidth, 16));
            _progressShip = UiFactory.Panel("ProgressShip", _progressFill.parent, UiFactory.Cyan, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 26)).rectTransform;

            // --- Abajo izquierda: vida y escudo ---
            var bl = new Vector2(0f, 0f);
            UiFactory.Label("HPLabel", root, "CASCO", 22, TextAnchor.LowerLeft, Color.white, bl, bl, new Vector2(40, 96), new Vector2(200, 30));
            int maxHp = player != null ? player.tuning.maxHealth : 5;
            for (int i = 0; i < maxHp; i++)
                _hpPips.Add(UiFactory.Panel("HP" + i, root, UiFactory.Cyan, bl, bl, new Vector2(40 + i * 46, 50), new Vector2(38, 38)));
            for (int i = 0; i < 3; i++)
            {
                var p = UiFactory.Panel("Shield" + i, root, UiFactory.Magenta, bl, bl, new Vector2(40 + i * 30, 132), new Vector2(24, 14));
                _shieldPips.Add(p);
            }

            // --- Abajo derecha: velocidad, turbo, tonel ---
            var br = new Vector2(1f, 0f);
            _speed = UiFactory.Label("Speed", root, "0 km/h", 44, TextAnchor.LowerRight, Color.white, br, br, new Vector2(-40, 120), new Vector2(400, 60));
            UiFactory.Label("BoostLabel", root, "TURBO", 20, TextAnchor.LowerRight, UiFactory.Cyan, br, br, new Vector2(-40, 92), new Vector2(200, 26));
            _boostWidth = 360f;
            _boostFill = UiFactory.Bar("Boost", root, new Color(0f, 0f, 0f, 0.55f), UiFactory.Cyan, br, br, new Vector2(-40, 66), new Vector2(_boostWidth, 22));
            _boostFillImg = _boostFill.GetComponent<Image>();
            UiFactory.Label("DashLabel", root, "TONEL", 20, TextAnchor.LowerRight, UiFactory.Orange, br, br, new Vector2(-40, 38), new Vector2(200, 26));
            _dashWidth = 200f;
            _dashFill = UiFactory.Bar("Dash", root, new Color(0f, 0f, 0f, 0.55f), UiFactory.Orange, br, br, new Vector2(-40, 18), new Vector2(_dashWidth, 14));

            // --- Centro: mensajes y mira ---
            var c = new Vector2(0.5f, 0.5f);
            _message = UiFactory.Label("Message", root, "", 48, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.72f), c, Vector2.zero, new Vector2(1600, 80));
            _bigCenter = UiFactory.Label("Countdown", root, "", 120, TextAnchor.MiddleCenter, UiFactory.Cyan, c, c, new Vector2(0, 60), new Vector2(800, 160));
            _crosshair = UiFactory.Rect("Crosshair", root, Vector2.zero, Vector2.zero, c, Vector2.zero, new Vector2(40, 40));
            UiFactory.Panel("H", _crosshair, new Color(0f, 0.94f, 1f, 0.8f), c, c, Vector2.zero, new Vector2(40, 3));
            UiFactory.Panel("V", _crosshair, new Color(0f, 0.94f, 1f, 0.8f), c, c, Vector2.zero, new Vector2(3, 40));

            _hint = UiFactory.Label("Hint", root, "F1: panel Game Feel   ·   ESC: pausa", 18, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.45f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(900, 24));

            // --- Paneles ---
            _pausePanel = BuildOverlay(root, "PausePanel", "PAUSA", "ESC / Start: continuar     R / Select: reiniciar");
            _gameOverPanel = BuildOverlay(root, "GameOverPanel", "NAVE DESTRUIDA", "R / Enter / A: reintentar");

            var dbg = UiFactory.Panel("DebugPanel", root, new Color(0.02f, 0.05f, 0.12f, 0.82f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20, 0), new Vector2(560, 560));
            _debugPanel = dbg.gameObject;
            _debug = UiFactory.Label("DebugText", dbg.transform, "", 19, TextAnchor.UpperLeft, Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16, -12), new Vector2(530, 540));
            _debugPanel.SetActive(false);

            OnState(GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing);
        }

        GameObject BuildOverlay(Transform root, string name, string title, string sub)
        {
            var bg = UiFactory.Stretch(name, root, new Color(0.08f, 0.01f, 0.2f, 0.72f));
            var c = new Vector2(0.5f, 0.5f);
            UiFactory.Label("Title", bg.transform, title, 96, TextAnchor.MiddleCenter, UiFactory.Cyan, c, c, new Vector2(0, 60), new Vector2(1400, 130));
            UiFactory.Label("Sub", bg.transform, sub, 32, TextAnchor.MiddleCenter, Color.white, c, c, new Vector2(0, -50), new Vector2(1400, 50));
            bg.gameObject.SetActive(false);
            return bg.gameObject;
        }

        void ShowMessage(string text, float seconds)
        {
            if (_message == null) return;
            _message.text = text;
            _messageTimer = seconds;
        }

        void OnState(GameState s)
        {
            if (_pausePanel == null) return;
            _pausePanel.SetActive(s == GameState.Paused);
            _gameOverPanel.SetActive(s == GameState.GameOver);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || player == null || _score == null) return;

            if (player.Input != null && player.Input.DebugTogglePressed)
            {
                _showDebug = !_showDebug;
                _debugPanel.SetActive(_showDebug);
            }

            _score.text = gm.Score.ToString("000000");
            _coins.text = $"MONEDAS RAINBOW  {gm.Coins}/{gm.CoinsInLevel}";
            var w = player.weapon;
            _rapid.text = w != null && w.RapidFireRemaining > 0f ? $"DISPARO RÁPIDO {w.RapidFireRemaining:0.0}s" : "";

            float kmh = player.rail != null ? player.rail.CurrentSpeed * 3.6f * 10f : 0f; // escala "arcade" x10
            _speed.text = $"{kmh:0} km/h";
            _speed.color = player.IsBoosting ? UiFactory.Cyan : player.IsBraking ? UiFactory.Orange : Color.white;

            SetFill(_boostFill, _boostWidth, player.BoostEnergy01);
            _boostFillImg.color = player.BoostEnergy01 < 0.2f ? UiFactory.Alarm : UiFactory.Cyan;
            SetFill(_dashFill, _dashWidth, 1f - player.DashCooldown01);
            SetFill(_progressFill, _progressWidth, gm.Progress01);
            _progressShip.anchoredPosition = new Vector2((_progressWidth - 6f) * gm.Progress01 + 3f, 0f);

            var h = player.health;
            if (h != null)
            {
                for (int i = 0; i < _hpPips.Count; i++)
                    _hpPips[i].color = i < h.Health ? (h.Health <= 1 ? UiFactory.Alarm : UiFactory.Cyan) : new Color(1f, 1f, 1f, 0.12f);
                for (int i = 0; i < _shieldPips.Count; i++) _shieldPips[i].enabled = i < h.Shield;
            }

            // Mensajes
            if (_messageTimer > 0f)
            {
                _messageTimer -= Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(_messageTimer / 0.3f);
                var col = _message.color; col.a = a; _message.color = col;
            }
            _bigCenter.text = gm.State == GameState.Intro ? Mathf.CeilToInt(Mathf.Max(0.01f, gm.IntroRemaining)).ToString() : "";

            // Flash de daño
            if (_damageFlashT > 0f) _damageFlashT -= Time.unscaledDeltaTime;
            _damageFlash.color = new Color(1f, 0.12f, 0.26f, Mathf.Clamp01(_damageFlashT) * 0.6f);

            UpdateCrosshair();
            if (_showDebug) _debug.text = BuildDebug(gm);
            Cursor.visible = gm.State != GameState.Playing;
        }

        void UpdateCrosshair()
        {
            var cam = player.viewCamera != null ? player.viewCamera : Camera.main;
            if (cam == null) return;
            Vector3 aim = player.transform.position + Vector3.forward * 45f;
            Vector3 sp = cam.WorldToScreenPoint(aim);
            var canvasRt = (RectTransform)_crosshair.parent;
            float scale = canvasRt.lossyScale.x <= 0f ? 1f : canvasRt.lossyScale.x;
            _crosshair.anchoredPosition = new Vector2(sp.x, sp.y) / scale;
            _crosshair.gameObject.SetActive(sp.z > 0f && GameManager.Instance.IsPlaying);
        }

        static void SetFill(RectTransform fill, float width, float v)
        {
            fill.sizeDelta = new Vector2((width - 6f) * Mathf.Clamp01(v), fill.sizeDelta.y);
        }

        string BuildDebug(GameManager gm)
        {
            var t = player.tuning;
            var sb = new StringBuilder();
            sb.AppendLine("<b>GAME FEEL · DEPURACIÓN (F1)</b>");
            sb.AppendLine($"Dispositivo: {player.Input.ActiveDevice}  {(player.Input.MouseSteering ? "(ratón)" : "")}");
            sb.AppendLine($"Input (curva): ({player.ShapedInput.x:0.00}, {player.ShapedInput.y:0.00})");
            sb.AppendLine($"Pos local: ({player.LocalPosition.x:0.0}, {player.LocalPosition.y:0.0})  límites ±{t.boundsHalfWidth}/±{t.boundsHalfHeight}");
            sb.AppendLine($"Velocidad XY: ({player.Velocity.x:0.0}, {player.Velocity.y:0.0}) m/s  máx {t.maxStrafeSpeed}/{t.maxVerticalSpeed}");
            sb.AppendLine($"Acel/Decel: {t.acceleration}/{t.deceleration} m/s²  giro x{t.turnaroundMultiplier}");
            sb.AppendLine($"Avance: {(player.rail ? player.rail.CurrentSpeed : 0f):0.0} m/s → {(player.rail ? player.rail.TargetSpeed : 0f):0}");
            sb.AppendLine($"Turbo: {player.BoostEnergy:0}/{t.boostEnergyMax}  {(player.IsBoosting ? "ACTIVO" : player.IsBraking ? "FRENO" : "crucero")}");
            sb.AppendLine($"Tonel: {(player.IsDashing ? "EN CURSO" : "-")}  cooldown {player.DashCooldown01 * 100f:0}%");
            sb.AppendLine($"Input buffer tonel: {player.DashBufferRemaining * 1000f:0} ms (máx {t.dashInputBuffer * 1000f:0})");
            var h = player.health;
            if (h != null)
            {
                sb.AppendLine($"Gracia de esquiva: {(h.HasPendingHit ? "¡IMPACTO PENDIENTE!" : "-")} ({t.dodgeGraceWindow * 1000f:0} ms)");
                sb.AppendLine($"Invulnerable: {Mathf.Max(0f, h.InvulnerableRemaining):0.00}s  Vida {h.Health}/{t.maxHealth}  Escudo {h.Shield}");
            }
            sb.AppendLine($"Banking máx: roll {t.maxBankAngle}° pitch {t.maxPitchAngle}° yaw {t.maxYawAngle}°  suav. {t.rotationSmoothTime}s");
            sb.AppendLine($"timeScale: {Time.timeScale:0.00}  (hit-stop {t.hitStopOnDamage * 1000f:0} ms)");
            sb.AppendLine($"Esquivas perfectas: {gm.PerfectDodges}  Bajas: {gm.Kills}");
            sb.AppendLine($"Tiempo: {gm.ElapsedTime:0.0}s  Progreso {gm.Progress01 * 100f:0}%");
            return sb.ToString();
        }
    }
}
