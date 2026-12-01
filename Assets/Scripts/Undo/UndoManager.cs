using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Manages Undo snapshots (GameSnapshot), PlayerPrefs undo limits,
    /// anti-exploit RNG restoration, rewind animation, and IAdService integration.
    /// </summary>
    public class UndoManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private CannonController cannonController;
        [SerializeField] private PowerManager powerManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private UndoButtonUI undoButtonUI;
        [SerializeField] private OutOfUndosPopup outOfUndosPopup;

        // Swap StubAdService for a real ad SDK (LevelPlay / AdMob) on this single line
        private IAdService adService;

        private readonly List<GameSnapshot> snapshots = new List<GameSnapshot>();

        public int RemainingUndos { get; private set; }
        public bool IsRestoring { get; private set; }
        public bool HasSnapshot => snapshots.Count > 0;

        private void Awake()
        {
            adService = new StubAdService(config);
            RemainingUndos = PlayerPrefs.GetInt(config.remainingUndosPrefKey, config.maxUndos);
        }

        public void SetAdService(IAdService customService)
        {
            if (customService != null) adService = customService;
        }

        public void ResetForNewRun()
        {
            RemainingUndos = config.maxUndos;
            SaveUndoCount();
            ClearSnapshots();
            RefreshUI();
        }

        public void OnLevelStarted()
        {
            if (config.undosPerLevel)
            {
                RemainingUndos = config.maxUndos;
                SaveUndoCount();
            }
            ClearSnapshots();
            RefreshUI();
        }

        public void ClearSnapshots()
        {
            snapshots.Clear();
            RefreshUI();
        }

        /// <summary>
        /// Captures a full GameSnapshot right BEFORE a shot is fired.
        /// </summary>
        public void CaptureSnapshot()
        {
            if (gameManager == null || gridManager == null || cannonController == null) return;

            var powerState = powerManager != null
                ? powerManager.ExportState()
                : (shotsSinceLastPower: 0, charge: 0f, chargeReady: false, lastGivenPower: PowerType.None);

            GameSnapshot snap = new GameSnapshot
            {
                state = gameManager.State.Clone(),
                parityOffset = gridManager.ParityOffset,
                dropCounter = gridManager.DropCounter,
                gridBubbles = gridManager.ExportSnapshots(),
                currentBubble = cannonController.ExportBubble(cannonController.CurrentBubble),
                nextBubble = cannonController.ExportBubble(cannonController.NextBubble),
                shotsSinceLastPower = powerState.shotsSinceLastPower,
                powerCharge = powerState.charge,
                powerChargeReady = powerState.chargeReady,
                lastGivenPower = powerState.lastGivenPower,
                rngState = Random.state
            };

            snapshots.Add(snap);
            int maxDepth = Mathf.Max(1, config.undoDepth);
            while (snapshots.Count > maxDepth)
            {
                snapshots.RemoveAt(0);
            }

            RefreshUI();
        }

        public void RequestUndo()
        {
            TryUndo(isDebugForce: false);
        }

        public void DebugForceUndo()
        {
            TryUndo(isDebugForce: true);
        }

        private void TryUndo(bool isDebugForce)
        {
            if (IsRestoring || !HasSnapshot) return;
            if (gameManager != null && gameManager.IsBusyForUndo) return;

            if (RemainingUndos <= 0 && !isDebugForce)
            {
                outOfUndosPopup?.Show(config.undosPerAd, HandleWatchAd);
                return;
            }

            if (!isDebugForce)
            {
                RemainingUndos = Mathf.Max(0, RemainingUndos - 1);
                SaveUndoCount();
            }

            GameSnapshot snap = snapshots[snapshots.Count - 1];
            snapshots.RemoveAt(snapshots.Count - 1);

            StartCoroutine(RestoreRoutine(snap));
        }

        private void HandleWatchAd()
        {
            if (adService == null) return;
            adService.ShowRewardedAd(
                onRewarded: () =>
                {
                    RemainingUndos += config.undosPerAd;
                    SaveUndoCount();
                    outOfUndosPopup?.Hide();
                    RefreshUI();
                },
                onFailed: () =>
                {
                    outOfUndosPopup?.ShowComingSoon();
                }
            );
        }

        private IEnumerator RestoreRoutine(GameSnapshot snap)
        {
            IsRestoring = true;
            RefreshUI();

            audioManager?.PlayRewind();

            float animDur = Mathf.Clamp(config.undoAnimDuration, 0.1f, 0.45f);

            // Restore RNG state first so subsequent draws match identically (no luck reroll)
            Random.state = snap.rngState;

            // Restore Grid, Cannon, PowerManager, and GameState
            gridManager.RestoreFromSnapshots(snap.gridBubbles, snap.parityOffset, snap.dropCounter, animDur);
            cannonController.RestoreLoadedBubbles(snap.currentBubble, snap.nextBubble);
            powerManager?.RestoreState(snap.shotsSinceLastPower, snap.powerCharge, snap.powerChargeReady, snap.lastGivenPower);
            gameManager.RestoreFromSnapshot(snap.state);

            yield return new WaitForSecondsRealtime(animDur);

            IsRestoring = false;
            RefreshUI();
        }

        public void RefreshUI()
        {
            bool canInteract = !IsRestoring &&
                               HasSnapshot &&
                               (gameManager == null || !gameManager.IsBusyForUndo);
            undoButtonUI?.Refresh(RemainingUndos, canInteract);
        }

        private void SaveUndoCount()
        {
            PlayerPrefs.SetInt(config.remainingUndosPrefKey, RemainingUndos);
            PlayerPrefs.Save();
        }
    }
}
