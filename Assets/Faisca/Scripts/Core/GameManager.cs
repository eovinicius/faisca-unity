using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faisca
{
    /// <summary>
    /// Estado global persistente entre cenas: vidas, pontuação, células coletadas,
    /// progresso salvo (PlayerPrefs) e fluxo entre menu, fases e final.
    /// Criado automaticamente na primeira vez que é acessado, então qualquer cena
    /// pode ser executada diretamente pelo Editor.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        public const string EndingScene = "Ending";
        public static readonly string[] LevelScenes = { "Level01", "Level02", "Level03", "Level04" };
        public static readonly string[] LevelTitles =
        {
            "Pátio de Sucata", "Esteiras e Escadas", "Torres de Resfriamento", "Núcleo do Gerador"
        };

        public const int StartingLives = 5;
        public const int MaxLives = 9;
        public const int CellScore = 100;
        public const int EnemyScore = 200;
        public const int LifeScore = 500;

        const string KeyUnlocked = "faisca_unlocked";
        const string KeyHighScore = "faisca_highscore";

        static GameManager _instance;
        static bool _quitting;

        public static GameManager Instance
        {
            get
            {
                if (_instance == null && !_quitting)
                {
                    var go = new GameObject("[GameManager]");
                    _instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public int Lives { get; private set; } = StartingLives;
        public int Score { get; private set; }
        public int TotalCells { get; private set; }
        public int TotalCellsAvailable { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public float PlayTime { get; private set; }
        public int CurrentLevel { get; private set; } = -1;

        // Snapshot no início da fase, usado ao recomeçar depois de um "fim de jogo".
        int _levelStartScore, _levelStartCells, _levelStartEnemies, _levelStartAvailable;

        public System.Action OnStatsChanged;

        public int UnlockedLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 0), 0, LevelScenes.Length - 1);
            private set { PlayerPrefs.SetInt(KeyUnlocked, value); PlayerPrefs.Save(); }
        }

        public int HighScore
        {
            get => PlayerPrefs.GetInt(KeyHighScore, 0);
            private set { PlayerPrefs.SetInt(KeyHighScore, value); PlayerPrefs.Save(); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            _quitting = false;
            // Consultas físicas (raycasts/overlaps) ignoram triggers por padrão:
            // itens e perigos não devem contar como "chão".
            Physics2D.queriesHitTriggers = false;
            Application.targetFrameRate = 60;
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        void OnApplicationQuit() => _quitting = true;

        void Update()
        {
            if (LevelManager.Instance != null && LevelManager.Instance.IsPlaying)
                PlayTime += Time.deltaTime;

            if (GameInput.MuteTogglePressed)
                AudioManager.Instance.ToggleMusic();
            if (GameInput.ScreenshotPressed)
                TakeScreenshot();
            if (GameInput.FullscreenTogglePressed)
                Screen.fullScreen = !Screen.fullScreen;
        }

        // ------------------------------------------------------------ fluxo
        public void NewGame() => StartFromLevel(0);

        public void StartFromLevel(int index)
        {
            Lives = StartingLives;
            Score = 0;
            TotalCells = 0;
            TotalCellsAvailable = 0;
            EnemiesDefeated = 0;
            PlayTime = 0f;
            LoadLevel(index);
        }

        public void LoadLevel(int index)
        {
            CurrentLevel = index;
            ScreenFader.Instance.FadeToScene(LevelScenes[index]);
        }

        /// <summary>Chamado pelo LevelManager quando a cena da fase começa.</summary>
        public void RegisterLevelStart(int index, int cellsInLevel)
        {
            if (CurrentLevel != index)
            {
                // Cena aberta diretamente pelo Editor: inicia um jogo "avulso".
                CurrentLevel = index;
                Lives = StartingLives;
                Score = 0;
                TotalCells = 0;
                TotalCellsAvailable = 0;
                EnemiesDefeated = 0;
            }
            _levelStartScore = Score;
            _levelStartCells = TotalCells;
            _levelStartEnemies = EnemiesDefeated;
            _levelStartAvailable = TotalCellsAvailable;
            TotalCellsAvailable += cellsInLevel;
            OnStatsChanged?.Invoke();
        }

        public void CompleteLevel(int bonus)
        {
            AddScore(bonus);
            int next = CurrentLevel + 1;
            if (next < LevelScenes.Length)
            {
                if (next > UnlockedLevel) UnlockedLevel = next;
                LoadLevel(next);
            }
            else
            {
                if (Score > HighScore) HighScore = Score;
                CurrentLevel = -1;
                ScreenFader.Instance.FadeToScene(EndingScene);
            }
        }

        public void RetryLevelAfterGameOver()
        {
            Lives = StartingLives;
            Score = _levelStartScore;
            TotalCells = _levelStartCells;
            EnemiesDefeated = _levelStartEnemies;
            TotalCellsAvailable = _levelStartAvailable;
            LoadLevel(CurrentLevel);
        }

        public void RestartLevelFromPause()
        {
            Score = _levelStartScore;
            TotalCells = _levelStartCells;
            EnemiesDefeated = _levelStartEnemies;
            TotalCellsAvailable = _levelStartAvailable;
            LoadLevel(CurrentLevel);
        }

        public void GoToMenu()
        {
            if (Score > HighScore) HighScore = Score;
            CurrentLevel = -1;
            ScreenFader.Instance.FadeToScene(MenuScene);
        }

        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(KeyUnlocked);
            PlayerPrefs.DeleteKey(KeyHighScore);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------ estatísticas
        public void AddScore(int amount)
        {
            Score += amount;
            OnStatsChanged?.Invoke();
        }

        public void AddCell()
        {
            TotalCells++;
            AddScore(CellScore);
        }

        public void AddEnemyDefeated()
        {
            EnemiesDefeated++;
            AddScore(EnemyScore);
        }

        public bool AddLife()
        {
            if (Lives >= MaxLives)
            {
                AddScore(LifeScore);
                return false;
            }
            Lives++;
            OnStatsChanged?.Invoke();
            return true;
        }

        /// <summary>Remove uma vida. Retorna true se ainda restam vidas.</summary>
        public bool LoseLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            OnStatsChanged?.Invoke();
            return Lives > 0;
        }

        // ------------------------------------------------------------ utilidades
        void TakeScreenshot()
        {
#if UNITY_EDITOR
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
#else
            string dir = Path.Combine(Application.persistentDataPath, "Screenshots");
#endif
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, $"faisca_{System.DateTime.Now:yyyyMMdd_HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log($"[Faísca] Captura de tela salva em: {file}");
        }
    }
}
