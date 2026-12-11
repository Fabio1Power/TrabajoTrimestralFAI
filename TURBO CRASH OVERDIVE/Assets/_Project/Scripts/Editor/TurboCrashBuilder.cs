using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TurboCrash.EditorTools
{
    /// <summary>
    /// Generador del proyecto: crea capas, matriz de colisiones, materiales, clips de animación,
    /// Animator Controller, prefabs y escenas a partir de los modelos FBX de la Tarea 3.
    /// Menú: Turbo Crash > 1. Generar proyecto completo.
    /// Se ofrece automáticamente la primera vez que se abre el proyecto.
    /// Es idempotente: se puede volver a ejecutar para regenerar todo.
    /// </summary>
    [InitializeOnLoad]
    public static partial class TurboCrashBuilder
    {
        public const string Root = "Assets/_Project";
        public const string ModelsDir = Root + "/Art/Models";
        public const string MatDir = Root + "/Art/Materials";
        public const string TexDir = Root + "/Art/Textures";
        public const string ClipDir = Root + "/Animation/Clips";
        public const string CtrlDir = Root + "/Animation/Controllers";
        public const string PrefabDir = Root + "/Prefabs";
        public const string SceneDir = Root + "/Scenes";
        public const string SettingsDir = Root + "/Settings";
        public const string InputPath = Root + "/Input/TurboCrashControls.inputactions";
        public const string MenuScenePath = SceneDir + "/00_MenuPrincipal.unity";
        public const string LevelScenePath = SceneDir + "/01_Nivel_SectorRed.unity";
        public const string ResultsScenePath = SceneDir + "/02_Resultados.unity";

        static TurboCrashBuilder()
        {
            EditorApplication.delayCall += EnsureNewInputSystemOnLoad;
            EditorApplication.delayCall += AutoSetupPrompt;
        }

        // ------------------------------------------------------------------ INPUT SYSTEM
        // Active Input Handling: 0 = Input Manager (antiguo), 1 = Input System Package (nuevo), 2 = ambos.
        const int NewInputSystemOnly = 1;

        // Ayudante interno del propio paquete Input System: en Unity 6 lee/escribe el ajuste efectivo
        // (incluido el Build Profile activo) y evita el bucle de reimportación de ProjectSettings.
        static System.Reflection.PropertyInfo InputHelperProperty(string name)
        {
            var t = System.Type.GetType("UnityEngine.InputSystem.Editor.EditorPlayerSettingHelpers, Unity.InputSystem");
            return t?.GetProperty(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        }

        /// <summary>Fuerza "Active Input Handling = Input System Package (New)". Devuelve true si ha cambiado algo.</summary>
        static bool SetNewInputSystemOnly()
        {
            var newProp = InputHelperProperty("newSystemBackendsEnabled");
            var oldProp = InputHelperProperty("oldSystemBackendsEnabled");
            if (newProp != null && oldProp != null)
            {
                bool newOn = (bool)newProp.GetValue(null);
                bool oldOn = (bool)oldProp.GetValue(null);
                if (newOn && !oldOn) return false;
                newProp.SetValue(null, true);
                oldProp.SetValue(null, false);
                return true;
            }
            // Respaldo (si el paquete cambiara su API interna): escribir el asset de PlayerSettings.
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == NewInputSystemOnly) return false;
            prop.intValue = NewInputSystemOnly;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static void AskRestartForInput()
        {
            if (Application.isBatchMode) return;
            if (EditorUtility.DisplayDialog("TURBO CRASH: OVERDRIVE",
                    "Se ha activado solo el NUEVO Input System (Project Settings > Player > Active Input Handling = Input System Package (New)).\n\nUnity necesita reiniciarse para aplicarlo.",
                    "Reiniciar ahora", "Más tarde"))
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        static void EnsureNewInputSystemOnLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Solo una vez por sesión del editor (el constructor estático se ejecuta en cada recompilación).
            if (SessionState.GetBool("TurboCrash_InputChecked", false)) return;
            SessionState.SetBool("TurboCrash_InputChecked", true);
            if (SetNewInputSystemOnly()) AskRestartForInput();
        }

        [MenuItem("Turbo Crash/Usar solo el nuevo Input System", priority = 3)]
        public static void UseNewInputSystemMenu()
        {
            if (SetNewInputSystemOnly()) AskRestartForInput();
            else Debug.Log("[TurboCrash] El proyecto ya usa solo el nuevo Input System (Input System Package).");
        }

        static void AutoSetupPrompt()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(LevelScenePath)) return;
            if (SessionState.GetBool("TurboCrash_AutoSetupAsked", false)) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/Nave_Valkyria.fbx") == null)
            {
                // Los modelos aún se están importando: reintentar en el siguiente ciclo del editor.
                EditorApplication.delayCall += AutoSetupPrompt;
                return;
            }
            SessionState.SetBool("TurboCrash_AutoSetupAsked", true);
            if (EditorUtility.DisplayDialog("TURBO CRASH: OVERDRIVE",
                    "Primera apertura del proyecto.\n\n¿Generar ahora capas, matriz de colisiones, materiales, Animator, prefabs y escenas (Menú, Nivel 1, Resultados)?\n\n(También disponible en el menú Turbo Crash).",
                    "Generar", "Más tarde"))
                GenerateAll();
        }

        [MenuItem("Turbo Crash/1. Generar proyecto completo", priority = 1)]
        public static void GenerateAll()
        {
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EnsureFolder(SceneDir);
                Progress("Capas y etiquetas", 0.02f); SetupLayers();
                Progress("Matriz de colisiones", 0.05f); SetupCollisionMatrix();
                Progress("Ajustes del reproductor", 0.07f); SetupPlayerSettings();
                Progress("Importadores", 0.10f); ConfigureImporters();
                Progress("Materiales", 0.25f); CreateMaterials();
                Progress("Parámetros de Game Feel", 0.30f); CreateTuning();
                Progress("Animaciones y Animator", 0.35f); CreateAnimator();
                Progress("Prefabs", 0.45f); CreatePrefabs();
                Progress("Escena: Menú", 0.65f); BuildMenuScene();
                Progress("Escena: Resultados", 0.70f); BuildResultsScene();
                Progress("Escena: Nivel 1", 0.75f); BuildLevelScene();
                Progress("Build Settings", 0.97f); SetupBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (System.Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("TURBO CRASH: OVERDRIVE", "La generación se ha detenido:\n\n" + e.Message + "\n\nRevisa la consola y vuelve a ejecutar Turbo Crash > 1.", "OK");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(LevelScenePath);
            Debug.Log("[TurboCrash] Proyecto generado. Escena abierta: " + LevelScenePath + ". Pulsa Play.");
        }

        [MenuItem("Turbo Crash/2. Configurar capas y matriz de colisiones", priority = 2)]
        public static void SetupLayersAndMatrixMenu()
        {
            SetupLayers();
            SetupCollisionMatrix();
            Debug.Log("[TurboCrash] Capas y matriz de colisiones configuradas (Edit > Project Settings > Physics).");
        }

        [MenuItem("Turbo Crash/Abrir Nivel 1", priority = 20)]
        public static void OpenLevel() => UnityEditor.SceneManagement.EditorSceneManager.OpenScene(LevelScenePath);

        [MenuItem("Turbo Crash/Abrir Menú principal", priority = 21)]
        public static void OpenMenu() => UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MenuScenePath);

        [MenuItem("Turbo Crash/Seleccionar PlayerTuning (Game Feel)", priority = 22)]
        public static void SelectTuning() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<PlayerTuning>(SettingsDir + "/PlayerTuning.asset");

        static void Progress(string step, float t) => EditorUtility.DisplayProgressBar("Turbo Crash: generando proyecto", step, t);

        // ------------------------------------------------------------------ CAPAS
        static void SetupLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            foreach (var (index, name) in GameLayers.Definitions)
                layers.GetArrayElementAtIndex(index).stringValue = name;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupCollisionMatrix()
        {
            // 1) API pública (actualiza Project Settings > Physics en el editor)
            GameLayers.ApplyCollisionMatrix();
            // 2) Escritura explícita del asset por si la versión del editor no lo persiste
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var matrix = so.FindProperty("m_LayerCollisionMatrix");
            if (matrix == null || !matrix.isArray || matrix.arraySize < 32) return;
            int[] game = { GameLayers.Default, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
            foreach (int a in game)
            {
                var el = matrix.GetArrayElementAtIndex(a);
                long bits = el.longValue;
                foreach (int b in game)
                {
                    if (GameLayers.ShouldCollide(a, b)) bits |= 1L << b;
                    else bits &= ~(1L << b);
                }
                el.longValue = bits & 0xFFFFFFFFL;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupPlayerSettings()
        {
            if (SetNewInputSystemOnly())
                Debug.LogWarning("[TurboCrash] Active Input Handling cambiado a 'Input System Package (New)'. Reinicia Unity al terminar.");
            PlayerSettings.companyName = "FAI";
            PlayerSettings.productName = "TURBO CRASH OVERDRIVE";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        }

        // ------------------------------------------------------------------ IMPORTADORES
        static void ConfigureImporters()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) continue;
                bool dirty = false;
                if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
                if (mi.animationType != ModelImporterAnimationType.None) { mi.animationType = ModelImporterAnimationType.None; dirty = true; }
                if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; dirty = true; }
                if (mi.addCollider) { mi.addCollider = false; dirty = true; }
                if (mi.importCameras || mi.importLights) { mi.importCameras = false; mi.importLights = false; dirty = true; }
                if (dirty) mi.SaveAndReimport();
            }
            ConfigureTexture(TexDir + "/Skybox_Nebulosa.png", TextureWrapMode.Repeat, 4096, false, false);
            ConfigureTexture(TexDir + "/Greybox_Grid.png", TextureWrapMode.Repeat, 512, true, false);
            ConfigureTexture(TexDir + "/Particula_Suave.png", TextureWrapMode.Clamp, 128, true, true);
        }

        static void ConfigureTexture(string path, TextureWrapMode wrap, int maxSize, bool mips, bool alpha)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
            ti.textureType = TextureImporterType.Default;
            ti.wrapMode = wrap;
            ti.maxTextureSize = maxSize;
            ti.mipmapEnabled = mips;
            ti.alphaIsTransparency = alpha;
            ti.anisoLevel = mips ? 4 : 1;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        // ------------------------------------------------------------------ AJUSTES
        static void CreateTuning()
        {
            EnsureFolder(SettingsDir);
            string path = SettingsDir + "/PlayerTuning.asset";
            if (AssetDatabase.LoadAssetAtPath<PlayerTuning>(path) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PlayerTuning>(), path);
        }

        static PlayerTuning Tuning => AssetDatabase.LoadAssetAtPath<PlayerTuning>(SettingsDir + "/PlayerTuning.asset");

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ MATERIALES
        static Material _greybox, _greyboxDark, _neonCyan, _neonRed, _neonOrange, _neonMagenta, _shieldMat,
                        _particleAdd, _trailMat, _skyMat, _beaconCyan, _beaconMagenta, _holoPanel, _roadMat;

        static void CreateMaterials()
        {
            EnsureFolder(MatDir);
            var grid = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Greybox_Grid.png");
            _greybox = Mat("M_Greybox", new Color(0.55f, 0.57f, 0.65f), default, 0.1f, 0.3f, grid, new Vector2(4, 4));
            _greyboxDark = Mat("M_Greybox_Oscuro", new Color(0.16f, 0.15f, 0.24f), default, 0.4f, 0.5f, grid, new Vector2(8, 8));
            _roadMat = Mat("M_Carril", new Color(0.05f, 0.08f, 0.18f), new Color(0f, 0.12f, 0.25f), 0.6f, 0.8f, grid, new Vector2(4, 60));
            _neonCyan = Mat("M_Neon_Cian", new Color(0f, 0.94f, 1f), new Color(0f, 2.4f, 2.6f));
            _neonRed = Mat("M_Neon_RojoAlarma", new Color(1f, 0.12f, 0.26f), new Color(3f, 0.3f, 0.6f));
            _neonOrange = Mat("M_Neon_NaranjaCombustion", new Color(1f, 0.48f, 0f), new Color(3f, 1.3f, 0f));
            _neonMagenta = Mat("M_Neon_Magenta", new Color(0.53f, 0.1f, 0.35f), new Color(1.6f, 0.3f, 1.1f));
            _beaconCyan = Mat("M_Baliza_Cian", new Color(0f, 0.6f, 1f), new Color(0f, 1.6f, 3f));
            _beaconMagenta = Mat("M_Baliza_Magenta", new Color(0.6f, 0.1f, 0.5f), new Color(2.2f, 0.2f, 1.6f));
            _holoPanel = Mat("M_PanelHolografico", new Color(0.05f, 0.0f, 0.1f, 0.75f), new Color(0.15f, 0f, 0.1f));
            MakeTransparent(_holoPanel);
            _shieldMat = Mat("M_Escudo", new Color(0f, 0.94f, 1f, 0.18f), new Color(0f, 0.6f, 0.8f));
            MakeTransparent(_shieldMat);

            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Particula_Suave.png");
            _particleAdd = ParticleMat("M_Particula_Aditiva", soft);
            _trailMat = ParticleMat("M_Estela", soft);

            var sky = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/Skybox_Nebulosa.png");
            _skyMat = LoadOrCreate("M_Skybox_Nebulosa", Shader.Find("Skybox/Panoramic"));
            if (_skyMat != null)
            {
                _skyMat.SetTexture("_MainTex", sky);
                _skyMat.SetFloat("_Mapping", 1f);
                _skyMat.SetFloat("_ImageType", 0f);
                _skyMat.SetFloat("_Exposure", 1.15f);
                _skyMat.SetFloat("_Rotation", 0f);
                EditorUtility.SetDirty(_skyMat);
            }
        }

        static Material LoadOrCreate(string name, Shader shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (shader == null) shader = Shader.Find("Standard");
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        static Material Mat(string name, Color color, Color emission = default, float metallic = 0f, float smooth = 0.55f, Texture tex = null, Vector2? tiling = null)
        {
            var m = LoadOrCreate(name, Shader.Find("Standard"));
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smooth);
            if (tex != null) { m.mainTexture = tex; m.mainTextureScale = tiling ?? Vector2.one; }
            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Mode", 2f); // Fade
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
        }

        static Material ParticleMat(string name, Texture tex)
        {
            Shader sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = LoadOrCreate(name, sh);
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ ANIMACIÓN (FSM)
        const string ModelPath = "Model";

        struct Pose
        {
            public Vector3 pos, rot, scale;
            public Pose(Vector3 p, Vector3 r, Vector3 s) { pos = p; rot = r; scale = s; }
            public static Pose Rest => new Pose(Vector3.zero, Vector3.zero, Vector3.one);
            public Pose P(float x, float y, float z) { pos = new Vector3(x, y, z); return this; }
            public Pose R(float x, float y, float z) { rot = new Vector3(x, y, z); return this; }
            public Pose S(float x, float y, float z) { scale = new Vector3(x, y, z); return this; }
        }

        /// <summary>Crea un clip que anima posición/rotación(euler)/escala del hijo "Model".</summary>
        static AnimationClip PoseClip(string name, bool loop, bool linear, params (float t, Pose p)[] keys)
        {
            EnsureFolder(ClipDir);
            string path = $"{ClipDir}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip { name = name }; AssetDatabase.CreateAsset(clip, path); }
            clip.ClearCurves();
            string[] axes = { "x", "y", "z" };
            for (int a = 0; a < 3; a++)
            {
                SetCurve(clip, "m_LocalPosition." + axes[a], keys, k => k.pos[a], linear);
                SetCurve(clip, "localEulerAnglesRaw." + axes[a], keys, k => k.rot[a], linear);
                SetCurve(clip, "m_LocalScale." + axes[a], keys, k => k.scale[a], linear);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void SetCurve(AnimationClip clip, string prop, (float t, Pose p)[] keys, System.Func<Pose, float> get, bool linear)
        {
            var kf = new Keyframe[keys.Length];
            for (int i = 0; i < keys.Length; i++) kf[i] = new Keyframe(keys[i].t, get(keys[i].p));
            if (linear)
            {
                for (int i = 0; i < kf.Length; i++)
                {
                    float inT = i > 0 ? (kf[i].value - kf[i - 1].value) / (kf[i].time - kf[i - 1].time) : 0f;
                    float outT = i < kf.Length - 1 ? (kf[i + 1].value - kf[i].value) / (kf[i + 1].time - kf[i].time) : 0f;
                    kf[i].inTangent = i > 0 ? inT : outT;
                    kf[i].outTangent = i < kf.Length - 1 ? outT : inT;
                }
            }
            var curve = new AnimationCurve(kf);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(ModelPath, typeof(Transform), prop), curve);
        }

        static AnimatorController _playerController;

        static void CreateAnimator()
        {
            EnsureFolder(CtrlDir);
            var R = Pose.Rest;
            var idle = PoseClip("Nave_Idle", true, false,
                (0f, R), (0.5f, Pose.Rest.P(0, 0.08f, 0).R(0, 0, 2f)), (1f, R), (1.5f, Pose.Rest.P(0, -0.08f, 0).R(0, 0, -2f)), (2f, R));
            var moveC = PoseClip("Nave_Move_Centro", true, false,
                (0f, R), (0.25f, Pose.Rest.P(0, 0.04f, 0)), (0.5f, R));
            var moveL = PoseClip("Nave_Move_Izquierda", true, false,
                (0f, Pose.Rest.P(-0.15f, 0, 0).R(0, -6f, 10f)), (0.5f, Pose.Rest.P(-0.15f, 0.04f, 0).R(0, -6f, 12f)), (1f, Pose.Rest.P(-0.15f, 0, 0).R(0, -6f, 10f)));
            var moveR = PoseClip("Nave_Move_Derecha", true, false,
                (0f, Pose.Rest.P(0.15f, 0, 0).R(0, 6f, -10f)), (0.5f, Pose.Rest.P(0.15f, 0.04f, 0).R(0, 6f, -12f)), (1f, Pose.Rest.P(0.15f, 0, 0).R(0, 6f, -10f)));
            var moveU = PoseClip("Nave_Move_Arriba", true, false,
                (0f, Pose.Rest.P(0, 0.15f, 0).R(-8f, 0, 0)), (1f, Pose.Rest.P(0, 0.15f, 0).R(-8f, 0, 0)));
            var moveD = PoseClip("Nave_Move_Abajo", true, false,
                (0f, Pose.Rest.P(0, -0.15f, 0).R(8f, 0, 0)), (1f, Pose.Rest.P(0, -0.15f, 0).R(8f, 0, 0)));
            var boost = PoseClip("Nave_Turbo", true, false,
                (0f, Pose.Rest.P(0.03f, 0, -0.2f).R(-3f, 0, 0).S(0.95f, 0.95f, 1.1f)),
                (0.05f, Pose.Rest.P(-0.03f, 0.02f, -0.2f).R(-3f, 0, 1f).S(0.95f, 0.95f, 1.12f)),
                (0.1f, Pose.Rest.P(0.02f, -0.02f, -0.2f).R(-3f, 0, -1f).S(0.95f, 0.95f, 1.1f)),
                (0.15f, Pose.Rest.P(0.03f, 0, -0.2f).R(-3f, 0, 0).S(0.95f, 0.95f, 1.1f)));
            var brake = PoseClip("Nave_Freno", true, false,
                (0f, Pose.Rest.P(0, 0.1f, 0.3f).R(-10f, 0, 0)), (0.5f, Pose.Rest.P(0, 0.14f, 0.3f).R(-11f, 0, 0)), (1f, Pose.Rest.P(0, 0.1f, 0.3f).R(-10f, 0, 0)));
            var rollL = PoseClip("Nave_Tonel_Izquierda", false, true,
                (0f, R), (0.16f, Pose.Rest.R(0, 0, 180f).S(0.9f, 0.9f, 1.05f)), (0.32f, Pose.Rest.R(0, 0, 360f)));
            var rollR = PoseClip("Nave_Tonel_Derecha", false, true,
                (0f, R), (0.16f, Pose.Rest.R(0, 0, -180f).S(0.9f, 0.9f, 1.05f)), (0.32f, Pose.Rest.R(0, 0, -360f)));
            var hit = PoseClip("Nave_Impacto", false, false,
                (0f, R), (0.05f, Pose.Rest.P(0.3f, 0.1f, 0).R(4f, 0, 15f).S(1.15f, 1.15f, 1.15f)),
                (0.12f, Pose.Rest.P(-0.3f, -0.05f, 0).R(-3f, 0, -12f)), (0.2f, Pose.Rest.P(0.15f, 0, 0).R(0, 0, 6f)), (0.35f, R));
            var dead = PoseClip("Nave_Muerte", false, false,
                (0f, R), (0.6f, Pose.Rest.P(0, -1.2f, 0).R(25f, 20f, 400f).S(0.8f, 0.8f, 0.8f)), (1.5f, Pose.Rest.P(0, -4f, 0).R(45f, 40f, 900f).S(0.05f, 0.05f, 0.05f)));

            string path = CtrlDir + "/Player.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("InputMagnitude", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Speed01", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Boosting", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Braking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("BarrelRoll", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("RollDirection", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            sm.entryPosition = new Vector3(-250, 0, 0);
            sm.anyStatePosition = new Vector3(-250, 260, 0);
            sm.exitPosition = new Vector3(900, 0, 0);

            var sIdle = sm.AddState("Idle", new Vector3(0, 0, 0));
            sIdle.motion = idle;
            sm.defaultState = sIdle;

            var sMove = ctrl.CreateBlendTreeInController("Move", out BlendTree moveTree, 0);
            moveTree.blendType = BlendTreeType.SimpleDirectional2D;
            moveTree.blendParameter = "MoveX";
            moveTree.blendParameterY = "MoveY";
            moveTree.AddChild(moveC, Vector2.zero);
            moveTree.AddChild(moveL, new Vector2(-1, 0));
            moveTree.AddChild(moveR, new Vector2(1, 0));
            moveTree.AddChild(moveU, new Vector2(0, 1));
            moveTree.AddChild(moveD, new Vector2(0, -1));
            PlaceState(sm, sMove, new Vector3(300, 0, 0));

            var sBoost = sm.AddState("Boost", new Vector3(300, -130, 0)); sBoost.motion = boost;
            var sBrake = sm.AddState("Brake", new Vector3(300, 130, 0)); sBrake.motion = brake;

            var sRoll = ctrl.CreateBlendTreeInController("BarrelRoll", out BlendTree rollTree, 0);
            rollTree.blendType = BlendTreeType.Simple1D;
            rollTree.blendParameter = "RollDirection";
            rollTree.useAutomaticThresholds = false;
            rollTree.AddChild(rollL, -1f);
            rollTree.AddChild(rollR, 1f);
            PlaceState(sm, sRoll, new Vector3(0, 300, 0));

            var sHit = sm.AddState("Hit", new Vector3(300, 300, 0)); sHit.motion = hit;
            var sDead = sm.AddState("Dead", new Vector3(600, 300, 0)); sDead.motion = dead;

            // Idle <-> Move
            Tr(sIdle, sMove, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.1f, "InputMagnitude");
            Tr(sMove, sIdle, 0.25f).AddCondition(AnimatorConditionMode.Less, 0.1f, "InputMagnitude");
            // Turbo / Freno desde Idle o Move
            foreach (var from in new[] { sIdle, sMove })
            {
                Tr(from, sBoost, 0.12f).AddCondition(AnimatorConditionMode.If, 0, "Boosting");
                Tr(from, sBrake, 0.2f).AddCondition(AnimatorConditionMode.If, 0, "Braking");
            }
            Tr(sBoost, sMove, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Boosting");
            Tr(sBrake, sMove, 0.25f).AddCondition(AnimatorConditionMode.IfNot, 0, "Braking");

            // Any State -> Dead (prioridad), Tonel, Impacto
            var toDead = sm.AddAnyStateTransition(sDead);
            toDead.hasExitTime = false; toDead.duration = 0.05f; toDead.canTransitionToSelf = false;
            toDead.AddCondition(AnimatorConditionMode.If, 0, "Dead");

            var toRoll = sm.AddAnyStateTransition(sRoll);
            toRoll.hasExitTime = false; toRoll.duration = 0.03f; toRoll.canTransitionToSelf = false;
            toRoll.AddCondition(AnimatorConditionMode.If, 0, "BarrelRoll");
            toRoll.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");

            var toHit = sm.AddAnyStateTransition(sHit);
            toHit.hasExitTime = false; toHit.duration = 0.03f; toHit.canTransitionToSelf = true;
            toHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");
            toHit.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");

            var rollExit = sRoll.AddTransition(sMove);
            rollExit.hasExitTime = true; rollExit.exitTime = 0.95f; rollExit.duration = 0.08f;
            var hitExit = sHit.AddTransition(sMove);
            hitExit.hasExitTime = true; hitExit.exitTime = 0.9f; hitExit.duration = 0.1f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            _playerController = ctrl;
        }

        static void PlaceState(AnimatorStateMachine sm, AnimatorState state, Vector3 pos)
        {
            var states = sm.states;
            for (int i = 0; i < states.Length; i++)
                if (states[i].state == state) states[i].position = pos;
            sm.states = states;
        }

        static AnimatorStateTransition Tr(AnimatorState a, AnimatorState b, float duration)
        {
            var t = a.AddTransition(b);
            t.hasExitTime = false;
            t.duration = duration;
            return t;
        }
    }
}
