using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// Coordinates the 10-level + Endless Mode loop, Pressure meter, Rush Mode,
    /// Power Bubbles, Danger Line warning, Undo integration, and UI screens.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameConfig config;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private CannonController cannonController;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private EffectsManager effectsManager;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private LevelUI levelUI;
        [SerializeField] private PowerManager powerManager;
        [SerializeField] private UndoManager undoManager;

        [Header("Scene Visuals")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer dangerLineRenderer;
        [SerializeField] private GameObject iceOverlay;
        [SerializeField] private Color normalBgColor = new Color(0.04f, 0.06f, 0.14f);
        [SerializeField] private Color rushBgColor = new Color(0.16f, 0.05f, 0.22f);
        [SerializeField] private Color normalPressureColor = new Color(0.98f, 0.45f, 0.09f);
        [SerializeField] private Color freezePressureColor = new Color(0.35f, 0.85f, 1f);

        [Header("HUD UI")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text rushCounterText;
        [SerializeField] private GameObject pressureMeterRoot;
        [SerializeField] private Image pressureFillImage;
        [SerializeField] private TMP_Text pressureLabel;
        [SerializeField] private GameObject rushIndicatorRoot;
        [SerializeField] private TMP_Text bannerText;

        [Header("Controls & Overlays")]
        [SerializeField] private TMP_Text muteButtonLabel;
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject gameOverUndoButton;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private TMP_Text timeSurvivedText;

        public GameState State { get; } = new GameState();
        public GameMode CurrentMode => State.CurrentMode;
        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsNearDangerLine => State.InDangerZone;
        public bool CanShoot => IsPlaying && !IsPaused && State.RushPendingTimer <= 0f && !isExecutingPower && (undoManager == null || !undoManager.IsRestoring);
        public bool IsBusyForUndo => (cannonController != null && cannonController.HasActiveShot) || isExecutingPower || isLevelCompleteScreenOpen;

        private int highScore;
        private bool isExecutingPower;
        private bool isLevelCompleteScreenOpen;
        private float bannerTimer;
        private float warningCooldown;

        private InputAction pauseAction;

        private void Awake()
        {
            highScore = PlayerPrefs.GetInt(config.highScorePrefKey, 0);
            pauseAction = new InputAction("Pause", InputActionType.Button);
            pauseAction.AddBinding("<Keyboard>/p");
            pauseAction.AddBinding("<Gamepad>/start");
            pauseAction.performed += _ => TogglePause();
        }

        private void OnEnable() => pauseAction.Enable();
        private void OnDisable() => pauseAction.Disable();

        private void Start()
        {
            IsPlaying = false;
            isLevelCompleteScreenOpen = false;
            levelUI?.RefreshLevelSelect(levelManager);
            levelUI?.HideOverlays();
            ShowOnlyPanel(startPanel);
            UpdateHUD();
            undoManager?.RefreshUI();
        }

        public float GetPowerChanceMultiplier()
        {
            LevelConfig lvl = levelManager != null && !levelManager.IsEndlessMode ? levelManager.CurrentLevel : null;
            return lvl != null ? lvl.powerChanceMultiplier : 1f;
        }

        public void StartNewGame()
        {
            State.Score = 0;
            State.SurvivalTime = 0f;
            undoManager?.ResetForNewRun();
            StartLevel(1);
        }

        public void StartLevel(int levelNumber)
        {
            if (levelManager != null) levelManager.SelectLevel(levelNumber);
            if (config.useTotalScore && levelNumber > 1 && State.Score < (levelNumber - 1) * config.scoreStepPerLevel)
            {
                State.Score = (levelNumber - 1) * config.scoreStepPerLevel;
            }
            BeginPlaySession();
        }

        public void NextLevel()
        {
            if (levelManager == null) return;
            int next = levelManager.CurrentLevelIndex + 2;
            levelManager.SelectLevel(next);
            BeginPlaySession();
        }

        public void ContinueInEndlessMode()
        {
            levelManager?.EnterEndlessMode();
            BeginPlaySession();
        }

        private void BeginPlaySession()
        {
            State.CurrentMode = GameMode.Normal;
            State.LevelScore = 0;
            State.Combo = 0;
            State.BestCombo = 1;
            State.Pressure = 0;
            State.RushCount = 0;
            State.FreezeShotsRemaining = 0;
            State.LevelTime = 0f;
            State.RushPendingTimer = 0f;
            State.InDangerZone = false;
            State.CurrentLevelIndex = levelManager != null ? levelManager.CurrentLevelIndex : 0;
            State.IsEndlessMode = levelManager != null && levelManager.IsEndlessMode;

            IsPlaying = true;
            IsPaused = false;
            isExecutingPower = false;
            isLevelCompleteScreenOpen = false;
            Time.timeScale = 1f;
            bannerTimer = 0f;
            warningCooldown = 0f;

            if (iceOverlay != null) iceOverlay.SetActive(false);
            powerManager?.ResetState();

            if (backgroundRenderer != null) backgroundRenderer.color = normalBgColor;
            if (bannerText != null) bannerText.gameObject.SetActive(false);

            levelUI?.HideOverlays();
            ShowOnlyPanel(null);

            LevelConfig lvl = levelManager != null && !levelManager.IsEndlessMode ? levelManager.CurrentLevel : null;
            if (lvl != null)
                gridManager.InitFromLevel(lvl);
            else
                gridManager.InitBoard(config.initialRows, GetDifficulty().numColors);

            if (dangerLineRenderer != null)
            {
                Vector3 p = dangerLineRenderer.transform.position;
                p.y = gridManager.CurrentDangerLineY;
                dangerLineRenderer.transform.position = p;
            }

            cannonController.LoadInitialBubbles();
            undoManager?.OnLevelStarted();
            UpdateHUD();
        }

        public void RestoreFromSnapshot(GameState saved)
        {
            State.CopyFrom(saved);
            IsPlaying = true;
            IsPaused = false;
            isExecutingPower = false;
            isLevelCompleteScreenOpen = false;
            Time.timeScale = 1f;

            if (levelManager != null)
            {
                if (State.IsEndlessMode) levelManager.EnterEndlessMode();
                else levelManager.SelectLevel(State.CurrentLevelIndex + 1);
            }

            if (iceOverlay != null) iceOverlay.SetActive(State.FreezeShotsRemaining > 0);
            gridManager.SetFrozen(State.FreezeShotsRemaining > 0);

            if (backgroundRenderer != null)
            {
                backgroundRenderer.color = State.CurrentMode == GameMode.Rush ? rushBgColor : normalBgColor;
            }

            levelUI?.HideOverlays();
            ShowOnlyPanel(null);
            UpdateHUD();
        }

        public void TogglePause()
        {
            if (!IsPlaying) return;
            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            ShowOnlyPanel(IsPaused ? pausePanel : null);
        }

        public void ToggleMute()
        {
            bool muted = audioManager.ToggleMute();
            if (muteButtonLabel != null) muteButtonLabel.text = muted ? "MUTED" : "SOUND";
        }

        public void ToggleColorBlind()
        {
            bool next = !gridManager.ColorBlindMode;
            gridManager.SetColorBlindMode(next);
            cannonController.UpdateColorBlindSymbols(next);
        }

        public (int shotsPerNewRow, int numColors, int rushBubblesPerShot, int rowsPerDrop) GetDifficulty()
        {
            LevelConfig lvl = levelManager != null && !levelManager.IsEndlessMode ? levelManager.CurrentLevel : null;
            if (lvl != null)
            {
                return (
                    lvl.shotsPerNewRow,
                    lvl.colorCount,
                    Mathf.Min(config.maxRushBubblesPerShot, lvl.rushBubblesPerShot + Mathf.Max(0, State.RushCount - 1)),
                    lvl.rowsPerDrop
                );
            }

            int colorSteps = Mathf.Max(
                State.Score / config.colorRampScoreStep,
                Mathf.FloorToInt(State.SurvivalTime / config.timeRampSeconds)
            );
            int numColors = Mathf.Min(config.maxColors, config.initialColors + colorSteps + State.RushCount);

            int dropSteps = Mathf.Max(
                State.Score / config.dropRampScoreStep,
                Mathf.FloorToInt(State.SurvivalTime / (config.timeRampSeconds * 1.5f))
            );
            int shotsPerNewRow = Mathf.Max(config.minShotsPerNewRow, config.shotsPerNewRow - dropSteps);
            int rushBubbles = Mathf.Min(config.maxRushBubblesPerShot, config.rushBubblesPerShot + Mathf.Max(0, State.RushCount - 1));

            return (shotsPerNewRow, numColors, rushBubbles, 1);
        }

        public void ActivateFreeze(int shots)
        {
            State.FreezeShotsRemaining = Mathf.Max(State.FreezeShotsRemaining, shots);
            gridManager.SetFrozen(true);
            if (iceOverlay != null) iceOverlay.SetActive(true);
            UpdateHUD();
        }

        public void OnBubbleLanded(Bubble shotBubble)
        {
            Vector2Int cell = gridManager.FindNearestEmptyCell(shotBubble.transform.position);
            gridManager.Set(cell.x, cell.y, shotBubble);
            Vector3 landedPos = gridManager.CellToWorld(cell.x, cell.y);

            PowerType triggeredPower = shotBubble.Power;
            Vector2Int powerCell = cell;
            Vector3 powerWorldPos = landedPos;

            if (triggeredPower == PowerType.None)
            {
                foreach (Vector2Int n in gridManager.GetNeighbors(cell.x, cell.y))
                {
                    Bubble nb = gridManager.Get(n.x, n.y);
                    if (nb != null && nb.Power != PowerType.None)
                    {
                        triggeredPower = nb.Power;
                        powerCell = n;
                        powerWorldPos = nb.transform.position;
                        gridManager.RemoveAt(n.x, n.y);
                        Destroy(nb.gameObject);
                        break;
                    }
                }
            }

            if (triggeredPower != PowerType.None && powerManager != null)
            {
                StartCoroutine(ExecutePowerRoutine(triggeredPower, powerCell, powerWorldPos, shotBubble));
                return;
            }

            HashSet<Vector2Int> toPop = new HashSet<Vector2Int>();
            List<Vector2Int> cluster = gridManager.FindColorCluster(cell.x, cell.y, shotBubble.ColorType);
            if (cluster.Count >= 3)
            {
                foreach (Vector2Int c in cluster) toPop.Add(c);
            }

            HashSet<Vector2Int> extraFromObstacles = new HashSet<Vector2Int>();
            HashSet<Vector2Int> damagedStones = new HashSet<Vector2Int>();
            foreach (Vector2Int c in toPop)
            {
                foreach (Vector2Int n in gridManager.GetNeighbors(c.x, c.y))
                {
                    Bubble nb = gridManager.Get(n.x, n.y);
                    if (nb == null) continue;
                    if (nb.Obstacle == ObstacleType.Locked)
                        extraFromObstacles.Add(n);
                    else if (nb.Obstacle == ObstacleType.Stone && !damagedStones.Contains(n))
                    {
                        damagedStones.Add(n);
                        if (nb.ApplyHitDamage(new Color(0.28f, 0.30f, 0.34f))) extraFromObstacles.Add(n);
                    }
                }
            }
            foreach (Vector2Int ex in extraFromObstacles) toPop.Add(ex);

            if (toPop.Count > 0)
            {
                State.Combo++;
                if (State.Combo > State.BestCombo) State.BestCombo = State.Combo;
                float comboMult = Mathf.Min(config.maxComboMultiplier, 1f + (State.Combo - 1) * 0.5f);
                int baseGained = 0;
                bool bombTrapTriggered = false;

                foreach (Vector2Int posCell in toPop)
                {
                    Bubble check = gridManager.Get(posCell.x, posCell.y);
                    if (check == null) continue;

                    if (check.Obstacle == ObstacleType.Stone && !damagedStones.Contains(posCell))
                    {
                        if (!check.ApplyHitDamage(new Color(0.28f, 0.30f, 0.34f))) continue;
                    }

                    Bubble popped = gridManager.RemoveAt(posCell.x, posCell.y);
                    if (popped.Obstacle == ObstacleType.BombTrap) bombTrapTriggered = true;
                    effectsManager.SpawnPopBurst(popped.transform.position, config.GetColor(popped.ColorType), 14);
                    baseGained += config.popPoints;
                    Destroy(popped.gameObject);
                }

                List<Bubble> floating = gridManager.FindFloatingBubbles();
                foreach (Bubble fl in floating)
                {
                    fl.StartFalling();
                    baseGained += config.floatPoints;
                }

                gridManager.TrimEmptyRows();

                int rushMult = State.CurrentMode == GameMode.Rush ? config.rushScoreMultiplier : 1;
                int totalGained = Mathf.RoundToInt(baseGained * comboMult * rushMult);
                AddScore(totalGained);
                powerManager?.AddCharge(toPop.Count + floating.Count, State.Combo);

                effectsManager.SpawnFloatingScore(
                    landedPos + Vector3.up * 0.25f,
                    $"+{totalGained}",
                    State.CurrentMode == GameMode.Rush ? new Color(1f, 0.85f, 0.2f) : Color.white,
                    State.CurrentMode == GameMode.Rush ? 5.6f : 4.2f
                );

                if (State.Combo >= 2)
                {
                    audioManager.PlayCombo();
                    effectsManager.TriggerShake(Mathf.Min(0.45f, 0.15f + State.Combo * 0.06f));
                }
                else
                {
                    audioManager.PlayPop(State.Combo);
                }

                if (State.CurrentMode == GameMode.Normal)
                {
                    State.Pressure = Mathf.Max(0, State.Pressure - 1);
                }

                if (bombTrapTriggered)
                {
                    var diff = GetDifficulty();
                    gridManager.InsertTopRow(diff.numColors);
                    effectsManager.TriggerShake(0.35f);
                }

                cannonController.RefreshColors();
            }
            else
            {
                State.Combo = 0;
                audioManager.PlayStick();

                if (State.CurrentMode == GameMode.Normal && State.FreezeShotsRemaining <= 0)
                {
                    var diff = GetDifficulty();
                    State.Pressure++;
                    if (State.Pressure >= diff.shotsPerNewRow)
                    {
                        State.Pressure = 0;
                        for (int r = 0; r < diff.rowsPerDrop; r++)
                        {
                            gridManager.InsertTopRow(diff.numColors);
                        }
                        effectsManager.TriggerShake(0.18f);
                    }
                }
            }

            FinishTurnChecks(triggeredFreezeJustNow: false);
        }

        private System.Collections.IEnumerator ExecutePowerRoutine(PowerType power, Vector2Int cell, Vector3 worldPos, Bubble shotBubble)
        {
            isExecutingPower = true;
            undoManager?.RefreshUI();

            PowerContext ctx = new PowerContext
            {
                HitCell = cell,
                HitWorldPos = worldPos,
                ShotBubble = shotBubble,
                Config = config,
                Grid = gridManager,
                Effects = effectsManager,
                Audio = audioManager,
                Game = this
            };

            yield return StartCoroutine(powerManager.ExecutePower(power, ctx));

            List<Bubble> floating = gridManager.FindFloatingBubbles();
            int floatScore = 0;
            foreach (Bubble fl in floating)
            {
                fl.StartFalling();
                floatScore += config.floatPoints;
            }
            gridManager.TrimEmptyRows();

            State.Combo++;
            if (State.Combo > State.BestCombo) State.BestCombo = State.Combo;
            int rushMult = State.CurrentMode == GameMode.Rush ? config.rushScoreMultiplier : 1;
            int totalScore = (ctx.ScoreEarned + floatScore) * rushMult;
            AddScore(totalScore);

            if (State.CurrentMode == GameMode.Normal)
            {
                State.Pressure = Mathf.Max(0, State.Pressure - 1);
            }

            if (ctx.BombTrapTriggered)
            {
                var diff = GetDifficulty();
                gridManager.InsertTopRow(diff.numColors);
                effectsManager.TriggerShake(0.35f);
            }

            cannonController.RefreshColors();
            isExecutingPower = false;
            FinishTurnChecks(triggeredFreezeJustNow: power == PowerType.Freeze);
        }

        private void FinishTurnChecks(bool triggeredFreezeJustNow)
        {
            if (!triggeredFreezeJustNow && State.FreezeShotsRemaining > 0)
            {
                State.FreezeShotsRemaining--;
                if (State.FreezeShotsRemaining <= 0)
                {
                    gridManager.SetFrozen(false);
                    if (iceOverlay != null) iceOverlay.SetActive(false);
                }
            }

            if (levelManager != null && levelManager.HasReachedTarget(State.Score, State.LevelScore))
            {
                HandleLevelCompleted();
                return;
            }

            if (State.CurrentMode == GameMode.Rush)
            {
                if (State.FreezeShotsRemaining <= 0)
                {
                    var diff = GetDifficulty();
                    gridManager.SpawnRushBubbles(diff.rushBubblesPerShot, diff.numColors);
                }
                cannonController.RefreshColors();

                if (gridManager.GetOccupiedRowCount() >= config.rushMaxRows)
                {
                    State.CurrentMode = GameMode.Normal;
                    State.Pressure = 0;
                    audioManager.PlayRushEnd();
                    ShowBanner("NORMAL MODE", 1.1f);
                }
            }
            else if (gridManager.IsEmpty())
            {
                TriggerRushMode();
            }

            if (gridManager.HasReachedDangerLine())
            {
                TriggerGameOver();
            }

            UpdateHUD();
            undoManager?.RefreshUI();
        }

        private void TriggerRushMode()
        {
            State.CurrentMode = GameMode.Rush;
            State.RushCount++;
            State.Pressure = 0;
            State.RushPendingTimer = config.rushPauseDuration;
            AddScore(config.rushClearBonus);

            audioManager.PlayRushStart();
            effectsManager.SpawnPopBurst(Vector3.up * 1.5f, new Color(1f, 0.85f, 0.2f), 36);
            effectsManager.TriggerShake(0.35f);
            ShowBanner($"BOARD CLEARED!\nRUSH MODE x{State.RushCount}", config.rushPauseDuration + 0.5f);
        }

        private void HandleLevelCompleted()
        {
            IsPlaying = false;
            IsPaused = false;
            isLevelCompleteScreenOpen = true;
            Time.timeScale = 1f;

            int lvlNum = levelManager.CurrentLevelIndex + 1;
            levelManager.RecordLevelWin(lvlNum, State.LevelScore);
            audioManager.PlayRushStart();
            effectsManager.SpawnPopBurst(Vector3.zero, new Color(1f, 0.85f, 0.2f), 40);
            UpdateHUD();
            undoManager?.RefreshUI();

            if (levelManager.IsFinalLevel)
                levelUI?.ShowYouWin(State.Score, State.SurvivalTime);
            else
                levelUI?.ShowLevelComplete(lvlNum, State.LevelScore, State.LevelTime, State.BestCombo);
        }

        private void ShowBanner(string text, float duration)
        {
            if (bannerText == null) return;
            bannerText.text = text;
            bannerText.gameObject.SetActive(true);
            bannerTimer = duration;
        }

        private void AddScore(int pts)
        {
            State.Score += pts;
            State.LevelScore += pts;
            if (State.Score > highScore)
            {
                highScore = State.Score;
                PlayerPrefs.SetInt(config.highScorePrefKey, highScore);
                PlayerPrefs.Save();
            }
        }

        private void TriggerGameOver()
        {
            IsPlaying = false;
            IsPaused = false;
            Time.timeScale = 1f;
            audioManager.PlayGameOver();

            if (finalScoreText != null) finalScoreText.text = State.Score.ToString("N0");
            if (bestScoreText != null) bestScoreText.text = highScore.ToString("N0");
            if (timeSurvivedText != null)
            {
                int total = Mathf.FloorToInt(State.SurvivalTime);
                timeSurvivedText.text = $"{total / 60}:{total % 60:00}";
            }

            if (gameOverUndoButton != null)
            {
                bool showUndo = config.allowUndoOnGameOver && undoManager != null && undoManager.HasSnapshot;
                gameOverUndoButton.SetActive(showUndo);
            }

            ShowOnlyPanel(gameOverPanel);
            undoManager?.RefreshUI();
        }

        private void Update()
        {
            if (!IsPlaying || IsPaused) return;

            State.SurvivalTime += Time.deltaTime;
            State.LevelTime += Time.deltaTime;

            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f && bannerText != null) bannerText.gameObject.SetActive(false);
            }

            if (State.RushPendingTimer > 0f)
            {
                State.RushPendingTimer -= Time.deltaTime;
                if (State.RushPendingTimer <= 0f && State.CurrentMode == GameMode.Rush)
                {
                    var diff = GetDifficulty();
                    gridManager.SpawnRushBubbles(diff.rushBubblesPerShot, diff.numColors);
                    cannonController.RefreshColors();
                    UpdateHUD();
                }
            }

            if (backgroundRenderer != null)
            {
                Color targetBg = State.CurrentMode == GameMode.Rush ? rushBgColor : normalBgColor;
                backgroundRenderer.color = Color.Lerp(backgroundRenderer.color, targetBg, Time.deltaTime * 4f);
            }

            float lowestY = gridManager.GetLowestBubbleBottomY();
            float warnY = gridManager.CurrentDangerLineY + gridManager.RowHeight * config.dangerWarningRows;
            State.InDangerZone = lowestY <= warnY;

            if (warningCooldown > 0f) warningCooldown -= Time.deltaTime;
            if (State.InDangerZone && warningCooldown <= 0f)
            {
                audioManager.PlayWarning();
                warningCooldown = 1.4f;
            }

            if (dangerLineRenderer != null)
            {
                float alpha = State.InDangerZone
                    ? 0.55f + 0.45f * Mathf.Sin(Time.time * 14f)
                    : 0.35f + 0.15f * Mathf.Sin(Time.time * 4f);
                dangerLineRenderer.color = new Color(0.96f, 0.25f, 0.37f, alpha);
            }
        }

        private void UpdateHUD()
        {
            var diff = GetDifficulty();
            if (scoreText != null) scoreText.text = State.Score.ToString("N0");
            if (highScoreText != null) highScoreText.text = highScore.ToString("N0");

            float mult = Mathf.Min(config.maxComboMultiplier, 1f + Mathf.Max(0, State.Combo - 1) * 0.5f);
            if (comboText != null) comboText.text = $"COMBO x{mult:0.#}";

            levelUI?.UpdateProgress(levelManager, State.Score, State.LevelScore, config.useTotalScore);

            bool isRush = State.CurrentMode == GameMode.Rush;
            if (pressureMeterRoot != null) pressureMeterRoot.SetActive(!isRush);
            if (rushIndicatorRoot != null) rushIndicatorRoot.SetActive(isRush);
            if (rushCounterText != null)
            {
                rushCounterText.gameObject.SetActive(State.RushCount > 0);
                rushCounterText.text = $"RUSH x{State.RushCount}";
            }

            if (pressureFillImage != null)
            {
                pressureFillImage.fillAmount = diff.shotsPerNewRow > 0 ? (float)State.Pressure / diff.shotsPerNewRow : 0f;
                pressureFillImage.color = State.FreezeShotsRemaining > 0 ? freezePressureColor : normalPressureColor;
            }
            if (pressureLabel != null)
            {
                pressureLabel.text = State.FreezeShotsRemaining > 0
                    ? $"FROZEN ({State.FreezeShotsRemaining})"
                    : $"PRESSURE {State.Pressure}/{diff.shotsPerNewRow}";
            }
        }

        private void ShowOnlyPanel(GameObject activePanel)
        {
            if (startPanel != null) startPanel.SetActive(activePanel == startPanel);
            if (pausePanel != null) pausePanel.SetActive(activePanel == pausePanel);
            if (gameOverPanel != null) gameOverPanel.SetActive(activePanel == gameOverPanel);
        }
    }
}
