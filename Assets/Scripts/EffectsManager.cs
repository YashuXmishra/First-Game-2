using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BubbleShooter
{
    /// <summary>
    /// Handles object-pooled ParticleSystem bursts, pooled jagged LineRenderer lightning bolts,
    /// shockwave rings, screen flash, slow-motion juice, TextMeshPro floating "+score" popups,
    /// and Cinemachine Impulse screen shake.
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        [SerializeField] private ParticleSystem popParticlesPrefab;
        [SerializeField] private LineRenderer lightningBoltPrefab;
        [SerializeField] private GameObject shockwavePrefab;
        [SerializeField] private TextMeshPro floatingTextPrefab;
        [SerializeField] private Image screenFlashOverlay;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Component cinemachineImpulseSource;

        private MethodInfo generateImpulseMethod;
        private readonly Queue<ParticleSystem> particlePool = new Queue<ParticleSystem>();
        private readonly Queue<LineRenderer> boltPool = new Queue<LineRenderer>();
        private Coroutine slowMoCoroutine;
        private Coroutine flashCoroutine;

        private void Awake()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cinemachineImpulseSource != null)
            {
                generateImpulseMethod = cinemachineImpulseSource.GetType().GetMethod(
                    "GenerateImpulse",
                    new[] { typeof(float) }
                ) ?? cinemachineImpulseSource.GetType().GetMethod("GenerateImpulse", Type.EmptyTypes);
            }
        }

        public void SpawnPopBurst(Vector3 position, Color color, int count = 14)
        {
            if (popParticlesPrefab == null) return;

            ParticleSystem ps = particlePool.Count > 0
                ? particlePool.Dequeue()
                : Instantiate(popParticlesPrefab);

            ps.gameObject.SetActive(true);
            ps.transform.position = position;
            var main = ps.main;
            main.startColor = color;
            ps.Emit(count);
            StartCoroutine(ReturnParticleRoutine(ps, main.duration + main.startLifetime.constantMax + 0.1f));
        }

        private IEnumerator ReturnParticleRoutine(ParticleSystem ps, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (ps == null) yield break;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);
            particlePool.Enqueue(ps);
        }

        public void SpawnJaggedBolt(Vector3 start, Vector3 end, float duration)
        {
            if (lightningBoltPrefab == null) return;

            LineRenderer lr = boltPool.Count > 0
                ? boltPool.Dequeue()
                : Instantiate(lightningBoltPrefab);

            lr.gameObject.SetActive(true);
            StartCoroutine(AnimateBoltRoutine(lr, start, end, duration));
        }

        private IEnumerator AnimateBoltRoutine(LineRenderer lr, Vector3 start, Vector3 end, float duration)
        {
            const int segments = 8;
            lr.positionCount = segments + 1;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                Vector3 dir = end - start;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;

                lr.SetPosition(0, start);
                for (int i = 1; i < segments; i++)
                {
                    float t = (float)i / segments;
                    float jitter = UnityEngine.Random.Range(-0.32f, 0.32f);
                    lr.SetPosition(i, Vector3.Lerp(start, end, t) + perp * jitter);
                }
                lr.SetPosition(segments, end);
                yield return new WaitForSecondsRealtime(0.035f);
                elapsed += 0.035f;
            }

            lr.gameObject.SetActive(false);
            boltPool.Enqueue(lr);
        }

        public void SpawnShockwave(Vector3 position, float maxRadius, Color color)
        {
            if (shockwavePrefab == null) return;
            GameObject ring = Instantiate(shockwavePrefab, position, Quaternion.identity);
            StartCoroutine(ShockwaveRoutine(ring, maxRadius, color));
        }

        private IEnumerator ShockwaveRoutine(GameObject ring, float maxRadius, Color color)
        {
            SpriteRenderer sr = ring.GetComponent<SpriteRenderer>();
            float duration = 0.32f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float diameter = Mathf.Lerp(0.4f, maxRadius * 2f, 1f - Mathf.Pow(1f - t, 2f));
                ring.transform.localScale = new Vector3(diameter, diameter, 1f);
                if (sr != null) sr.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            Destroy(ring);
        }

        public void TriggerScreenFlash(Color color, float duration)
        {
            if (screenFlashOverlay == null) return;
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(ScreenFlashRoutine(color, duration));
        }

        private IEnumerator ScreenFlashRoutine(Color color, float duration)
        {
            screenFlashOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(color.a, 0f, elapsed / duration);
                screenFlashOverlay.color = new Color(color.r, color.g, color.b, a);
                yield return null;
            }
            screenFlashOverlay.gameObject.SetActive(false);
        }

        public void TriggerSlowMotion(float duration, float scale)
        {
            if (slowMoCoroutine != null) StopCoroutine(slowMoCoroutine);
            slowMoCoroutine = StartCoroutine(SlowMotionRoutine(duration, scale));
        }

        private IEnumerator SlowMotionRoutine(float duration, float scale)
        {
            Time.timeScale = Mathf.Clamp(scale, 0.1f, 1f);
            yield return new WaitForSecondsRealtime(duration * 0.5f);

            float returnDur = duration * 0.5f;
            float elapsed = 0f;
            while (elapsed < returnDur)
            {
                elapsed += Time.unscaledDeltaTime;
                if (Time.timeScale > 0f)
                {
                    Time.timeScale = Mathf.Lerp(scale, 1f, elapsed / returnDur);
                }
                yield return null;
            }
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            slowMoCoroutine = null;
        }

        public void SpawnFloatingScore(Vector3 position, string text, Color color, float fontSize = 4.2f)
        {
            if (floatingTextPrefab == null) return;

            TextMeshPro tmp = Instantiate(floatingTextPrefab, position, Quaternion.identity);
            tmp.text = text;
            tmp.color = color;
            tmp.fontSize = fontSize;
            StartCoroutine(FloatAndFadeRoutine(tmp));
        }

        private IEnumerator FloatAndFadeRoutine(TextMeshPro tmp)
        {
            float duration = 0.85f;
            float elapsed = 0f;
            Vector3 startPos = tmp.transform.position;
            Color startColor = tmp.color;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                tmp.transform.position = startPos + Vector3.up * (1.1f * t);
                float scale = t < 0.2f ? Mathf.Lerp(0.7f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 1f, (t - 0.2f) / 0.8f);
                tmp.transform.localScale = Vector3.one * scale;
                tmp.color = new Color(startColor.r, startColor.g, startColor.b, 1f - t);
                yield return null;
            }

            Destroy(tmp.gameObject);
        }

        public void TriggerShake(float intensity = 0.25f)
        {
            if (cinemachineImpulseSource != null && generateImpulseMethod != null)
            {
                ParameterInfo[] p = generateImpulseMethod.GetParameters();
                if (p.Length == 1)
                    generateImpulseMethod.Invoke(cinemachineImpulseSource, new object[] { intensity });
                else
                    generateImpulseMethod.Invoke(cinemachineImpulseSource, null);
                return;
            }

            if (cameraTransform != null)
            {
                StartCoroutine(FallbackShakeRoutine(0.22f, intensity * 0.45f));
            }
        }

        private IEnumerator FallbackShakeRoutine(float duration, float magnitude)
        {
            Vector3 origin = cameraTransform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - (elapsed / duration);
                Vector2 offset = UnityEngine.Random.insideUnitCircle * (magnitude * damper);
                cameraTransform.localPosition = new Vector3(origin.x + offset.x, origin.y + offset.y, origin.z);
                yield return null;
            }

            cameraTransform.localPosition = origin;
        }
    }
}
