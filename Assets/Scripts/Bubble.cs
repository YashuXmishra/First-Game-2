using System.Collections;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Represents a single bubble in the grid, in flight, or falling as a detached cluster.
    /// Supports PowerType visuals (pulse/sparkle), ObstacleType durability/motion, and Freeze state.
    /// </summary>
    public class Bubble : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer symbolRenderer;
        [SerializeField] private CircleCollider2D circleCollider;

        public BubbleColor ColorType { get; private set; }
        public PowerType Power { get; private set; }
        public ObstacleType Obstacle { get; private set; }
        public int HitPoints { get; private set; } = 1;
        public int Row { get; set; } = -1;
        public int Col { get; set; } = -1;
        public bool IsFrozen { get; set; }
        public float MovePhase { get => movePhase; set => movePhase = value; }

        private bool isFalling;
        private Vector2 fallVelocity;
        private float fallSpin;
        private float fallGravity = 18f;
        private float rainbowHue;
        private Vector3 restWorldPos;
        private float movePhase;
        private bool hasRestPos;
        private Color baseTint;

        public void Initialize(
            BubbleColor color,
            PowerType power,
            Color tint,
            Sprite symbolSprite,
            bool colorBlindActive,
            ObstacleType obstacle = ObstacleType.None,
            float gravity = 18f)
        {
            ColorType = color;
            Power = power;
            Obstacle = obstacle;
            HitPoints = obstacle == ObstacleType.Stone ? 2 : 1;
            fallGravity = gravity;
            isFalling = false;
            hasRestPos = false;
            movePhase = Random.Range(0f, Mathf.PI * 2f);

            baseTint = GetInitialTint(power, obstacle, tint);
            if (bodyRenderer != null) bodyRenderer.color = baseTint;

            UpdateSymbol(symbolSprite, colorBlindActive);
        }

        private static Color GetInitialTint(PowerType power, ObstacleType obstacle, Color fallback)
        {
            if (obstacle == ObstacleType.Stone) return new Color(0.45f, 0.48f, 0.54f);
            if (obstacle == ObstacleType.BombTrap) return new Color(0.55f, 0.10f, 0.14f);

            switch (power)
            {
                case PowerType.Bomb: return new Color(0.18f, 0.22f, 0.30f);
                case PowerType.Lightning: return new Color(0.98f, 0.85f, 0.20f);
                case PowerType.Capture: return new Color(0.35f, 0.85f, 1.0f);
                case PowerType.Splash: return new Color(0.30f, 0.95f, 0.60f);
                case PowerType.Freeze: return new Color(0.60f, 0.92f, 1.0f);
                default: return fallback;
            }
        }

        public void SetColor(BubbleColor newColor, Color tint, Sprite symbolSprite, bool colorBlindActive)
        {
            ColorType = newColor;
            baseTint = tint;
            if (bodyRenderer != null) bodyRenderer.color = tint;
            UpdateSymbol(symbolSprite, colorBlindActive);
        }

        public void SetGridWorldPos(Vector3 pos)
        {
            transform.position = pos;
            restWorldPos = pos;
            hasRestPos = true;
        }

        public bool ApplyHitDamage(Color crackedTint)
        {
            if (Obstacle != ObstacleType.Stone) return true;
            HitPoints--;
            if (HitPoints <= 0) return true;

            baseTint = crackedTint;
            if (bodyRenderer != null) bodyRenderer.color = crackedTint;
            return false;
        }

        public void RestoreDurability(int hp, Color crackedTint)
        {
            HitPoints = hp;
            if (Obstacle == ObstacleType.Stone && hp == 1)
            {
                baseTint = crackedTint;
                if (bodyRenderer != null) bodyRenderer.color = crackedTint;
            }
        }

        public void PlayUndoReturnAnimation(Vector3 fromPos, Vector3 targetPos, float duration)
        {
            StartCoroutine(UndoReturnRoutine(fromPos, targetPos, duration));
        }

        private IEnumerator UndoReturnRoutine(Vector3 fromPos, Vector3 targetPos, float duration)
        {
            float elapsed = 0f;
            transform.position = fromPos;
            transform.localScale = Vector3.one * 0.4f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                transform.position = Vector3.Lerp(fromPos, targetPos, ease);
                transform.localScale = Vector3.Lerp(Vector3.one * 0.4f, Vector3.one, ease);
                yield return null;
            }
            transform.position = targetPos;
            transform.localScale = Vector3.one;
        }

        public void FlashWhite(float duration)
        {
            StartCoroutine(FlashWhiteRoutine(duration));
        }

        private IEnumerator FlashWhiteRoutine(float duration)
        {
            if (bodyRenderer == null) yield break;
            bodyRenderer.color = Color.white;
            yield return new WaitForSeconds(duration);
            if (bodyRenderer != null) bodyRenderer.color = baseTint;
        }

        public void PushOutward(Vector2 offset)
        {
            StartCoroutine(PushRoutine(offset));
        }

        private IEnumerator PushRoutine(Vector2 offset)
        {
            if (!hasRestPos) yield break;
            Vector3 pushed = restWorldPos + (Vector3)offset;
            transform.position = pushed;
            yield return new WaitForSeconds(0.08f);
            if (!isFalling) transform.position = restWorldPos;
        }

        public void UpdateSymbol(Sprite symbolSprite, bool colorBlindActive)
        {
            if (symbolRenderer == null) return;

            bool show = Power != PowerType.None || Obstacle != ObstacleType.None || colorBlindActive;
            symbolRenderer.enabled = show && symbolSprite != null;
            if (symbolRenderer.enabled)
            {
                symbolRenderer.sprite = symbolSprite;
                symbolRenderer.color = (Power == PowerType.None && Obstacle == ObstacleType.None)
                    ? new Color(1f, 1f, 1f, 0.92f)
                    : Color.white;
            }
        }

        public void SetColliderEnabled(bool enabled)
        {
            if (circleCollider != null) circleCollider.enabled = enabled;
        }

        public void PlaySpawnAnimation(float duration)
        {
            StartCoroutine(SpawnAnimRoutine(duration));
        }

        private IEnumerator SpawnAnimRoutine(float duration)
        {
            Vector3 targetScale = Vector3.one;
            float elapsed = 0f;
            transform.localScale = Vector3.one * 0.25f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                transform.localScale = Vector3.Lerp(Vector3.one * 0.25f, targetScale, ease);
                yield return null;
            }

            transform.localScale = targetScale;
        }

        public void StartFalling()
        {
            isFalling = true;
            SetColliderEnabled(false);
            fallVelocity = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.2f, 2.6f));
            fallSpin = Random.Range(-220f, 220f);
        }

        private void Update()
        {
            // Power bubbles pulse and sparkle in the cannon and in the grid
            if (Power != PowerType.None && !isFalling)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;
                transform.localScale = Vector3.one * pulse;

                if (Power == PowerType.Rainbow && bodyRenderer != null)
                {
                    rainbowHue = (rainbowHue + Time.deltaTime * 0.55f) % 1f;
                    baseTint = Color.HSVToRGB(rainbowHue, 0.85f, 0.95f);
                    bodyRenderer.color = baseTint;
                }
            }

            if (Obstacle == ObstacleType.Moving && !isFalling && !IsFrozen && hasRestPos)
            {
                movePhase += Time.deltaTime * 2.2f;
                transform.position = restWorldPos + Vector3.right * (Mathf.Sin(movePhase) * 0.22f);
            }

            if (!isFalling) return;

            fallVelocity.y -= fallGravity * Time.deltaTime;
            transform.position += (Vector3)(fallVelocity * Time.deltaTime);
            transform.Rotate(0f, 0f, fallSpin * Time.deltaTime);

            if (transform.position.y < -7f)
            {
                Destroy(gameObject);
            }
        }
    }
}
