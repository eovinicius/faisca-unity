using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Faisca
{
    /// <summary>
    /// Controla uma fase: ponto de reaparecimento (checkpoints), contagem de
    /// células, cronômetro, pausa, fim de jogo e conclusão da fase.
    /// As referências são preenchidas pelo gerador de cenas (Editor).
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        public enum State { Playing, Paused, Complete, GameOver }

        [Header("Fase")]
        public int levelIndex;
        public string levelTitle = "Setor";
        public string musicTrack = "music_level";
        public float killY = -3f;
        public Vector2 levelSize = new Vector2(100, 20);

        [Header("Referências")]
        public PlayerController player;
        public Tilemap ladderTilemap;
        public Collider2D oneWayCollider;

        public State CurrentState { get; private set; } = State.Playing;
        public bool IsPlaying => CurrentState == State.Playing;
        public int CellsCollected { get; private set; }
        public int CellsTotal { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public float Timer { get; private set; }
        public Vector2 RespawnPoint { get; private set; }

        HUD _hud;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (player == null)
            {
#if UNITY_2023_1_OR_NEWER
                player = FindFirstObjectByType<PlayerController>();
#else
                player = FindObjectOfType<PlayerController>();
#endif
            }
            RespawnPoint = player != null ? (Vector2)player.transform.position : Vector2.zero;

#if UNITY_2023_1_OR_NEWER
            var all = FindObjectsByType<Collectible>(FindObjectsSortMode.None);
#else
            var all = FindObjectsOfType<Collectible>();
#endif
            foreach (var c in all)
                if (c.type == Collectible.Kind.EnergyCell) CellsTotal++;

            GameManager.Instance.RegisterLevelStart(levelIndex, CellsTotal);
            AudioManager.Instance.PlayMusic(musicTrack);
            _hud = HUD.Create(this);
            _hud.ShowBanner($"SETOR {levelIndex + 1}", levelTitle);
        }

        void Update()
        {
            if (CurrentState == State.Playing)
            {
                Timer += Time.deltaTime;
                if (player != null && !player.IsFrozen && player.transform.position.y < killY)
                    player.TakeHit(player.transform.position, true);
                if (GameInput.PausePressed) SetPaused(true);
            }
            else if (CurrentState == State.Paused)
            {
                if (GameInput.PausePressed) SetPaused(false);
            }
        }

        public void SetPaused(bool paused)
        {
            if (CurrentState != State.Playing && CurrentState != State.Paused) return;
            CurrentState = paused ? State.Paused : State.Playing;
            Time.timeScale = paused ? 0f : 1f;
            _hud.ShowPause(paused);
            AudioManager.Instance.PlaySfx("menu_select", 0.6f, 0f);
        }

        public void SetCheckpoint(Vector2 position)
        {
            RespawnPoint = position;
        }

        public void OnCellCollected()
        {
            CellsCollected++;
            GameManager.Instance.AddCell();
            _hud.PulseCells();
        }

        public void OnEnemyDefeated()
        {
            EnemiesDefeated++;
            GameManager.Instance.AddEnemyDefeated();
        }

        public void CompleteLevel()
        {
            if (CurrentState != State.Playing) return;
            CurrentState = State.Complete;
            StartCoroutine(CompleteRoutine());
        }

        IEnumerator CompleteRoutine()
        {
            if (player != null) player.Freeze(true);
            AudioManager.Instance.StopMusic(0.3f);
            AudioManager.Instance.PlaySfx("level_complete", 1f, 0f);

            int cellBonus = CellsCollected == CellsTotal && CellsTotal > 0 ? 2000 : 0;
            int timeBonus = Mathf.Max(0, Mathf.RoundToInt((180f - Timer) * 10f));
            int lifeBonus = GameManager.Instance.Lives * 100;
            int total = cellBonus + timeBonus + lifeBonus;
            _hud.ShowLevelComplete(CellsCollected, CellsTotal, EnemiesDefeated, Timer, timeBonus, lifeBonus, cellBonus);

            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            // espera confirmação (ou avança sozinho após alguns segundos)
            while (t < 7f && !GameInput.ConfirmPressed)
            {
                t += Time.deltaTime;
                yield return null;
            }
            AudioManager.Instance.PlaySfx("menu_select", 0.8f, 0f);
            GameManager.Instance.CompleteLevel(total);
        }

        public void GameOver()
        {
            if (CurrentState == State.GameOver) return;
            CurrentState = State.GameOver;
            AudioManager.Instance.StopMusic(0.3f);
            AudioManager.Instance.PlaySfx("game_over", 1f, 0f);
            _hud.ShowGameOver();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(0, killY), new Vector3(levelSize.x, killY));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(levelSize / 2f, levelSize);
        }
    }
}
