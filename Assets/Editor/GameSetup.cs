#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace BubbleShooter.Editor
{
    /// <summary>
    /// One-click editor builder: Tools > Setup Bubble Game
    /// Creates sprites, URP Bloom profile, prefabs, scene, UI Canvas,
    /// wires all serialized references, and configures Build Settings.
    /// </summary>
    public static class GameSetup
    {
        private const string ScenesDir = "Assets/Scenes";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string SpritesDir = "Assets/Sprites";
        private const string MaterialsDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";
        private const string LevelsDir = "Assets/Settings/Levels";

        [MenuItem("Tools/Setup Bubble Game")]
        public static void SetupBubbleGame()
        {
            EnsureFolders();
            EnsureTag("Wall");
            EnsureTag("Bubble");

            // 1. Generate procedural sprites
            Sprite bubbleSprite = CreateGlossyBubbleSprite($"{SpritesDir}/GlossyBubble.png");
            Sprite squareSprite = CreateSolidSquareSprite($"{SpritesDir}/SquareWhite.png");
            Sprite dottedSprite = CreateDottedLineSprite($"{SpritesDir}/DottedAim.png");

            Sprite[] cbSymbols = new Sprite[]
            {
                CreateSymbolSprite($"{SpritesDir}/Symbol_Circle.png", 0),
                CreateSymbolSprite($"{SpritesDir}/Symbol_Star.png", 1),
                CreateSymbolSprite($"{SpritesDir}/Symbol_Square.png", 2),
                CreateSymbolSprite($"{SpritesDir}/Symbol_Triangle.png", 3),
                CreateSymbolSprite($"{SpritesDir}/Symbol_Diamond.png", 4),
                CreateSymbolSprite($"{SpritesDir}/Symbol_Hex.png", 5)
            };

            Sprite bombSprite = CreateSymbolSprite($"{SpritesDir}/Power_Bomb.png", 0);
            Sprite rainbowSprite = CreateSymbolSprite($"{SpritesDir}/Power_Star.png", 1);
            Sprite lightningSprite = CreateSymbolSprite($"{SpritesDir}/Power_Bolt.png", 4);
            Sprite captureSprite = CreateSymbolSprite($"{SpritesDir}/Power_Capture.png", 0);
            Sprite splashSprite = CreateSymbolSprite($"{SpritesDir}/Power_Splash.png", 5);
            Sprite freezeSprite = CreateSymbolSprite($"{SpritesDir}/Power_Freeze.png", 1);

            Sprite stoneSprite = CreateSymbolSprite($"{SpritesDir}/Obs_Stone.png", 2);
            Sprite lockedSprite = CreateSymbolSprite($"{SpritesDir}/Obs_Locked.png", 4);
            Sprite movingSprite = CreateSymbolSprite($"{SpritesDir}/Obs_Moving.png", 1);
            Sprite bombTrapSprite = CreateSymbolSprite($"{SpritesDir}/Obs_BombTrap.png", 3);

            // 2. Materials, URP Post-Processing & 10 LevelConfig Assets
            Material aimLineMat = CreateAimLineMaterial(dottedSprite);
            VolumeProfile volumeProfile = CreateBloomProfile();
            LevelConfig[] levelConfigs = CreateLevelConfigs();

            // 3. Prefabs
            GameObject bubblePrefabGO = CreateBubblePrefab(bubbleSprite);
            GameObject popParticlesGO = CreatePopParticlesPrefab();
            GameObject floatingTextGO = CreateFloatingTextPrefab();
            GameObject lightningBoltGO = CreateLightningBoltPrefab();
            GameObject shockwaveGO = CreateShockwavePrefab(CreateSymbolSprite($"{SpritesDir}/ShockwaveRing.png", 0));
            GameObject captureSphereGO = CreateCaptureSpherePrefab(bubbleSprite);

            // 4. Create Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera + URP Post Processing
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.035f, 0.05f, 0.10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            camGO.AddComponent<AudioListener>();
            var urpCam = camGO.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            // Optional Cinemachine Impulse Listener if Cinemachine is installed
            TryAddComponentByName(camGO, "Unity.Cinemachine.CinemachineImpulseListener, Unity.Cinemachine");

            // Global Volume (Bloom)
            GameObject volGO = new GameObject("Global Volume");
            Volume vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            // Global Light 2D
            GameObject lightGO = new GameObject("Global Light 2D");
            Light2D globalLight = lightGO.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.0f;

            // Background
            GameObject bgGO = new GameObject("Background");
            SpriteRenderer bgRenderer = bgGO.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = squareSprite;
            bgRenderer.color = new Color(0.04f, 0.06f, 0.14f);
            bgRenderer.sortingOrder = -10;
            bgGO.transform.localScale = new Vector3(14f, 14f, 1f);

            // Playfield Walls & Ceiling
            CreateWall("LeftWall", new Vector3(-5.15f, 0f, 0f), new Vector2(1f, 14f), "Wall");
            CreateWall("RightWall", new Vector3(5.15f, 0f, 0f), new Vector2(1f, 14f), "Wall");
            CreateWall("Ceiling", new Vector3(0f, 4.85f, 0f), new Vector2(12f, 1f), "Untagged");

            // Danger Line
            GameObject dangerGO = new GameObject("DangerLine");
            dangerGO.transform.position = new Vector3(0f, -2.85f, 0f);
            dangerGO.transform.localScale = new Vector3(9.3f, 0.06f, 1f);
            SpriteRenderer dangerRenderer = dangerGO.AddComponent<SpriteRenderer>();
            dangerRenderer.sprite = squareSprite;
            dangerRenderer.color = new Color(0.96f, 0.25f, 0.37f, 0.45f);
            dangerRenderer.sortingOrder = 1;

            // Core Managers
            GameObject managersGO = new GameObject("GameManager");
            GameConfig config = managersGO.AddComponent<GameConfig>();
            GridManager gridManager = managersGO.AddComponent<GridManager>();
            AudioManager audioManager = managersGO.AddComponent<AudioManager>();
            EffectsManager effectsManager = managersGO.AddComponent<EffectsManager>();
            LevelManager levelManager = managersGO.AddComponent<LevelManager>();
            LevelUI levelUI = managersGO.AddComponent<LevelUI>();
            PowerManager powerManager = managersGO.AddComponent<PowerManager>();
            BombPower bombPower = managersGO.AddComponent<BombPower>();
            LightningPower lightningPower = managersGO.AddComponent<LightningPower>();
            CapturePower capturePower = managersGO.AddComponent<CapturePower>();
            RainbowPower rainbowPower = managersGO.AddComponent<RainbowPower>();
            SplashPower splashPower = managersGO.AddComponent<SplashPower>();
            FreezePower freezePower = managersGO.AddComponent<FreezePower>();
            UndoManager undoManager = managersGO.AddComponent<UndoManager>();
            GameManager gameManager = managersGO.AddComponent<GameManager>();

            Component impulseSource = TryAddComponentByName(managersGO, "Unity.Cinemachine.CinemachineImpulseSource, Unity.Cinemachine");

            GameObject gridContainer = new GameObject("GridContainer");

            // Cannon
            GameObject cannonGO = new GameObject("Cannon");
            cannonGO.transform.position = new Vector3(0f, config.cannonY, 0f);
            CannonController cannonController = cannonGO.AddComponent<CannonController>();

            GameObject barrelGO = new GameObject("Barrel");
            barrelGO.transform.SetParent(cannonGO.transform, false);
            SpriteRenderer barrelSprite = barrelGO.AddComponent<SpriteRenderer>();
            barrelSprite.sprite = squareSprite;
            barrelSprite.color = new Color(0.55f, 0.65f, 0.80f);
            barrelSprite.sortingOrder = 3;
            barrelGO.transform.localScale = new Vector3(0.45f, 1.05f, 1f);
            barrelGO.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            GameObject currentAnchor = new GameObject("CurrentAnchor");
            currentAnchor.transform.SetParent(cannonGO.transform, false);

            GameObject nextPreviewGO = new GameObject("NextPreview");
            nextPreviewGO.transform.SetParent(cannonGO.transform, false);
            nextPreviewGO.transform.localPosition = new Vector3(-1.8f, -0.1f, 0f);
            CircleCollider2D nextCol = nextPreviewGO.AddComponent<CircleCollider2D>();
            nextCol.radius = 0.55f;

            LineRenderer aimLine = cannonGO.AddComponent<LineRenderer>();
            aimLine.sharedMaterial = aimLineMat;
            aimLine.textureMode = LineTextureMode.Tile;
            aimLine.startWidth = 0.12f;
            aimLine.endWidth = 0.08f;
            aimLine.sortingOrder = 2;
            aimLine.useWorldSpace = true;

            // UI Canvas & EventSystem
            CreateEventSystem();
            var ui = CreateUICanvas(squareSprite, gameManager, undoManager);

            // Wire GridManager
            WireObject(gridManager, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("bubblePrefab").objectReferenceValue = bubblePrefabGO.GetComponent<Bubble>();
                so.FindProperty("gridContainer").objectReferenceValue = gridContainer.transform;
                so.FindProperty("bombSprite").objectReferenceValue = bombSprite;
                so.FindProperty("rainbowSprite").objectReferenceValue = rainbowSprite;
                so.FindProperty("lightningSprite").objectReferenceValue = lightningSprite;
                so.FindProperty("captureSprite").objectReferenceValue = captureSprite;
                so.FindProperty("splashSprite").objectReferenceValue = splashSprite;
                so.FindProperty("freezeSprite").objectReferenceValue = freezeSprite;
                so.FindProperty("stoneSprite").objectReferenceValue = stoneSprite;
                so.FindProperty("lockedSprite").objectReferenceValue = lockedSprite;
                so.FindProperty("movingSprite").objectReferenceValue = movingSprite;
                so.FindProperty("bombTrapSprite").objectReferenceValue = bombTrapSprite;

                var symProp = so.FindProperty("colorBlindSymbols");
                symProp.arraySize = cbSymbols.Length;
                for (int i = 0; i < cbSymbols.Length; i++)
                {
                    symProp.GetArrayElementAtIndex(i).objectReferenceValue = cbSymbols[i];
                }
            });

            // Wire EffectsManager
            WireObject(effectsManager, so =>
            {
                so.FindProperty("popParticlesPrefab").objectReferenceValue = popParticlesGO.GetComponent<ParticleSystem>();
                so.FindProperty("lightningBoltPrefab").objectReferenceValue = lightningBoltGO.GetComponent<LineRenderer>();
                so.FindProperty("shockwavePrefab").objectReferenceValue = shockwaveGO;
                so.FindProperty("floatingTextPrefab").objectReferenceValue = floatingTextGO.GetComponent<TextMeshPro>();
                so.FindProperty("screenFlashOverlay").objectReferenceValue = ui.screenFlashOverlay;
                so.FindProperty("cameraTransform").objectReferenceValue = camGO.transform;
                if (impulseSource != null)
                {
                    so.FindProperty("cinemachineImpulseSource").objectReferenceValue = impulseSource;
                }
            });

            // Wire CapturePower & PowerManager
            WireObject(capturePower, so =>
            {
                so.FindProperty("captureSpherePrefab").objectReferenceValue = captureSphereGO;
            });

            PowerEffect[] allPowers = { bombPower, lightningPower, capturePower, rainbowPower, splashPower, freezePower };
            WireObject(powerManager, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("chargeUI").objectReferenceValue = ui.powerChargeUI;
                var effProp = so.FindProperty("effects");
                effProp.arraySize = allPowers.Length;
                for (int i = 0; i < allPowers.Length; i++)
                {
                    effProp.GetArrayElementAtIndex(i).objectReferenceValue = allPowers[i];
                }
            });

            // Wire CannonController
            WireObject(cannonController, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("gridManager").objectReferenceValue = gridManager;
                so.FindProperty("gameManager").objectReferenceValue = gameManager;
                so.FindProperty("powerManager").objectReferenceValue = powerManager;
                so.FindProperty("undoManager").objectReferenceValue = undoManager;
                so.FindProperty("audioManager").objectReferenceValue = audioManager;
                so.FindProperty("barrelTransform").objectReferenceValue = barrelGO.transform;
                so.FindProperty("currentAnchor").objectReferenceValue = currentAnchor.transform;
                so.FindProperty("nextAnchor").objectReferenceValue = nextPreviewGO.transform;
                so.FindProperty("nextPreviewCollider").objectReferenceValue = nextCol;
                so.FindProperty("aimLineRenderer").objectReferenceValue = aimLine;
                so.FindProperty("aimCollisionMask").intValue = ~0;
            });

            // Wire LevelManager
            WireObject(levelManager, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                var lvlProp = so.FindProperty("levels");
                lvlProp.arraySize = levelConfigs.Length;
                for (int i = 0; i < levelConfigs.Length; i++)
                {
                    lvlProp.GetArrayElementAtIndex(i).objectReferenceValue = levelConfigs[i];
                }
            });

            // Wire LevelUI
            WireObject(levelUI, so =>
            {
                so.FindProperty("progressRoot").objectReferenceValue = ui.levelProgressRoot;
                so.FindProperty("progressText").objectReferenceValue = ui.levelProgressText;
                so.FindProperty("progressFill").objectReferenceValue = ui.levelProgressFill;

                var btnProp = so.FindProperty("levelButtons");
                btnProp.arraySize = ui.levelButtons.Length;
                for (int i = 0; i < ui.levelButtons.Length; i++)
                {
                    btnProp.GetArrayElementAtIndex(i).objectReferenceValue = ui.levelButtons[i];
                }

                so.FindProperty("levelCompletePanel").objectReferenceValue = ui.levelCompletePanel;
                so.FindProperty("levelCompleteTitle").objectReferenceValue = ui.levelCompleteTitle;
                so.FindProperty("lcScoreText").objectReferenceValue = ui.lcScoreText;
                so.FindProperty("lcTimeText").objectReferenceValue = ui.lcTimeText;
                so.FindProperty("lcBestComboText").objectReferenceValue = ui.lcBestComboText;

                so.FindProperty("youWinPanel").objectReferenceValue = ui.youWinPanel;
                so.FindProperty("winTotalScoreText").objectReferenceValue = ui.winTotalScoreText;
                so.FindProperty("winTotalTimeText").objectReferenceValue = ui.winTotalTimeText;
            });

            // Wire UndoManager
            WireObject(undoManager, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("gameManager").objectReferenceValue = gameManager;
                so.FindProperty("gridManager").objectReferenceValue = gridManager;
                so.FindProperty("cannonController").objectReferenceValue = cannonController;
                so.FindProperty("powerManager").objectReferenceValue = powerManager;
                so.FindProperty("audioManager").objectReferenceValue = audioManager;
                so.FindProperty("undoButtonUI").objectReferenceValue = ui.undoButtonUI;
                so.FindProperty("outOfUndosPopup").objectReferenceValue = ui.outOfUndosPopup;
            });

            // Wire GameManager
            WireObject(gameManager, so =>
            {
                so.FindProperty("config").objectReferenceValue = config;
                so.FindProperty("gridManager").objectReferenceValue = gridManager;
                so.FindProperty("cannonController").objectReferenceValue = cannonController;
                so.FindProperty("audioManager").objectReferenceValue = audioManager;
                so.FindProperty("effectsManager").objectReferenceValue = effectsManager;
                so.FindProperty("levelManager").objectReferenceValue = levelManager;
                so.FindProperty("levelUI").objectReferenceValue = levelUI;
                so.FindProperty("powerManager").objectReferenceValue = powerManager;
                so.FindProperty("undoManager").objectReferenceValue = undoManager;
                so.FindProperty("gameOverUndoButton").objectReferenceValue = ui.gameOverUndoBtn;
                so.FindProperty("backgroundRenderer").objectReferenceValue = bgRenderer;
                so.FindProperty("dangerLineRenderer").objectReferenceValue = dangerRenderer;
                so.FindProperty("iceOverlay").objectReferenceValue = ui.iceOverlay;

                so.FindProperty("scoreText").objectReferenceValue = ui.scoreText;
                so.FindProperty("highScoreText").objectReferenceValue = ui.highScoreText;
                so.FindProperty("comboText").objectReferenceValue = ui.comboText;
                so.FindProperty("rushCounterText").objectReferenceValue = ui.rushCounterText;
                so.FindProperty("pressureMeterRoot").objectReferenceValue = ui.pressureMeterRoot;
                so.FindProperty("pressureFillImage").objectReferenceValue = ui.pressureFillImage;
                so.FindProperty("pressureLabel").objectReferenceValue = ui.pressureLabel;
                so.FindProperty("rushIndicatorRoot").objectReferenceValue = ui.rushIndicatorRoot;
                so.FindProperty("bannerText").objectReferenceValue = ui.bannerText;
                so.FindProperty("muteButtonLabel").objectReferenceValue = ui.muteLabel;

                so.FindProperty("startPanel").objectReferenceValue = ui.startPanel;
                so.FindProperty("pausePanel").objectReferenceValue = ui.pausePanel;
                so.FindProperty("gameOverPanel").objectReferenceValue = ui.gameOverPanel;
                so.FindProperty("finalScoreText").objectReferenceValue = ui.finalScoreText;
                so.FindProperty("bestScoreText").objectReferenceValue = ui.bestScoreText;
                so.FindProperty("timeSurvivedText").objectReferenceValue = ui.timeSurvivedText;
            });

            // Save Scene & Add to Build Settings
            string scenePath = $"{ScenesDir}/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[GameSetup] Bubble Shooter scene, prefabs, sprites, URP Bloom, and Build Settings created at " + scenePath);
        }

        private static void EnsureFolders()
        {
            string[] dirs = { ScenesDir, PrefabsDir, SpritesDir, MaterialsDir, SettingsDir, LevelsDir };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace("\\", "/");
                    string folder = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, folder);
                }
            }
        }

        private static void EnsureTag(string tag)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) return;
            }
            tagsProp.InsertArrayElementAtIndex(0);
            tagsProp.GetArrayElementAtIndex(0).stringValue = tag;
            tagManager.ApplyModifiedProperties();
        }

        private static void WireObject(UnityEngine.Object target, Action<SerializedObject> configure)
        {
            SerializedObject so = new SerializedObject(target);
            configure(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static Component TryAddComponentByName(GameObject go, string assemblyQualifiedName)
        {
            Type t = Type.GetType(assemblyQualifiedName);
            return t != null ? go.AddComponent(t) : null;
        }

        private static void CreateWall(string name, Vector3 pos, Vector2 size, string tag)
        {
            GameObject go = new GameObject(name);
            go.tag = tag;
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static LevelConfig[] CreateLevelConfigs()
        {
            PatternType[] patterns =
            {
                PatternType.HorizontalBands,
                PatternType.StripesWithGaps,
                PatternType.Checkerboard,
                PatternType.HollowPyramid,
                PatternType.DiamondRings,
                PatternType.WaveZigZag,
                PatternType.Spiral,
                PatternType.DualClustersWithTraps,
                PatternType.HeartWithLocks,
                PatternType.BossSymmetry
            };

            int[] colorCounts = { 3, 3, 4, 4, 4, 5, 5, 5, 6, 6 };
            int[] shotsPerDrop = { 6, 6, 5, 5, 5, 4, 4, 4, 3, 3 };
            int[] startRows = { 5, 6, 6, 7, 7, 8, 8, 9, 9, 10 };
            int[] rushCounts = { 3, 3, 4, 4, 4, 5, 5, 5, 6, 6 };
            int[] rowsPerDrop = { 1, 1, 1, 1, 1, 1, 1, 1, 2, 2 };

            LevelConfig[] result = new LevelConfig[10];
            for (int i = 0; i < 10; i++)
            {
                int lvl = i + 1;
                string path = $"{LevelsDir}/Level_{lvl:00}.asset";
                LevelConfig asset = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelConfig>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.levelNumber = lvl;
                asset.scoreTarget = lvl * 50000;
                asset.patternType = patterns[i];
                asset.startingRows = startRows[i];
                asset.colorCount = colorCounts[i];
                asset.shotsPerNewRow = shotsPerDrop[i];
                asset.rowsPerDrop = rowsPerDrop[i];
                asset.rowSlideDuration = Mathf.Lerp(0.28f, 0.16f, i / 9f);
                asset.bubbleFallGravity = Mathf.Lerp(17f, 24f, i / 9f);
                asset.dangerLineY = Mathf.Lerp(-2.95f, -2.45f, i / 9f);
                asset.rushBubblesPerShot = rushCounts[i];
                asset.rushMaxRows = Mathf.Min(5, 4 + i / 5);
                asset.powerUpChance = Mathf.Lerp(0.05f, 0.015f, i / 9f);
                asset.powerChanceMultiplier = Mathf.Lerp(1.3f, 0.55f, i / 9f);

                // Introduce obstacles progressively: L3 Stone, L5 Locked, L7 Moving, L9 BombTrap
                asset.stoneChance = lvl >= 3 ? Mathf.Lerp(0.06f, 0.14f, (lvl - 3) / 7f) : 0f;
                asset.lockedChance = lvl >= 5 ? Mathf.Lerp(0.06f, 0.14f, (lvl - 5) / 5f) : 0f;
                asset.movingChance = lvl >= 7 ? Mathf.Lerp(0.05f, 0.12f, (lvl - 7) / 3f) : 0f;
                asset.bombTrapChance = lvl >= 9 ? (lvl == 9 ? 0.05f : 0.08f) : 0f;

                EditorUtility.SetDirty(asset);
                result[i] = asset;
            }
            return result;
        }

        private static Material CreateAimLineMaterial(Sprite dottedSprite)
        {
            string matPath = $"{MaterialsDir}/DottedAimMat.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                mat.mainTexture = dottedSprite.texture;
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static VolumeProfile CreateBloomProfile()
        {
            string path = $"{SettingsDir}/BubblePostProcess.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.85f;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static GameObject CreateBubblePrefab(Sprite bubbleSprite)
        {
            GameObject root = new GameObject("Bubble");
            root.tag = "Bubble";

            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = bubbleSprite;
            body.sortingOrder = 1;

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.40f;

            GameObject symGO = new GameObject("Symbol");
            symGO.transform.SetParent(root.transform, false);
            symGO.transform.localScale = Vector3.one * 0.55f;
            SpriteRenderer symRenderer = symGO.AddComponent<SpriteRenderer>();
            symRenderer.sortingOrder = 2;
            symRenderer.enabled = false;

            Bubble bubble = root.AddComponent<Bubble>();
            WireObject(bubble, so =>
            {
                so.FindProperty("bodyRenderer").objectReferenceValue = body;
                so.FindProperty("symbolRenderer").objectReferenceValue = symRenderer;
                so.FindProperty("circleCollider").objectReferenceValue = col;
            });

            string path = $"{PrefabsDir}/Bubble.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreatePopParticlesPrefab()
        {
            GameObject go = new GameObject("PopParticles");
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.gravityModifier = 0.6f;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            renderer.sortingOrder = 5;

            string path = $"{PrefabsDir}/PopParticles.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateFloatingTextPrefab()
        {
            GameObject go = new GameObject("FloatingText");
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 10;

            string path = $"{PrefabsDir}/FloatingText.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateLightningBoltPrefab()
        {
            GameObject go = new GameObject("LightningBolt");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            lr.startWidth = 0.14f;
            lr.endWidth = 0.08f;
            lr.startColor = new Color(0.85f, 0.96f, 1f, 1f);
            lr.endColor = new Color(0.98f, 0.90f, 0.25f, 1f);
            lr.sortingOrder = 8;
            lr.useWorldSpace = true;

            string path = $"{PrefabsDir}/LightningBolt.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateShockwavePrefab(Sprite ringSprite)
        {
            GameObject go = new GameObject("ShockwaveRing");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            sr.sortingOrder = 6;

            string path = $"{PrefabsDir}/ShockwaveRing.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateCaptureSpherePrefab(Sprite bubbleSprite)
        {
            GameObject go = new GameObject("CaptureSphere");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bubbleSprite;
            sr.color = new Color(0.45f, 0.88f, 1f, 0.42f);
            sr.sortingOrder = 7;

            string path = $"{PrefabsDir}/CaptureSphere.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void CreateEventSystem()
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            Type inputModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModuleType != null)
            {
                esGO.AddComponent(inputModuleType);
            }
            else
            {
                esGO.AddComponent<StandaloneInputModule>();
            }
        }

        private struct UIRefs
        {
            public TMP_Text scoreText, highScoreText, comboText, rushCounterText, pressureLabel, bannerText, muteLabel;
            public GameObject pressureMeterRoot, rushIndicatorRoot, startPanel, pausePanel, gameOverPanel;
            public Image pressureFillImage;
            public TMP_Text finalScoreText, bestScoreText, timeSurvivedText;

            public GameObject levelProgressRoot, levelCompletePanel, youWinPanel;
            public Image levelProgressFill;
            public TMP_Text levelProgressText, levelCompleteTitle, lcScoreText, lcTimeText, lcBestComboText;
            public TMP_Text winTotalScoreText, winTotalTimeText;
            public Button[] levelButtons;
            public PowerChargeUI powerChargeUI;
            public Image screenFlashOverlay;
            public GameObject iceOverlay;
            public UndoButtonUI undoButtonUI;
            public OutOfUndosPopup outOfUndosPopup;
            public GameObject gameOverUndoBtn;
        }

        private static UIRefs CreateUICanvas(Sprite squareSprite, GameManager gm, UndoManager um)
        {
            UIRefs refs = new UIRefs();

            GameObject canvasGO = new GameObject("UICanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Top HUD
            refs.scoreText = CreateTMP(canvasGO.transform, "ScoreText", "0", 48, new Vector2(0.06f, 0.93f), new Vector2(0.38f, 0.98f), TextAlignmentOptions.Left);
            refs.highScoreText = CreateTMP(canvasGO.transform, "HighScoreText", "0", 48, new Vector2(0.38f, 0.93f), new Vector2(0.68f, 0.98f), TextAlignmentOptions.Left);
            refs.comboText = CreateTMP(canvasGO.transform, "ComboText", "COMBO x1", 32, new Vector2(0.65f, 0.88f), new Vector2(0.96f, 0.92f), TextAlignmentOptions.Right);
            refs.rushCounterText = CreateTMP(canvasGO.transform, "RushCounterText", "RUSH x1", 32, new Vector2(0.38f, 0.88f), new Vector2(0.64f, 0.92f), TextAlignmentOptions.Center);
            refs.rushCounterText.color = new Color(0.96f, 0.45f, 0.71f);
            refs.rushCounterText.gameObject.SetActive(false);

            // Pressure Meter near bottom/status
            refs.pressureMeterRoot = new GameObject("PressureMeter");
            RectTransform pmRect = refs.pressureMeterRoot.AddComponent<RectTransform>();
            pmRect.SetParent(canvasGO.transform, false);
            pmRect.anchorMin = new Vector2(0.05f, 0.88f);
            pmRect.anchorMax = new Vector2(0.36f, 0.92f);
            pmRect.offsetMin = Vector2.zero;
            pmRect.offsetMax = Vector2.zero;

            Image pmBg = refs.pressureMeterRoot.AddComponent<Image>();
            pmBg.sprite = squareSprite;
            pmBg.color = new Color(0.08f, 0.12f, 0.24f, 0.85f);

            GameObject fillGO = new GameObject("Fill");
            RectTransform fillRect = fillGO.AddComponent<RectTransform>();
            fillRect.SetParent(pmRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4, 4);
            fillRect.offsetMax = new Vector2(-4, -4);
            refs.pressureFillImage = fillGO.AddComponent<Image>();
            refs.pressureFillImage.sprite = squareSprite;
            refs.pressureFillImage.type = Image.Type.Filled;
            refs.pressureFillImage.fillMethod = Image.FillMethod.Horizontal;
            refs.pressureFillImage.color = new Color(0.98f, 0.45f, 0.09f);

            refs.pressureLabel = CreateTMP(pmRect, "PressureLabel", "PRESSURE 0/5", 22, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);

            // Rush Indicator
            refs.rushIndicatorRoot = new GameObject("RushIndicator");
            RectTransform riRect = refs.rushIndicatorRoot.AddComponent<RectTransform>();
            riRect.SetParent(canvasGO.transform, false);
            riRect.anchorMin = new Vector2(0.05f, 0.88f);
            riRect.anchorMax = new Vector2(0.36f, 0.92f);
            riRect.offsetMin = Vector2.zero;
            riRect.offsetMax = Vector2.zero;
            Image riBg = riRect.gameObject.AddComponent<Image>();
            riBg.sprite = squareSprite;
            riBg.color = new Color(0.66f, 0.18f, 0.48f, 0.9f);
            CreateTMP(riRect, "RushLabel", "RUSH 2x PTS", 24, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            refs.rushIndicatorRoot.SetActive(false);

            // Ice Overlay (active during Freeze power)
            refs.iceOverlay = CreateOverlayPanel(canvasGO.transform, "IceOverlay", squareSprite);
            refs.iceOverlay.GetComponent<Image>().color = new Color(0.45f, 0.85f, 1f, 0.16f);
            refs.iceOverlay.GetComponent<Image>().raycastTarget = false;

            // Screen Flash Overlay (Lightning / big impacts)
            GameObject flashGO = CreateOverlayPanel(canvasGO.transform, "ScreenFlashOverlay", squareSprite);
            refs.screenFlashOverlay = flashGO.GetComponent<Image>();
            refs.screenFlashOverlay.raycastTarget = false;

            // Power Charge Meter near the cannon (bottom-right)
            GameObject chargeGO = new GameObject("PowerChargeMeter");
            RectTransform cgRect = chargeGO.AddComponent<RectTransform>();
            cgRect.SetParent(canvasGO.transform, false);
            cgRect.anchorMin = new Vector2(0.64f, 0.045f);
            cgRect.anchorMax = new Vector2(0.95f, 0.085f);
            cgRect.offsetMin = Vector2.zero;
            cgRect.offsetMax = Vector2.zero;

            Image cgBg = chargeGO.AddComponent<Image>();
            cgBg.sprite = squareSprite;
            cgBg.color = new Color(0.08f, 0.12f, 0.24f, 0.88f);

            GameObject cgFillGO = new GameObject("Fill");
            RectTransform cgFillRect = cgFillGO.AddComponent<RectTransform>();
            cgFillRect.SetParent(cgRect, false);
            cgFillRect.anchorMin = Vector2.zero;
            cgFillRect.anchorMax = Vector2.one;
            cgFillRect.offsetMin = new Vector2(4, 4);
            cgFillRect.offsetMax = new Vector2(-4, -4);
            Image cgFill = cgFillGO.AddComponent<Image>();
            cgFill.sprite = squareSprite;
            cgFill.type = Image.Type.Filled;
            cgFill.fillMethod = Image.FillMethod.Horizontal;
            cgFill.fillAmount = 0f;

            TMP_Text cgLabel = CreateTMP(cgRect, "ChargeLabel", "POWER 0%", 20, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            refs.powerChargeUI = chargeGO.AddComponent<PowerChargeUI>();
            WireObject(refs.powerChargeUI, so =>
            {
                so.FindProperty("fillImage").objectReferenceValue = cgFill;
                so.FindProperty("labelText").objectReferenceValue = cgLabel;
            });

            // Undo Button near cannon (bottom-left, easy to reach on mobile)
            Button undoBtn = CreateButton(canvasGO.transform, "UndoBtn", "Undo (10)", new Vector2(0.05f, 0.045f), new Vector2(0.32f, 0.092f), squareSprite, um.RequestUndo);
            refs.undoButtonUI = undoBtn.gameObject.AddComponent<UndoButtonUI>();
            WireObject(refs.undoButtonUI, so =>
            {
                so.FindProperty("button").objectReferenceValue = undoBtn;
                so.FindProperty("labelText").objectReferenceValue = undoBtn.GetComponentInChildren<TMP_Text>();
                so.FindProperty("backgroundImage").objectReferenceValue = undoBtn.GetComponent<Image>();
            });

            // Out of Undos Ad Placeholder Popup
            GameObject adPopupGO = CreateOverlayPanel(canvasGO.transform, "OutOfUndosPopup", squareSprite);
            TMP_Text adMsg = CreateTMP(adPopupGO.transform, "Message", "Out of undos.\nWatch an ad to get 3 more?", 40, new Vector2(0.12f, 0.50f), new Vector2(0.88f, 0.66f), TextAlignmentOptions.Center);
            Button watchAdBtn = CreateButton(adPopupGO.transform, "WatchAdBtn", "Watch Ad", new Vector2(0.18f, 0.36f), new Vector2(0.48f, 0.45f), squareSprite, () => { });
            Button cancelAdBtn = CreateButton(adPopupGO.transform, "CancelAdBtn", "Cancel", new Vector2(0.52f, 0.36f), new Vector2(0.82f, 0.45f), squareSprite, () => { });
            refs.outOfUndosPopup = adPopupGO.AddComponent<OutOfUndosPopup>();
            WireObject(refs.outOfUndosPopup, so =>
            {
                so.FindProperty("rootPanel").objectReferenceValue = adPopupGO;
                so.FindProperty("messageText").objectReferenceValue = adMsg;
                so.FindProperty("watchAdButton").objectReferenceValue = watchAdBtn;
                so.FindProperty("cancelButton").objectReferenceValue = cancelAdBtn;
            });

            // Banner
            refs.bannerText = CreateTMP(canvasGO.transform, "BannerText", "BOARD CLEARED!\nRUSH MODE", 56, new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.60f), TextAlignmentOptions.Center);
            refs.bannerText.color = new Color(1f, 0.85f, 0.2f);
            refs.bannerText.gameObject.SetActive(false);

            // Top-right Controls
            CreateButton(canvasGO.transform, "ColorBlindBtn", "CB", new Vector2(0.68f, 0.93f), new Vector2(0.77f, 0.98f), squareSprite, gm.ToggleColorBlind);
            var muteBtn = CreateButton(canvasGO.transform, "MuteBtn", "SOUND", new Vector2(0.78f, 0.93f), new Vector2(0.87f, 0.98f), squareSprite, gm.ToggleMute);
            refs.muteLabel = muteBtn.GetComponentInChildren<TMP_Text>();
            CreateButton(canvasGO.transform, "PauseBtn", "||", new Vector2(0.88f, 0.93f), new Vector2(0.96f, 0.98f), squareSprite, gm.TogglePause);

            // Top Level Progress Bar
            refs.levelProgressRoot = new GameObject("LevelProgressBar");
            RectTransform lpRect = refs.levelProgressRoot.AddComponent<RectTransform>();
            lpRect.SetParent(canvasGO.transform, false);
            lpRect.anchorMin = new Vector2(0.05f, 0.835f);
            lpRect.anchorMax = new Vector2(0.95f, 0.872f);
            lpRect.offsetMin = Vector2.zero;
            lpRect.offsetMax = Vector2.zero;
            Image lpBg = refs.levelProgressRoot.AddComponent<Image>();
            lpBg.sprite = squareSprite;
            lpBg.color = new Color(0.08f, 0.12f, 0.24f, 0.88f);

            GameObject lpFillGO = new GameObject("Fill");
            RectTransform lpFillRect = lpFillGO.AddComponent<RectTransform>();
            lpFillRect.SetParent(lpRect, false);
            lpFillRect.anchorMin = Vector2.zero;
            lpFillRect.anchorMax = Vector2.one;
            lpFillRect.offsetMin = new Vector2(4, 4);
            lpFillRect.offsetMax = new Vector2(-4, -4);
            refs.levelProgressFill = lpFillGO.AddComponent<Image>();
            refs.levelProgressFill.sprite = squareSprite;
            refs.levelProgressFill.type = Image.Type.Filled;
            refs.levelProgressFill.fillMethod = Image.FillMethod.Horizontal;
            refs.levelProgressFill.color = new Color(0.22f, 0.74f, 0.97f);
            refs.levelProgressText = CreateTMP(lpRect, "ProgressText", "Level 1 | 0 / 50,000", 24, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);

            // Start Panel with Level Select (1-10)
            refs.startPanel = CreateOverlayPanel(canvasGO.transform, "StartPanel", squareSprite);
            CreateTMP(refs.startPanel.transform, "Title", "NEBULA POP", 78, new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.86f), TextAlignmentOptions.Center);
            CreateTMP(refs.startPanel.transform, "SelectLabel", "SELECT LEVEL", 30, new Vector2(0.1f, 0.66f), new Vector2(0.9f, 0.72f), TextAlignmentOptions.Center);

            refs.levelButtons = new Button[10];
            for (int i = 0; i < 10; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float xMin = 0.10f + col * 0.165f;
                float xMax = xMin + 0.145f;
                float yMax = 0.64f - row * 0.10f;
                float yMin = yMax - 0.08f;

                int lvlNum = i + 1;
                GameObject btnGO = new GameObject($"LevelBtn_{lvlNum}");
                RectTransform rt = btnGO.AddComponent<RectTransform>();
                rt.SetParent(refs.startPanel.transform, false);
                rt.anchorMin = new Vector2(xMin, yMin);
                rt.anchorMax = new Vector2(xMax, yMax);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Image img = btnGO.AddComponent<Image>();
                img.sprite = squareSprite;
                img.color = new Color(0.22f, 0.55f, 0.96f, 1f);

                Button btn = btnGO.AddComponent<Button>();
                UnityEventTools.AddIntPersistentListener(btn.onClick, gm.StartLevel, lvlNum);
                CreateTMP(rt, "Label", $"{lvlNum}", 32, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
                refs.levelButtons[i] = btn;
            }

            CreateButton(refs.startPanel.transform, "PlayBtn", "PLAY LEVEL 1", new Vector2(0.28f, 0.31f), new Vector2(0.72f, 0.40f), squareSprite, gm.StartNewGame);

            // Level Complete Panel
            refs.levelCompletePanel = CreateOverlayPanel(canvasGO.transform, "LevelCompletePanel", squareSprite);
            refs.levelCompleteTitle = CreateTMP(refs.levelCompletePanel.transform, "LCTitle", "LEVEL 1 COMPLETE!", 58, new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.74f), TextAlignmentOptions.Center);
            refs.lcScoreText = CreateTMP(refs.levelCompletePanel.transform, "LCScore", "Score: 0", 40, new Vector2(0.15f, 0.54f), new Vector2(0.85f, 0.60f), TextAlignmentOptions.Center);
            refs.lcTimeText = CreateTMP(refs.levelCompletePanel.transform, "LCTime", "Time: 0:00", 38, new Vector2(0.15f, 0.47f), new Vector2(0.85f, 0.53f), TextAlignmentOptions.Center);
            refs.lcBestComboText = CreateTMP(refs.levelCompletePanel.transform, "LCCombo", "Best Combo: x1", 38, new Vector2(0.15f, 0.40f), new Vector2(0.85f, 0.46f), TextAlignmentOptions.Center);
            CreateButton(refs.levelCompletePanel.transform, "NextLevelBtn", "NEXT LEVEL", new Vector2(0.26f, 0.27f), new Vector2(0.74f, 0.36f), squareSprite, gm.NextLevel);

            // You Win Panel (After Level 10)
            refs.youWinPanel = CreateOverlayPanel(canvasGO.transform, "YouWinPanel", squareSprite);
            CreateTMP(refs.youWinPanel.transform, "WinTitle", "YOU WIN!", 78, new Vector2(0.1f, 0.65f), new Vector2(0.9f, 0.76f), TextAlignmentOptions.Center);
            refs.winTotalScoreText = CreateTMP(refs.youWinPanel.transform, "WinScore", "Total Score: 500,000", 42, new Vector2(0.12f, 0.54f), new Vector2(0.88f, 0.61f), TextAlignmentOptions.Center);
            refs.winTotalTimeText = CreateTMP(refs.youWinPanel.transform, "WinTime", "Total Time: 0:00", 40, new Vector2(0.12f, 0.47f), new Vector2(0.88f, 0.53f), TextAlignmentOptions.Center);
            CreateButton(refs.youWinPanel.transform, "EndlessBtn", "ENDLESS MODE", new Vector2(0.24f, 0.34f), new Vector2(0.76f, 0.43f), squareSprite, gm.ContinueInEndlessMode);
            CreateButton(refs.youWinPanel.transform, "RestartWinBtn", "RESTART", new Vector2(0.24f, 0.23f), new Vector2(0.76f, 0.31f), squareSprite, gm.StartNewGame);

            // Pause Panel
            refs.pausePanel = CreateOverlayPanel(canvasGO.transform, "PausePanel", squareSprite);
            CreateTMP(refs.pausePanel.transform, "PausedTitle", "PAUSED", 74, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.70f), TextAlignmentOptions.Center);
            CreateButton(refs.pausePanel.transform, "ResumeBtn", "RESUME", new Vector2(0.28f, 0.44f), new Vector2(0.72f, 0.52f), squareSprite, gm.TogglePause);
            CreateButton(refs.pausePanel.transform, "RestartPauseBtn", "RESTART", new Vector2(0.28f, 0.33f), new Vector2(0.72f, 0.41f), squareSprite, gm.StartNewGame);

            // Game Over Panel
            refs.gameOverPanel = CreateOverlayPanel(canvasGO.transform, "GameOverPanel", squareSprite);
            CreateTMP(refs.gameOverPanel.transform, "GameOverTitle", "GAME OVER", 72, new Vector2(0.1f, 0.64f), new Vector2(0.9f, 0.74f), TextAlignmentOptions.Center);
            refs.finalScoreText = CreateTMP(refs.gameOverPanel.transform, "FinalScore", "0", 48, new Vector2(0.15f, 0.54f), new Vector2(0.85f, 0.61f), TextAlignmentOptions.Center);
            refs.bestScoreText = CreateTMP(refs.gameOverPanel.transform, "BestScore", "0", 42, new Vector2(0.15f, 0.47f), new Vector2(0.85f, 0.53f), TextAlignmentOptions.Center);
            refs.timeSurvivedText = CreateTMP(refs.gameOverPanel.transform, "TimeSurvived", "0:00", 42, new Vector2(0.15f, 0.40f), new Vector2(0.85f, 0.46f), TextAlignmentOptions.Center);
            Button goUndoBtn = CreateButton(refs.gameOverPanel.transform, "UndoLastMoveBtn", "UNDO LAST MOVE", new Vector2(0.24f, 0.28f), new Vector2(0.76f, 0.36f), squareSprite, um.RequestUndo);
            refs.gameOverUndoBtn = goUndoBtn.gameObject;
            CreateButton(refs.gameOverPanel.transform, "RestartBtn", "PLAY AGAIN", new Vector2(0.28f, 0.17f), new Vector2(0.72f, 0.25f), squareSprite, gm.StartNewGame);

            return refs;
        }

        private static GameObject CreateOverlayPanel(Transform parent, string name, Sprite bgSprite)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = new Color(0.03f, 0.05f, 0.11f, 0.84f);
            go.SetActive(false);
            return go;
        }

        private static TMP_Text CreateTMP(Transform parent, string name, string text, float size, Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = Color.white;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Sprite bgSprite, UnityEngine.Events.UnityAction action)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = new Color(0.22f, 0.55f, 0.96f, 1f);

            Button btn = go.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, action);

            CreateTMP(rt, "Label", label, 28, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            return btn;
        }

        private static Sprite SaveTextureAsSprite(string assetPath, Texture2D tex)
        {
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite CreateGlossyBubbleSprite(string path)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float radius = size * 0.47f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / radius;
                    float dy = (y - center) / radius;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float shade = Mathf.Lerp(1.0f, 0.55f, dist * dist);
                    float hx = (dx + 0.34f) / 0.28f;
                    float hy = (dy - 0.34f) / 0.18f;
                    float highlight = Mathf.Exp(-(hx * hx + hy * hy) * 1.4f) * 0.65f;
                    float rim = Mathf.SmoothStep(0.82f, 1.0f, dist) * 0.25f;

                    float v = Mathf.Clamp01(shade + highlight + rim);
                    float alpha = Mathf.Clamp01((1f - dist) * 18f);
                    tex.SetPixel(x, y, new Color(v, v, v, alpha));
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(path, tex);
        }

        private static Sprite CreateSolidSquareSprite(string path)
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16 * 16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return SaveTextureAsSprite(path, tex);
        }

        private static Sprite CreateDottedLineSprite(string path)
        {
            int w = 32, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - 16f) / 6f;
                    float dy = (y - 8f) / 6f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d <= 1f ? Mathf.Clamp01((1f - d) * 4f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return SaveTextureAsSprite(path, tex);
        }

        private static Sprite CreateSymbolSprite(string path, int kind)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = size * 0.34f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / r;
                    float dy = (y - c) / r;
                    bool on = false;

                    switch (kind)
                    {
                        case 0: // Circle ring
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            on = d >= 0.55f && d <= 0.95f;
                            break;
                        case 1: // Star / Cross
                            on = (Mathf.Abs(dx) < 0.25f && Mathf.Abs(dy) < 0.95f) ||
                                 (Mathf.Abs(dy) < 0.25f && Mathf.Abs(dx) < 0.95f);
                            break;
                        case 2: // Square
                            on = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) <= 0.8f &&
                                 Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) >= 0.48f;
                            break;
                        case 3: // Triangle
                            on = dy >= -0.7f && dy <= 0.8f && Mathf.Abs(dx) <= (0.8f - dy) * 0.6f;
                            break;
                        case 4: // Diamond
                            on = Mathf.Abs(dx) + Mathf.Abs(dy) <= 0.95f && Mathf.Abs(dx) + Mathf.Abs(dy) >= 0.55f;
                            break;
                        default: // Hexagon
                            on = Mathf.Max(Mathf.Abs(dx) * 0.866f + Mathf.Abs(dy) * 0.5f, Mathf.Abs(dy)) <= 0.85f;
                            break;
                    }

                    tex.SetPixel(x, y, on ? Color.white : Color.clear);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(path, tex);
        }
    }
}
#endif
