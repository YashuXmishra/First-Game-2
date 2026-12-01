using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BubbleShooter
{
    /// <summary>
    /// Handles aiming via Mouse, Touch, and Gamepad (New Input System),
    /// Physics2D.Raycast wall-bounce aim prediction via LineRenderer,
    /// firing, recoil tweening, and current/next bubble swapping.
    /// </summary>
    public class CannonController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PowerManager powerManager;
        [SerializeField] private UndoManager undoManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private Transform barrelTransform;
        [SerializeField] private Transform currentAnchor;
        [SerializeField] private Transform nextAnchor;
        [SerializeField] private Collider2D nextPreviewCollider;
        [SerializeField] private LineRenderer aimLineRenderer;
        [SerializeField] private LayerMask aimCollisionMask;

        public Bubble CurrentBubble { get; private set; }
        public Bubble NextBubble { get; private set; }
        public bool HasActiveShot => activeShot != null;

        private Bubble activeShot;
        private Vector2 shotVelocity;
        private float currentAngleDeg = 90f;
        private float targetAngleDeg = 90f;
        private Vector3 barrelRestLocalPos;
        private Coroutine recoilCoroutine;

        private InputAction aimStickAction;
        private InputAction fireAction;
        private InputAction swapAction;
        private InputAction pointerPosAction;
        private InputAction pointerPressAction;

        private void Awake()
        {
            if (barrelTransform != null) barrelRestLocalPos = barrelTransform.localPosition;
            SetupInputActions();
        }

        private void OnEnable()
        {
            aimStickAction.Enable();
            fireAction.Enable();
            swapAction.Enable();
            pointerPosAction.Enable();
            pointerPressAction.Enable();
        }

        private void OnDisable()
        {
            aimStickAction.Disable();
            fireAction.Disable();
            swapAction.Disable();
            pointerPosAction.Disable();
            pointerPressAction.Disable();
        }

        private void SetupInputActions()
        {
            aimStickAction = new InputAction("AimStick", InputActionType.Value, "<Gamepad>/leftStick");
            fireAction = new InputAction("Fire", InputActionType.Button, "<Gamepad>/buttonSouth");
            swapAction = new InputAction("Swap", InputActionType.Button);
            swapAction.AddBinding("<Keyboard>/space");
            swapAction.AddBinding("<Gamepad>/buttonNorth");

            pointerPosAction = new InputAction("PointerPos", InputActionType.Value);
            pointerPosAction.AddBinding("<Mouse>/position");
            pointerPosAction.AddBinding("<Touchscreen>/primaryTouch/position");

            pointerPressAction = new InputAction("PointerPress", InputActionType.Button);
            pointerPressAction.AddBinding("<Mouse>/leftButton");
            pointerPressAction.AddBinding("<Touchscreen>/primaryTouch/press");

            swapAction.performed += _ =>
            {
                if (gameManager != null && gameManager.CanShoot) SwapBubbles();
            };

            fireAction.performed += _ =>
            {
                if (gameManager != null && gameManager.CanShoot && activeShot == null) Shoot();
            };
        }

        public void LoadInitialBubbles()
        {
            ClearLoadedBubbles();
            CurrentBubble = CreatePlayableBubble();
            NextBubble = CreatePlayableBubble();
            PositionLoadedBubbles();
        }

        public void RefreshColors()
        {
            List<BubbleColor> active = gridManager.GetActiveColors();
            if (active.Count == 0) return;

            if (CurrentBubble != null && CurrentBubble.Power == PowerType.None && !active.Contains(CurrentBubble.ColorType))
            {
                Destroy(CurrentBubble.gameObject);
                CurrentBubble = CreatePlayableBubble();
            }

            if (NextBubble != null && NextBubble.Power == PowerType.None && !active.Contains(NextBubble.ColorType))
            {
                Destroy(NextBubble.gameObject);
                NextBubble = CreatePlayableBubble();
            }

            PositionLoadedBubbles();
        }

        public void UpdateColorBlindSymbols(bool enabled)
        {
            if (CurrentBubble != null) CurrentBubble.UpdateSymbol(gridManager.GetSymbolFor(CurrentBubble.ColorType, CurrentBubble.Power), enabled);
            if (NextBubble != null) NextBubble.UpdateSymbol(gridManager.GetSymbolFor(NextBubble.ColorType, NextBubble.Power), enabled);
        }

        private void ClearLoadedBubbles()
        {
            if (CurrentBubble != null) Destroy(CurrentBubble.gameObject);
            if (NextBubble != null) Destroy(NextBubble.gameObject);
            if (activeShot != null) Destroy(activeShot.gameObject);
            CurrentBubble = null;
            NextBubble = null;
            activeShot = null;
        }

        private Bubble CreatePlayableBubble()
        {
            List<BubbleColor> active = gridManager.GetActiveColors();
            BubbleColor color = active.Count > 0 ? active[Random.Range(0, active.Count)] : BubbleColor.Red;
            PowerType power = powerManager != null && gameManager != null
                ? powerManager.RollNextCannonPower(gameManager.IsNearDangerLine, gameManager.GetPowerChanceMultiplier())
                : PowerType.None;
            Bubble b = gridManager.SpawnBubbleInstance(color, power);
            b.SetColliderEnabled(false);
            return b;
        }

        /// <summary>
        /// Debug helper (keys 1-6) to load a specific Power Bubble directly into the cannon.
        /// </summary>
        public CannonBubbleSnapshot ExportBubble(Bubble b)
        {
            if (b == null) return new CannonBubbleSnapshot { color = BubbleColor.Red, power = PowerType.None };
            return new CannonBubbleSnapshot { color = b.ColorType, power = b.Power };
        }

        public void RestoreLoadedBubbles(CannonBubbleSnapshot cur, CannonBubbleSnapshot next)
        {
            ClearLoadedBubbles();
            CurrentBubble = gridManager.SpawnBubbleInstance(cur.color, cur.power);
            CurrentBubble.SetColliderEnabled(false);
            NextBubble = gridManager.SpawnBubbleInstance(next.color, next.power);
            NextBubble.SetColliderEnabled(false);
            PositionLoadedBubbles();
        }

        public void DebugLoadPower(PowerType power)
        {
            if (CurrentBubble != null) Destroy(CurrentBubble.gameObject);
            CurrentBubble = gridManager.SpawnBubbleInstance(BubbleColor.Red, power);
            CurrentBubble.SetColliderEnabled(false);
            PositionLoadedBubbles();
        }

        private void PositionLoadedBubbles()
        {
            if (CurrentBubble != null && currentAnchor != null)
            {
                CurrentBubble.transform.SetParent(currentAnchor, false);
                CurrentBubble.transform.localPosition = Vector3.zero;
                CurrentBubble.transform.localScale = Vector3.one;
            }

            if (NextBubble != null && nextAnchor != null)
            {
                NextBubble.transform.SetParent(nextAnchor, false);
                NextBubble.transform.localPosition = Vector3.zero;
                NextBubble.transform.localScale = Vector3.one * 0.82f;
            }
        }

        public void SwapBubbles()
        {
            if (CurrentBubble == null || NextBubble == null || activeShot != null) return;
            Bubble tmp = CurrentBubble;
            CurrentBubble = NextBubble;
            NextBubble = tmp;
            PositionLoadedBubbles();
        }

        private void Update()
        {
            if (gameManager == null || !gameManager.IsPlaying)
            {
                if (aimLineRenderer != null) aimLineRenderer.enabled = false;
                return;
            }

            HandleAimInput();
            HandleDebugPowerKeys();
            currentAngleDeg = Mathf.Lerp(currentAngleDeg, targetAngleDeg, Mathf.Min(1f, Time.deltaTime * 18f));
            if (barrelTransform != null)
            {
                barrelTransform.rotation = Quaternion.Euler(0f, 0f, currentAngleDeg - 90f);
            }

            UpdateAimLine();
            UpdateActiveShot();
        }

        private void HandleDebugPowerKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) DebugLoadPower(PowerType.Bomb);
            else if (kb.digit2Key.wasPressedThisFrame) DebugLoadPower(PowerType.Lightning);
            else if (kb.digit3Key.wasPressedThisFrame) DebugLoadPower(PowerType.Capture);
            else if (kb.digit4Key.wasPressedThisFrame) DebugLoadPower(PowerType.Rainbow);
            else if (kb.digit5Key.wasPressedThisFrame) DebugLoadPower(PowerType.Splash);
            else if (kb.digit6Key.wasPressedThisFrame) DebugLoadPower(PowerType.Freeze);
