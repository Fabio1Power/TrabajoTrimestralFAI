using UnityEngine;
using UnityEngine.UI;

namespace TurboCrash
{
    /// <summary>Pantalla de título y de resultados (según "mode"). UI construida por código.</summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class MenuController : MonoBehaviour
    {
        public enum Mode { Title, Results }
        public Mode mode = Mode.Title;
        public string playScene = "01_Nivel_SectorRed";
        public string menuScene = "00_MenuPrincipal";

        PlayerInputReader _input;
        Text _blink;

        void Start()
        {
            _input = GetComponent<PlayerInputReader>();
            Cursor.visible = true;
            Time.timeScale = 1f;
            var canvas = UiFactory.CreateCanvas("Menu_Canvas", transform);
            UiFactory.EnsureEventSystem();
            var root = canvas.transform;
            UiFactory.Stretch("Fondo", root, new Color(0.02f, 0.01f, 0.08f, 0.55f));
            var c = new Vector2(0.5f, 0.5f);

            if (mode == Mode.Title)
            {
                UiFactory.Label("Title", root, "TURBO CRASH", 150, TextAnchor.MiddleCenter, UiFactory.Cyan, new Vector2(0.5f, 0.78f), c, Vector2.zero, new Vector2(1800, 180));
                UiFactory.Label("Sub", root, "O V E R D R I V E", 64, TextAnchor.MiddleCenter, new Color32(0xFF, 0x1E, 0x42, 0xFF), new Vector2(0.5f, 0.66f), c, Vector2.zero, new Vector2(1800, 90));
                string controls =
                    "<b>CONTROLES</b>\n" +
                    "Mover ............ WASD / Flechas / Ratón / Stick izq.\n" +
                    "Disparar ........ Clic izq. / J / RT / X\n" +
                    "Turbo ............ Shift izq. / K / RB / Y\n" +
                    "Frenar ........... Ctrl izq. / L / LB / LT\n" +
                    "Tonel (esquiva) . Espacio / Clic der. / A / B\n" +
                    "Pausa ............ Esc / P / Start";
                UiFactory.Label("Controls", root, controls, 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.38f), c, Vector2.zero, new Vector2(1400, 320));
                _blink = UiFactory.Label("Press", root, "PULSA ENTER / A PARA DESPEGAR", 40, TextAnchor.MiddleCenter, UiFactory.Cyan, new Vector2(0.5f, 0.12f), c, Vector2.zero, new Vector2(1400, 60));
            }
            else
            {
                bool win = GameSession.LastWasVictory;
                UiFactory.Label("Title", root, win ? "¡SECTOR SUPERADO!" : "MISIÓN FALLIDA", 110, TextAnchor.MiddleCenter, win ? UiFactory.Cyan : UiFactory.Alarm, new Vector2(0.5f, 0.8f), c, Vector2.zero, new Vector2(1800, 140));
                UiFactory.Label("Level", root, GameSession.LastLevelName, 34, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.69f), c, Vector2.zero, new Vector2(1800, 50));
                string stats =
                    $"Puntuación ............ {GameSession.LastScore:000000}\n" +
                    $"Monedas Rainbow ..... {GameSession.LastCoins} / {GameSession.LastCoinsTotal}\n" +
                    $"Enemigos destruidos . {GameSession.LastKills}\n" +
                    $"Esquivas perfectas .. {GameSession.PerfectDodges}\n" +
                    $"Daño recibido ......... {GameSession.LastDamageTaken}\n" +
                    $"Tiempo .................. {GameSession.LastTime:0.0} s";
                UiFactory.Label("Stats", root, stats, 38, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.43f), c, Vector2.zero, new Vector2(1400, 360));
                _blink = UiFactory.Label("Press", root, "ENTER / A: jugar otra vez     ESC: menú", 36, TextAnchor.MiddleCenter, UiFactory.Cyan, new Vector2(0.5f, 0.12f), c, Vector2.zero, new Vector2(1400, 60));
            }
        }

        void Update()
        {
            if (_blink != null) _blink.enabled = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f) < 0.7f;
            if (_input == null) return;
            if (_input.ConfirmPressed || _input.FireHeld && mode == Mode.Title && Time.timeSinceLevelLoad > 0.5f)
                GameManager.LoadScene(playScene);
            else if (_input.PausePressed && mode == Mode.Results)
                GameManager.LoadScene(menuScene);
        }
    }
}
