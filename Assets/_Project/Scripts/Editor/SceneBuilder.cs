using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StackReplica.Editor
{
    /// <summary>
    /// One-click generator for Assets/_Project/Scenes/Game.unity, StackSettings.asset,
    /// Block.mat, Ring.mat and Build Settings registration.
    /// </summary>
    public static class SceneBuilder
    {
        const string SettingsPath = "Assets/_Project/Data/StackSettings.asset";
        const string LevelConfigPath = "Assets/_Project/Data/LevelConfig.asset";
        const string AdsConfigPath = "Assets/_Project/Data/AdsConfig.asset";
        const string UISkinPath = "Assets/_Project/Data/UISkin.asset";
        const string PurpleRockPath = "Assets/_Project/Game GUI Vol1/PurpleRock/PNG/";
        const string BlockMatPath = "Assets/_Project/Materials/Block.mat";
        const string RingMatPath = "Assets/_Project/Materials/Ring.mat";
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        static Font defaultFont;
        static Sprite uiSprite;

        [MenuItem("Tools/Stack Replica/Build Game Scene")]
        public static void BuildGameScene()
        {
            EnsureFolders();

            // Create the new scene BEFORE loading assets so NewScene's asset-unload pass
            // does not destroy newly loaded unreferenced ScriptableObjects/Materials.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.6f, 0.65f, 1f);

            StackSettings settings = LoadOrCreateSettings();
            LevelConfig levelConfig = LoadOrCreateLevelConfig();
            AdsConfig adsConfig = LoadOrCreateAdsConfig();
            UISkin skin = LoadOrCreateUISkin();
            Material blockMat = LoadOrCreateMaterial(
                BlockMatPath,
                new[] { "Universal Render Pipeline/Lit", "Standard" },
                mat =>
                {
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    mat.enableInstancing = true;
                });
            Material ringMat = LoadOrCreateMaterial(
                RingMatPath,
                new[] { "Universal Render Pipeline/Unlit", "Unlit/Color" },
                mat =>
                {
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    mat.enableInstancing = true;
                });

            defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont == null) defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // Lighting
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;

            // Core systems
            var systemsGo = new GameObject("Systems");
            var tapInput = systemsGo.AddComponent<TapInput>();
            var adService = systemsGo.AddComponent<LevelPlayAdService>();
            var gameManager = systemsGo.AddComponent<GameManager>();
            var levelSystem = systemsGo.AddComponent<LevelSystem>();
            var adScheduler = systemsGo.AddComponent<AdScheduler>();

            SetSerializedFields(adService, so =>
            {
                so.FindProperty("config").objectReferenceValue = adsConfig;
            });

            var poolGo = new GameObject("BlockPool");
            var blockPool = poolGo.AddComponent<BlockPool>();
            SetSerializedFields(blockPool, so =>
            {
                so.FindProperty("blockMaterial").objectReferenceValue = blockMat;
                so.FindProperty("prewarm").intValue = 32;
            });

            var stackGo = new GameObject("Stack");
            var stackBuilder = stackGo.AddComponent<StackBuilder>();
            SetSerializedFields(stackBuilder, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("pool").objectReferenceValue = blockPool;
            });

            SetSerializedFields(gameManager, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("stack").objectReferenceValue = stackBuilder;
                so.FindProperty("input").objectReferenceValue = tapInput;
                so.FindProperty("adServiceComponent").objectReferenceValue = adService;
            });

            SetSerializedFields(levelSystem, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("config").objectReferenceValue = levelConfig;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("stack").objectReferenceValue = stackBuilder;
            });

            SetSerializedFields(adScheduler, so =>
            {
                so.FindProperty("config").objectReferenceValue = adsConfig;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("adServiceComponent").objectReferenceValue = adService;
            });

            // Camera
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.85f, 0.8f, 0.75f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cameraGo.AddComponent<AudioListener>();

            var cameraRig = cameraGo.AddComponent<CameraRig>();
            SetSerializedFields(cameraRig, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("game").objectReferenceValue = gameManager;
            });

            var backgroundColor = cameraGo.AddComponent<BackgroundColor>();
            SetSerializedFields(backgroundColor, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("levels").objectReferenceValue = levelSystem;
            });

            // Feedback
            var feedbackGo = new GameObject("Feedback");
            var audioGo = CreateChild(feedbackGo.transform, "Audio");
            var audioFeedback = audioGo.AddComponent<AudioFeedback>();
            SetSerializedFields(audioFeedback, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("levels").objectReferenceValue = levelSystem;
            });

            var ringGo = CreateChild(feedbackGo.transform, "PerfectRing");
            var perfectRing = ringGo.AddComponent<PerfectRing>();
            SetSerializedFields(perfectRing, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("ringMaterial").objectReferenceValue = ringMat;
            });

            // UI
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var uiController = canvasGo.AddComponent<UIController>();

            var safeAreaRt = CreateRect(canvasGo.transform, "SafeArea", Vector2.zero, Vector2.one, Vector2.zero);
            safeAreaRt.gameObject.AddComponent<SafeArea>();

            // Menu panel
            var menuPanel = CreateRect(safeAreaRt, "MenuPanel", Vector2.zero, Vector2.one, Vector2.zero);
            CreateText(menuPanel, "Title", "STACK", 170, FontStyle.Bold, 0.8f, new Vector2(1000f, 238f));
            var menuBestText = CreateText(menuPanel, "Best", string.Empty, 56, FontStyle.Normal, 0.72f, new Vector2(1000f, 78.4f));
            var menuBestLevelText = CreateText(menuPanel, "BestLevel", "BEST LEVEL 1", 42, FontStyle.Normal, 0.66f, new Vector2(1000f, 60f));
            var soundButton = CreateButton(menuPanel, "SoundButton", "SOUND ON", new Vector2(0.85f, 0.95f), new Vector2(260f, 96f), out Image soundButtonImage, 32, skin.soundOn);
            var startButton = CreateButton(menuPanel, "StartButton", "START", new Vector2(0.5f, 0.18f), new Vector2(560f, 150f), out _, 56, skin.play);
            CreateText(menuPanel, "TapToPlay", "TAP TO PLAY", 36, FontStyle.Bold, 0.10f, new Vector2(1000f, 56f));

            // HUD panel
            var hudPanel = CreateRect(safeAreaRt, "HudPanel", Vector2.zero, Vector2.one, Vector2.zero);
            var scoreText = CreateText(hudPanel, "Score", "0", 160, FontStyle.Bold, 0.88f, new Vector2(1000f, 224f));
            var hudLevelText = CreateText(hudPanel, "Level", "LEVEL 1", 38, FontStyle.Bold, 0.815f, new Vector2(1000f, 56f));
            var pauseButton = CreateButton(hudPanel, "PauseButton", "II", new Vector2(0.92f, 0.95f), new Vector2(130f, 130f), out _, 56, skin.pause);
            var perfectText = CreateText(hudPanel, "PerfectPopup", "PERFECT", 72, FontStyle.Bold, 0.75f, new Vector2(1000f, 100.8f));
            var perfectPopup = perfectText.gameObject.AddComponent<CanvasGroup>();
            var levelPopupText = CreateText(hudPanel, "LevelPopup", "LEVEL 2", 96, FontStyle.Bold, 0.65f, new Vector2(1000f, 130f));
            var levelPopup = levelPopupText.gameObject.AddComponent<CanvasGroup>();

            // Game over panel
            var gameOverPanel = CreateRect(safeAreaRt, "GameOverPanel", Vector2.zero, Vector2.one, Vector2.zero);
            var gameOverGroup = gameOverPanel.gameObject.AddComponent<CanvasGroup>();
            var finalScoreText = CreateText(gameOverPanel, "FinalScore", "0", 190, FontStyle.Bold, 0.82f, new Vector2(1000f, 266f));
            var finalBestText = CreateText(gameOverPanel, "FinalBest", "BEST 0", 60, FontStyle.Normal, 0.73f, new Vector2(1000f, 84f));
            var newBestText = CreateText(gameOverPanel, "NewBest", "NEW BEST!", 60, FontStyle.Bold, 0.67f, new Vector2(1000f, 84f));
            var finalLevelText = CreateText(gameOverPanel, "FinalLevel", "LEVEL 1", 48, FontStyle.Bold, 0.61f, new Vector2(1000f, 70f));
            var continueButton = CreateButton(gameOverPanel, "ContinueButton", "WATCH AD TO CONTINUE", new Vector2(0.5f, 0.38f), new Vector2(640f, 130f), out _, 40, skin.watchAd);
            var restartButton = CreateButton(gameOverPanel, "RestartButton", "RESTART", new Vector2(0.5f, 0.28f), new Vector2(560f, 130f), out _, 52, skin.restart);
            var homeButton = CreateButton(gameOverPanel, "HomeButton", "HOME", new Vector2(0.5f, 0.18f), new Vector2(560f, 130f), out _, 52, skin.home);
            CreateText(gameOverPanel, "TapToRestart", "TAP TO RESTART", 36, FontStyle.Bold, 0.10f, new Vector2(1000f, 56f));

            // Pause panel
            var pausePanel = CreateRect(canvasGo.transform, "PausePanel", Vector2.zero, Vector2.one, Vector2.zero);
            var pauseBg = pausePanel.gameObject.AddComponent<Image>();
            pauseBg.color = new Color(0f, 0f, 0f, 0.55f);
            pauseBg.raycastTarget = true;
            CreateText(pausePanel, "PausedLabel", "PAUSED", 110, FontStyle.Bold, 0.64f, new Vector2(1000f, 154f));
            var resumeButton = CreateButton(pausePanel, "ResumeButton", "RESUME", new Vector2(0.5f, 0.48f), new Vector2(560f, 150f), out _, 56, skin.resume);
            var menuButton = CreateButton(pausePanel, "MenuButton", "MENU", new Vector2(0.5f, 0.37f), new Vector2(560f, 150f), out _, 56, skin.menu);

            SetSerializedFields(uiController, so =>
            {
                so.FindProperty("settings").objectReferenceValue = settings;
                so.FindProperty("skin").objectReferenceValue = skin;
                so.FindProperty("game").objectReferenceValue = gameManager;
                so.FindProperty("levels").objectReferenceValue = levelSystem;
                so.FindProperty("menuPanel").objectReferenceValue = menuPanel.gameObject;
                so.FindProperty("hudPanel").objectReferenceValue = hudPanel.gameObject;
                so.FindProperty("pausePanel").objectReferenceValue = pausePanel.gameObject;
                so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel.gameObject;
                so.FindProperty("menuBestText").objectReferenceValue = menuBestText;
                so.FindProperty("menuBestLevelText").objectReferenceValue = menuBestLevelText;
                so.FindProperty("startButton").objectReferenceValue = startButton;
                so.FindProperty("soundButton").objectReferenceValue = soundButton;
                so.FindProperty("soundButtonImage").objectReferenceValue = soundButtonImage;
                so.FindProperty("scoreText").objectReferenceValue = scoreText;
                so.FindProperty("hudLevelText").objectReferenceValue = hudLevelText;
                so.FindProperty("pauseButton").objectReferenceValue = pauseButton;
                so.FindProperty("perfectPopup").objectReferenceValue = perfectPopup;
                so.FindProperty("perfectText").objectReferenceValue = perfectText;
                so.FindProperty("levelPopup").objectReferenceValue = levelPopup;
                so.FindProperty("levelPopupText").objectReferenceValue = levelPopupText;
                so.FindProperty("resumeButton").objectReferenceValue = resumeButton;
                so.FindProperty("menuButton").objectReferenceValue = menuButton;
                so.FindProperty("gameOverGroup").objectReferenceValue = gameOverGroup;
                so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
                so.FindProperty("finalBestText").objectReferenceValue = finalBestText;
                so.FindProperty("newBestLabel").objectReferenceValue = newBestText.gameObject;
                so.FindProperty("finalLevelText").objectReferenceValue = finalLevelText;
                so.FindProperty("continueButton").objectReferenceValue = continueButton;
                so.FindProperty("restartButton").objectReferenceValue = restartButton;
                so.FindProperty("homeButton").objectReferenceValue = homeButton;
            });

            // EventSystem
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            AddInputModule(eventSystemGo);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Stack Replica: built scene at " + ScenePath);
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets", "_Project");
            EnsureFolder("Assets/_Project", "Data");
            EnsureFolder("Assets/_Project", "Materials");
            EnsureFolder("Assets/_Project", "Scenes");
        }

        static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        static StackSettings LoadOrCreateSettings()
        {
            StackSettings settings = AssetDatabase.LoadAssetAtPath<StackSettings>(SettingsPath);
            if (settings != null) return settings;

            settings = ScriptableObject.CreateInstance<StackSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        static LevelConfig LoadOrCreateLevelConfig()
        {
            LevelConfig config = AssetDatabase.LoadAssetAtPath<LevelConfig>(LevelConfigPath);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<LevelConfig>();
            AssetDatabase.CreateAsset(config, LevelConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        static AdsConfig LoadOrCreateAdsConfig()
        {
            AdsConfig config = AssetDatabase.LoadAssetAtPath<AdsConfig>(AdsConfigPath);
            if (config != null) return config;

            config = ScriptableObject.CreateInstance<AdsConfig>();
            AssetDatabase.CreateAsset(config, AdsConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        static UISkin LoadOrCreateUISkin()
        {
            UISkin skin = AssetDatabase.LoadAssetAtPath<UISkin>(UISkinPath);
            bool created = skin == null;
            if (created)
            {
                skin = ScriptableObject.CreateInstance<UISkin>();
                AssetDatabase.CreateAsset(skin, UISkinPath);
            }

            // Fill any empty slots from PurpleRock/PNG while preserving existing custom sprites.
            bool changed = AssignIfNull(ref skin.soundOn, "SoundON.png");
            changed |= AssignIfNull(ref skin.soundOff, "SoundOFF.png");
            changed |= AssignIfNull(ref skin.pause, "Pause.png");
            changed |= AssignIfNull(ref skin.resume, "ResumeButton.png");
            changed |= AssignIfNull(ref skin.menu, "Menu.png");
            changed |= AssignIfNull(ref skin.home, "Home.png");
            changed |= AssignIfNull(ref skin.restart, "Restart.png");
            changed |= AssignIfNull(ref skin.play, "Play.png");
            changed |= AssignIfNull(ref skin.watchAd, "WatchAdButton.png");

            if (created || changed)
            {
                EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssets();
            }
            return skin;
        }

        static bool AssignIfNull(ref Sprite field, string fileName)
        {
            if (field != null) return false;
            field = AssetDatabase.LoadAssetAtPath<Sprite>(PurpleRockPath + fileName);
            if (field == null)
            {
                Debug.LogWarning("SceneBuilder: could not load sprite at " + PurpleRockPath + fileName);
                return false;
            }
            return true;
        }

        static Material LoadOrCreateMaterial(string path, string[] shaderCandidates, Action<Material> configure)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = null;
            foreach (string candidate in shaderCandidates)
            {
                shader = Shader.Find(candidate);
                if (shader != null) break;
            }
            if (shader == null) shader = Shader.Find("Standard");

            mat = new Material(shader);
            configure?.Invoke(mat);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }

        static GameObject CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
            rt.pivot = new Vector2(0.5f, 0.5f);
            return rt;
        }

        static Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, float anchorY, Vector2 sizeDelta)
        {
            var anchor = new Vector2(0.5f, anchorY);
            var rt = CreateRect(parent, name, anchor, anchor, sizeDelta);
            var text = rt.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = defaultFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white;
            text.raycastTarget = false;

            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 sizeDelta, out Image buttonImage, int fontSize = 56, Sprite skinSprite = null)
        {
            var rt = CreateRect(parent, name, anchor, anchor, sizeDelta);
            buttonImage = rt.gameObject.AddComponent<Image>();
            bool hasSkin = skinSprite != null;
            buttonImage.sprite = hasSkin ? skinSprite : uiSprite;
            buttonImage.type = hasSkin ? Image.Type.Simple : Image.Type.Sliced;
            buttonImage.preserveAspect = hasSkin;
            buttonImage.color = hasSkin ? Color.white : new Color(1f, 1f, 1f, 0.3f);
            buttonImage.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = buttonImage;

            var labelRt = CreateRect(rt, "Label", Vector2.zero, Vector2.one, Vector2.zero);
            var labelText = labelRt.gameObject.AddComponent<Text>();
            labelText.text = label;
            labelText.font = defaultFont;
            labelText.fontSize = fontSize;
            labelText.fontStyle = FontStyle.Bold;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            labelText.color = Color.white;
            labelText.raycastTarget = false;

            var shadow = labelRt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
            shadow.effectDistance = new Vector2(3f, -3f);

            if (hasSkin) labelRt.gameObject.SetActive(false);

            return btn;
        }

        static void AddInputModule(GameObject eventSystemGo)
        {
#if ENABLE_INPUT_SYSTEM
            Type inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModule != null)
            {
                eventSystemGo.AddComponent(inputSystemModule);
                return;
            }
#endif
            eventSystemGo.AddComponent<StandaloneInputModule>();
        }

        static void SetSerializedFields(UnityEngine.Object target, Action<SerializedObject> assign)
        {
            var so = new SerializedObject(target);
            assign(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void RegisterSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