#if UNITY_EDITOR
            else if (kb.uKey.wasPressedThisFrame) undoManager?.DebugForceUndo();
#endif
        }

        private void HandleAimInput()
        {
            Vector2 stick = aimStickAction.ReadValue<Vector2>();
            if (stick.sqrMagnitude > 0.04f)
            {
                float stickAngle = Mathf.Atan2(Mathf.Max(0.15f, stick.y), stick.x) * Mathf.Rad2Deg;
                targetAngleDeg = Mathf.Clamp(stickAngle, config.minAimAngleDeg, config.maxAimAngleDeg);
            }

            Vector2 screenPos = pointerPosAction.ReadValue<Vector2>();
            if (Camera.main != null && screenPos.sqrMagnitude > 0.01f)
            {
                Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -Camera.main.transform.position.z));
                worldPos.z = 0f;

                if (pointerPressAction.WasPressedThisFrame())
                {
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

                    if (nextPreviewCollider != null && nextPreviewCollider.OverlapPoint(worldPos))
                    {
                        SwapBubbles();
                        return;
                    }

                    AimTowardWorld(worldPos);
                    if (gameManager.CanShoot && activeShot == null) Shoot();
                }
                else if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.01f ||
                         (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed))
                {
                    AimTowardWorld(worldPos);
                }
            }
        }

        private void AimTowardWorld(Vector3 worldPos)
        {
            Vector2 dir = (Vector2)(worldPos - transform.position);
            if (dir.y < 0.1f) dir.y = 0.1f;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            targetAngleDeg = Mathf.Clamp(angle, config.minAimAngleDeg, config.maxAimAngleDeg);
        }

        private void UpdateAimLine()
        {
            if (aimLineRenderer == null) return;
            bool show = gameManager.CanShoot && activeShot == null;
            aimLineRenderer.enabled = show;
            if (!show) return;

            float rad = currentAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
            Vector2 origin = (Vector2)transform.position + dir * 0.65f;

            List<Vector3> pts = new List<Vector3> { origin };
            float remaining = config.aimStepLength * config.aimMaxPoints;

            for (int bounce = 0; bounce < 4 && remaining > 0.05f; bounce++)
            {
                RaycastHit2D hit = Physics2D.Raycast(origin, dir, remaining, aimCollisionMask);
                if (hit.collider == null)
                {
                    pts.Add(origin + dir * remaining);
                    break;
                }

                pts.Add(hit.point);
                remaining -= hit.distance;

                if (hit.collider.CompareTag("Wall"))
                {
                    dir = Vector2.Reflect(dir, hit.normal).normalized;
                    origin = hit.point + hit.normal * 0.02f;
                }
                else
                {
                    break;
                }
            }

            aimLineRenderer.positionCount = pts.Count;
            aimLineRenderer.SetPositions(pts.ToArray());
        }

        private void Shoot()
        {
            if (CurrentBubble == null || activeShot != null) return;

            // Capture snapshot right BEFORE firing and before NextBubble rolls RNG
            undoManager?.CaptureSnapshot();

            float rad = currentAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;

            activeShot = CurrentBubble;
            activeShot.transform.SetParent(null, true);
            activeShot.transform.position = transform.position + (Vector3)(dir * 0.6f);
            shotVelocity = dir * config.shotSpeed;

            CurrentBubble = NextBubble;
            NextBubble = CreatePlayableBubble();
            PositionLoadedBubbles();

            if (recoilCoroutine != null) StopCoroutine(recoilCoroutine);
            recoilCoroutine = StartCoroutine(RecoilRoutine());
            audioManager?.PlayShoot();
            undoManager?.RefreshUI();
        }

        private IEnumerator RecoilRoutine()
        {
            if (barrelTransform == null) yield break;
            Vector3 recoilPos = barrelRestLocalPos + Vector3.down * 0.18f;
            float t = 0f;
            while (t < 0.08f)
            {
                t += Time.deltaTime;
                barrelTransform.localPosition = Vector3.Lerp(barrelRestLocalPos, recoilPos, t / 0.08f);
                yield return null;
            }
            t = 0f;
            while (t < 0.12f)
            {
                t += Time.deltaTime;
                barrelTransform.localPosition = Vector3.Lerp(recoilPos, barrelRestLocalPos, t / 0.12f);
                yield return null;
            }
            barrelTransform.localPosition = barrelRestLocalPos;
        }

        private void UpdateActiveShot()
        {
            if (activeShot == null) return;

            int subSteps = 4;
            float subDt = Time.deltaTime / subSteps;
            float r = config.bubbleRadius;

            for (int i = 0; i < subSteps; i++)
            {
                Vector3 pos = activeShot.transform.position + (Vector3)(shotVelocity * subDt);

                if (pos.x <= config.leftWallX + r)
                {
                    pos.x = config.leftWallX + r;
                    shotVelocity.x = Mathf.Abs(shotVelocity.x);
                    audioManager?.PlayBounce();
                }
                else if (pos.x >= config.rightWallX - r)
                {
                    pos.x = config.rightWallX - r;
                    shotVelocity.x = -Mathf.Abs(shotVelocity.x);
                    audioManager?.PlayBounce();
                }

                activeShot.transform.position = pos;

                bool hitCeiling = pos.y + r >= config.topY;
                Collider2D overlap = Physics2D.OverlapCircle(pos, r * 0.92f, aimCollisionMask);
                bool hitBubble = overlap != null && overlap.CompareTag("Bubble");

                if (hitCeiling || hitBubble)
                {
                    Bubble landed = activeShot;
                    activeShot = null;
                    gameManager.OnBubbleLanded(landed);
                    break;
                }
            }
        }
    }
}
