using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurboCrash
{
    public enum GameState { Intro, Playing, Paused, GameOver, Victory }

    /// <summary>
    /// Estado de la partida del nivel: puntuación, pausa, Game Over, victoria y cambio de nivel.
    /// También centraliza el "hit-stop" (congelado breve al recibir/causar impacto).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Nivel")]
        public string levelDisplayName = "SECTOR 51 - AUTOPISTA RED OVERDRIVE";
        [Tooltip("Escena que se carga al cruzar el Aro de Meta (trigger de cambio de nivel).")]
        public string nextSceneName = "02_Resultados";
        public float levelLength = 2600f;
        [Tooltip("Segundos de cuenta atrás antes de tomar el control.")]
        public float introDuration = 2.5f;

        [Header("Referencias")]
        public PlayerShipController player;
        public RailMover rail;

        public GameState State { get; private set; } = GameState.Intro;
        public bool IsPlaying => State == GameState.Playing;
        public int Score { get; private set; }
        public int Coins { get; private set; }
        public int CoinsInLevel { get; private set; }
        public int Kills { get; private set; }
        public int PerfectDodges { get; private set; }
        public int DamageTaken { get; set; }
        public float ElapsedTime { get; private set; }
        public float IntroRemaining { get; private set; }

        public event Action<string, float> OnMessage;
        public event Action<GameState> OnStateChanged;
        public event Action<int> OnScoreChanged;

        Coroutine _hitStop;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 1f / 60f;
            GameLayers.ApplyCollisionMatrix();
            IntroRemaining = introDuration;
            CoinsInLevel = FindCoinCount();
        }

        static int FindCoinCount()
        {
            int n = 0;
            foreach (var p in Resources.FindObjectsOfTypeAll<Pickup>())
                if (p.gameObject.scene.IsValid() && p.type == PickupType.Coin) n++;
            return n;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        IEnumerator Start()
        {
            SetState(GameState.Intro);
            yield return null; // deja que el HUD se suscriba a los eventos
            ShowMessage(levelDisplayName, introDuration);
        }

        void Update()
        {
            var input = player != null ? player.Input : null;

            if (State == GameState.Intro)
            {
                IntroRemaining -= Time.unscaledDeltaTime;
                if (IntroRemaining <= 0f)
                {
                    SetState(GameState.Playing);
                    ShowMessage("¡ADELANTE!", 1.2f);
                }
                return;
            }

            if (State == GameState.Playing) ElapsedTime += Time.deltaTime;

            if (input == null) return;

            if (input.PausePressed && (State == GameState.Playing || State == GameState.Paused))
                TogglePause();

            if (input.RestartPressed && State != GameState.Playing)
                RestartLevel();

            if (State == GameState.GameOver && input.ConfirmPressed)
                RestartLevel();
        }

        public void TogglePause()
        {
            if (State == GameState.Paused)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
            else if (State == GameState.Playing)
            {
                if (_hitStop != null) { StopCoroutine(_hitStop); _hitStop = null; }
                Time.timeScale = 0f;
                SetState(GameState.Paused);
            }
        }

        void SetState(GameState s)
        {
            State = s;
            OnStateChanged?.Invoke(s);
        }

        public void ShowMessage(string text, float seconds = 2f) => OnMessage?.Invoke(text, seconds);

        public void AddScore(int amount)
        {
            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        public void AddCoin() { Coins++; }
        public void RegisterKill(int score) { Kills++; AddScore(score); }

        public void RegisterPerfectDodge()
        {
            PerfectDodges++;
            AddScore(150);
            ShowMessage("¡ESQUIVA PERFECTA! +150", 1.0f);
        }

        /// <summary>Congela el juego unos milisegundos para dar peso a los impactos.</summary>
        public void HitStop(float duration, float timeScale = 0.05f)
        {
            if (duration <= 0f || State != GameState.Playing) return;
            if (_hitStop != null) StopCoroutine(_hitStop);
            _hitStop = StartCoroutine(HitStopRoutine(duration, timeScale));
        }

        IEnumerator HitStopRoutine(float duration, float scale)
        {
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(duration);
            if (State == GameState.Playing) Time.timeScale = 1f;
            _hitStop = null;
        }

        public void OnPlayerDied()
        {
            if (State == GameState.GameOver || State == GameState.Victory) return;
            Time.timeScale = 1f;
            SetState(GameState.GameOver);
            StoreSession(false);
            ShowMessage("NAVE DESTRUIDA", 3f);
        }

        /// <summary>Llamado por LevelExitTrigger (Aro de Meta).</summary>
        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 1f;
            AddScore(1000);
            SetState(GameState.Victory);
            StoreSession(true);
            ShowMessage("¡SECTOR SUPERADO!", 3f);
            StartCoroutine(LoadNextAfter(3f));
        }

        void StoreSession(bool victory)
        {
            GameSession.LastScore = Score;
            GameSession.LastCoins = Coins;
            GameSession.LastCoinsTotal = CoinsInLevel;
            GameSession.LastKills = Kills;
            GameSession.LastTime = ElapsedTime;
            GameSession.LastDamageTaken = DamageTaken;
            GameSession.PerfectDodges = PerfectDodges;
            GameSession.LastLevelName = levelDisplayName;
            GameSession.LastLevelScene = SceneManager.GetActiveScene().name;
            GameSession.LastWasVictory = victory;
        }

        IEnumerator LoadNextAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            LoadScene(nextSceneName);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else
            {
                Debug.LogWarning($"[TurboCrash] La escena '{sceneName}' no está en Build Settings. Se recarga la actual.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public float Progress01 => rail != null && levelLength > 0f ? Mathf.Clamp01(rail.Distance / levelLength) : 0f;
    }
}
