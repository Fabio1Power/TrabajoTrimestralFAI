using System.Collections.Generic;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TurboCrash.EditorTools
{
    public static partial class TurboCrashBuilder
    {
        const float LevelLength = 2600f;
        static System.Random _rng;
        static readonly List<Vector3> _occupied = new List<Vector3>();

        static float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        static void SaveSceneAt(Scene scene, string path)
        {
            EnsureFolder(SceneDir);
            AssetDatabase.Refresh();
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new System.IO.IOException("No se pudo guardar la escena " + path);
        }

        static Scene NewScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            return scene;
        }

        static void SetupEnvironmentLighting(bool fog)
        {
            RenderSettings.skybox = _skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.16f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.14f, 0.3f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.02f, 0.08f);
            RenderSettings.fog = fog;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.05f, 0.03f, 0.14f);
            RenderSettings.fogDensity = 0.0016f;
        }

        static GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static void Lights(Transform parent)
        {
            var key = new GameObject("Luz_Estelar_Direccional").AddComponent<Light>();
            key.transform.SetParent(parent, false);
            key.type = LightType.Directional;
            key.color = new Color(0.75f, 0.85f, 1f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(32f, -35f, 0f);

            var fill = new GameObject("Luz_Relleno_Purpura").AddComponent<Light>();
            fill.transform.SetParent(parent, false);
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.25f, 1f);
            fill.intensity = 0.4f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(-25f, 150f, 0f);
        }

        static Camera MainCamera(Transform parent, bool brain)
        {
            var go = new GameObject("Main Camera");
            go.transform.SetParent(parent, false);
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 4000f;
            go.AddComponent<AudioListener>();
            if (brain)
            {
                var b = go.AddComponent<CinemachineBrain>();
                b.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
                b.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            }
            return cam;
        }

        static T Place<T>(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, float scale = 1f) where T : Component
        {
            var go = Place(prefab, parent, pos, rot, scale);
            return go != null ? go.GetComponent<T>() : null;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, float scale = 1f)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos) => Place(prefab, parent, pos, Quaternion.identity);

        static void Message(Transform parent, float z, string text, float seconds = 2.6f)
        {
            var t = Place<HudMessageTrigger>(_msgTrigger, parent, new Vector3(0, 0, z), Quaternion.identity);
            t.message = text;
            t.duration = seconds;
            t.gameObject.name = $"Trigger_Mensaje_z{z:0}";
        }

        /// <summary>Busca una posición libre (separación mínima) dentro del área jugable.</summary>
        static Vector3 FreeSpot(float z0, float z1, float minDist, float halfW = 11f, float halfH = 6.5f)
        {
            Vector3 p = Vector3.zero;
            for (int tries = 0; tries < 40; tries++)
            {
                p = new Vector3(Rand(-halfW, halfW), Rand(-halfH, halfH), Rand(z0, z1));
                bool ok = true;
                foreach (var o in _occupied) if ((o - p).sqrMagnitude < minDist * minDist) { ok = false; break; }
                if (ok) break;
            }
            _occupied.Add(p);
            return p;
        }

        static void StarArc(Transform parent, float z0, float z1, float step, float ampX, float ampY, float freq, float phase)
        {
            for (float z = z0; z <= z1; z += step)
            {
                float t = (z - z0) / Mathf.Max(1f, z1 - z0);
                var p = new Vector3(Mathf.Sin(t * freq * Mathf.PI * 2f + phase) * ampX, Mathf.Cos(t * freq * Mathf.PI * 2f + phase) * ampY, z);
                Place(_star, parent, p);
                _occupied.Add(p);
            }
        }

        // ================================================================== NIVEL 1
        static void BuildLevelScene()
        {
            _rng = new System.Random(51);
            _occupied.Clear();
            var scene = NewScene();
            SetupEnvironmentLighting(true);

            var sistemas = Group("--- SISTEMAS ---");
            var camaras = Group("--- CAMARAS ---");
            var luces = Group("--- ILUMINACION ---");
            var jugador = Group("--- JUGADOR ---");
            var nivel = Group("--- NIVEL (Capa 3: plano jugable) ---");
            var fondo = Group("--- ESCENARIO PARALLAX (Capas 0-2) ---");

            Lights(luces.transform);

            // Jugador sobre el raíl
            var railGo = new GameObject("RailJugador (avanza en +Z)");
            railGo.transform.SetParent(jugador.transform, false);
            var rail = railGo.AddComponent<RailMover>();
            rail.tuning = Tuning;
            var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(_player, railGo.transform);
            playerGo.transform.localPosition = Vector3.zero;
            var ship = playerGo.GetComponent<PlayerShipController>();
            ship.rail = rail;
            playerGo.GetComponent<PlayerWeapon>().rail = rail;

            // Cámaras (Cinemachine 3)
            var cam = MainCamera(camaras.transform, true);
            ship.viewCamera = cam;
            var look = new GameObject("CameraLookTarget (mira adelantada)");
            look.transform.SetParent(camaras.transform, false);
            look.transform.position = new Vector3(0, 0, 14f);
            var lookT = look.AddComponent<CameraLookTarget>();
            lookT.player = ship;
            BuildCinemachineRig(camaras.transform, ship, look.transform);

            // Sistemas
            var gmGo = new GameObject("GameManager");
            gmGo.transform.SetParent(sistemas.transform, false);
            var gm = gmGo.AddComponent<GameManager>();
            gm.player = ship; gm.rail = rail; gm.levelLength = LevelLength; gm.nextSceneName = "02_Resultados";
            var sfx = new GameObject("Sfx");
            sfx.transform.SetParent(sistemas.transform, false);
            sfx.AddComponent<Sfx>();
            var hud = new GameObject("HUD");
            hud.transform.SetParent(sistemas.transform, false);
            hud.AddComponent<HudController>().player = ship;

            BuildLevelLayout(nivel.transform);
            BuildBackdrop(fondo.transform);

            SaveSceneAt(scene, LevelScenePath);
        }

        static void BuildCinemachineRig(Transform parent, PlayerShipController ship, Transform lookTarget)
        {
            var go = new GameObject("CM_SeguimientoNave");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.6f, -10f);
            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = ship.transform;
            vcam.Target.LookAtTarget = lookTarget;
            vcam.Target.CustomLookAtTarget = true;
            var lens = vcam.Lens;
            lens.FieldOfView = Tuning.baseFov;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 4000f;
            vcam.Lens = lens;

            // Body: seguimiento con offset fijo en el espacio del mundo y amortiguación (Damping) en X/Y.
            var follow = go.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 2.6f, -10f);
            var tracker = follow.TrackerSettings;
            tracker.BindingMode = BindingMode.WorldSpace;
            tracker.PositionDamping = new Vector3(0.3f, 0.25f, 0f);
            follow.TrackerSettings = tracker;

            // Aim: composición con Dead Zone y Damping.
            var composer = go.AddComponent<CinemachineRotationComposer>();
            var comp = composer.Composition;
            comp.ScreenPosition = new Vector2(0f, 0.05f);
            comp.DeadZone.Enabled = true;
            comp.DeadZone.Size = new Vector2(0.12f, 0.1f);
            comp.HardLimits.Enabled = true;
            comp.HardLimits.Size = new Vector2(0.75f, 0.75f);
            comp.HardLimits.Offset = Vector2.zero;
            composer.Composition = comp;
            composer.Damping = new Vector2(0.45f, 0.35f);
            composer.CenterOnActivate = true;
            composer.TargetOffset = Vector3.zero;
            var la = composer.Lookahead; la.Enabled = false; composer.Lookahead = la;

            // Anti-oclusión: el Deoccluder evita que la cámara atraviese túneles, pórticos y carteles.
            var deocc = go.AddComponent<CinemachineDeoccluder>();
            deocc.CollideAgainst = GameLayers.Mask(GameLayers.Environment, GameLayers.Hazard);
            deocc.IgnoreTag = GameTags.Player;
            deocc.TransparentLayers = 0;
            deocc.MinimumDistanceFromTarget = 2f;
            var avoid = deocc.AvoidObstacles;
            avoid.Enabled = true;
            avoid.DistanceLimit = 0f;
            avoid.MinimumOcclusionTime = 0f;
            avoid.CameraRadius = 0.6f;
            avoid.UseFollowTarget.Enabled = true;
            avoid.UseFollowTarget.YOffset = 0.3f;
            avoid.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PreserveCameraHeight;
            avoid.MaximumEffort = 4;
            avoid.SmoothingTime = 0.15f;
            avoid.Damping = 0.35f;
            avoid.DampingWhenOccluded = 0.05f;
            deocc.AvoidObstacles = avoid;

            // Temblor de cámara (Impulse)
            var listener = go.AddComponent<CinemachineImpulseListener>();
            listener.ApplyAfter = CinemachineCore.Stage.Noise;
            listener.ChannelMask = 1;
            listener.Gain = 1f;
            listener.Use2DDistance = false;
            listener.UseCameraSpace = true;
            var reaction = listener.ReactionSettings;
            reaction.AmplitudeGain = 1f; reaction.FrequencyGain = 1f; reaction.Duration = 1f;
            listener.ReactionSettings = reaction;
            var source = go.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition.ImpulseChannel = 1;
            source.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            source.ImpulseDefinition.ImpulseDuration = 0.25f;

            var fb = go.AddComponent<CameraFeedback>();
            fb.player = ship;
            fb.impulseSource = source;
        }

        static void BuildLevelLayout(Transform root)
        {
            // ---------------- 00 · TUTORIAL (0-320 m)
            var s0 = Group("00_Tutorial (0-320m)", root).transform;
            Message(s0, 40f, "WASD / STICK / RATÓN: mover la nave", 3f);
            Message(s0, 120f, "SHIFT / RB: TURBO    ·    CTRL / LB: FRENAR", 3f);
            Message(s0, 200f, "ESPACIO / A: TONEL (esquiva invulnerable)", 3f);
            Message(s0, 270f, "CLIC / J / RT: DISPARAR", 2.5f);
            StarArc(s0, 70f, 300f, 9f, 6f, 3.5f, 1.2f, 0f);
            Place(_boostRing, s0, new Vector3(0, 0, 170f));
            Place(_boostRing, s0, new Vector3(5f, 2f, 300f));
            for (int i = 0; i < 3; i++) Place(_meteor, s0, new Vector3(-6f + i * 6f, -2f + i * 2f, 285f + i * 6f), Quaternion.identity, 1f);

            // ---------------- 01 · CAMPO DE METEORITOS (320-820 m)
            var s1 = Group("01_CampoMeteoritos (320-820m)", root).transform;
            Message(s1, 330f, "¡CAMPO DE METEORITOS!", 2f);
            var s1h = Group("Peligros", s1).transform;
            for (int i = 0; i < 60; i++)
            {
                var p = FreeSpot(360f, 800f, 6.5f);
                var m = Place(_meteor, s1h, p, Quaternion.Euler(Rand(0, 360), Rand(0, 360), Rand(0, 360)), Rand(0.7f, 1.8f));
                var drift = m.AddComponent<Drifter>();
                drift.velocity = new Vector3(Rand(-1.2f, 1.2f), Rand(-0.8f, 0.8f), Rand(-3f, 0f));
            }
            var s1p = Group("Coleccionables", s1).transform;
            for (int c = 0; c < 3; c++)
            {
                var basePos = FreeSpot(380f + c * 140f, 430f + c * 140f, 5f, 8f, 4f);
                for (int k = 0; k < 2; k++) Place(_coin, s1p, basePos + new Vector3(k * 2.5f, 0, k * 5f));
            }
            StarArc(s1p, 600f, 700f, 10f, 3f, 3f, 0.5f, 1f);
            Place(_puShield, s1p, FreeSpot(540f, 560f, 6f, 6f, 3f));
            Place(_boostRing, s1, new Vector3(-4f, -2f, 760f));

            // ---------------- 02 · AUTOPISTA (820-1280 m)
            var s2 = Group("02_Autopista_RedOverdrive (820-1280m)", root).transform;
            Message(s2, 830f, "AUTOPISTA RED OVERDRIVE · ¡cuidado con las barreras!", 2.6f);
            var s2s = Group("Estructuras (Greybox)", s2).transform;
            foreach (float z in new[] { 880f, 1010f, 1150f, 1250f }) Place(_tollGate, s2s, new Vector3(0, 0, z));
            var s2h = Group("Peligros", s2).transform;
            Place(_laserBarrier, s2h, new Vector3(0, -1f, 940f));                                      // pasar por arriba o por abajo
            Place(_laserBarrier, s2h, new Vector3(0, 3f, 1080f));                                      // pasar por abajo
            var vert = Place(_laserBarrier, s2h, new Vector3(-4f, 0, 1200f), Quaternion.Euler(0, 0, 90f));   // barreras verticales
            vert.name += "_Vertical_A";
            var vert2 = Place(_laserBarrier, s2h, new Vector3(4f, 0, 1210f), Quaternion.Euler(0, 0, 90f));
            vert2.name += "_Vertical_B";
            for (int i = 0; i < 14; i++)
            {
                var p = FreeSpot(900f, 1270f, 9f, 10f, 5.5f);
                Place(_mine, s2h, p, Quaternion.Euler(0, 180, 0));
            }
            var s2p = Group("Coleccionables", s2).transform;
            for (int k = 0; k < 3; k++) Place(_coin, s2p, new Vector3(0, -4.5f, 960f + k * 6f));
            for (int k = 0; k < 3; k++) Place(_coin, s2p, new Vector3(0, -3f, 1100f + k * 6f));
            Place(_puRepair, s2p, new Vector3(0, 0, 1165f));
            StarArc(s2p, 1215f, 1270f, 6f, 1f, 1f, 0.3f, 0f);

            // ---------------- 03 · EMBOSCADA KAMIKAZE (1280-1680 m)
            var s3 = Group("03_EmboscadaKamikaze (1280-1680m)", root).transform;
            Message(s3, 1290f, "¡ALIENS KAMIKAZE! Dispárales o haz un TONEL", 2.8f);
            var s3p = Group("Coleccionables", s3).transform;
            Place(_puRapid, s3p, new Vector3(0, 1f, 1310f));
            Place(_boostRing, s3, new Vector3(0, -2f, 1480f));
            StarArc(s3p, 1500f, 1640f, 10f, 7f, 4f, 1f, 2f);
            var s3e = Group("Enemigos", s3).transform;
            float[] waves = { 1380f, 1440f, 1520f, 1580f, 1650f };
            foreach (float wz in waves)
            {
                int n = 2 + _rng.Next(2);
                for (int i = 0; i < n; i++)
                    Place(_kamikaze, s3e, new Vector3(Rand(-9f, 9f), Rand(-4f, 5f), wz + i * 4f));
            }
            for (int c = 0; c < 2; c++) Place(_coin, s3p, new Vector3(c == 0 ? -8f : 8f, 4f, 1600f));

            // ---------------- 04 · PERSECUCIÓN DE LA MAFIA (1680-2160 m)
            var s4 = Group("04_PersecucionMafia (1680-2160m)", root).transform;
            var s4e = Group("Enemigos", s4).transform;
            Place(_mafia, s4e, new Vector3(0f, 3f, 1840f), Quaternion.Euler(0, 180, 0));
            Place(_mafia, s4e, new Vector3(-6f, 1f, 2060f), Quaternion.Euler(0, 180, 0));
            for (int i = 0; i < 6; i++) Place(_kamikaze, s4e, new Vector3(Rand(-9f, 9f), Rand(-4f, 4f), Rand(1900f, 2140f)));
            var s4h = Group("Peligros", s4).transform;
            for (int i = 0; i < 16; i++)
            {
                var p = FreeSpot(1720f, 2150f, 9f);
                Place(_meteor, s4h, p, Quaternion.Euler(Rand(0, 360), Rand(0, 360), 0), Rand(0.6f, 1.3f));
            }
            var s4p = Group("Coleccionables", s4).transform;
            Place(_puShield, s4p, new Vector3(0, 0, 1760f));
            Place(_puRepair, s4p, new Vector3(0, 0, 2000f));
            for (int c = 0; c < 4; c++) Place(_coin, s4p, FreeSpot(1750f + c * 100f, 1790f + c * 100f, 5f, 8f, 4f));

            // ---------------- 05 · TÚNEL DE PEAJE (2160-2520 m)  → prueba de anti-oclusión de cámara
            var s5 = Group("05_TunelPeaje (2160-2520m)", root).transform;
            Message(s5, 2170f, "TÚNEL DE PEAJE ABANDONADO", 2f);
            var s5s = Group("Estructuras (Greybox)", s5).transform;
            for (float z = 2220f; z < 2500f; z += 40f) Place(_tunnelSegment, s5s, new Vector3(0, 0, z));
            var s5h = Group("Peligros", s5).transform;
            Place(_pipes, s5h, new Vector3(0, -3.5f, 2280f));
            Place(_pipes, s5h, new Vector3(0, 3.5f, 2360f));
            Place(_pipes, s5h, new Vector3(0, 0f, 2440f));
            for (int i = 0; i < 10; i++)
            {
                var p = FreeSpot(2230f, 2490f, 8f, 10f, 5f);
                Place(_debris, s5h, p, Quaternion.Euler(Rand(0, 360), Rand(0, 360), Rand(0, 360)));
            }
            var s5p = Group("Coleccionables", s5).transform;
            for (int c = 0; c < 4; c++) Place(_coin, s5p, new Vector3(0f, c % 2 == 0 ? 1.5f : -1.5f, 2300f + c * 45f));

            // ---------------- 06 · META (2520-2600 m)  → trigger de cambio de nivel
            var s6 = Group("06_Meta (2520-2600m)", root).transform;
            Message(s6, 2525f, "¡META A LA VISTA!", 2f);
            Place(_finishGate, s6, new Vector3(0, 0, LevelLength));
            StarArc(s6, 2530f, 2590f, 6f, 4f, 4f, 1f, 0f);

            // Carriles de aceleración delimitados por balizas de luz (toda la longitud del nivel)
            var lanes = Group("Balizas_Carril", root).transform;
            int idx = 0;
            for (float z = 0f; z <= LevelLength + 60f; z += 18f, idx++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var b = Place(_beacon, lanes, new Vector3(side * 12.5f, -8f, z));
                    var bl = b.GetComponent<Blinker>();
                    bl.frequency = 1.5f; bl.duty = 0.35f; bl.phase = -idx * 0.12f;
                    if (idx % 4 == 0)
                        foreach (var r in b.GetComponentsInChildren<Renderer>()) if (r.name == "Luz") r.sharedMaterial = _beaconMagenta;
                }
            }
        }

        static void BuildBackdrop(Transform root)
        {
            var c0 = Group("Capa0_Planetas (casi estática)", root).transform;
            Place(_planet, c0, new Vector3(-420f, 140f, 700f));
            Place(_planet, c0, new Vector3(520f, -60f, 900f), Quaternion.Euler(0, 40, 15), 0.6f);
            Place(_satellite, c0, new Vector3(-90f, 45f, 260f));

            var c1 = Group("Capa1_Cargueros_y_Peajes (lenta)", root).transform;
            for (int i = 0; i < 7; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Place(_freighter, c1, new Vector3(side * Rand(170f, 260f), Rand(-40f, 70f), 200f + i * 380f), Quaternion.Euler(Rand(-10, 10), Rand(0, 360), Rand(-15, 15)));
            }
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Place(_brokenToll, c1, new Vector3(side * Rand(140f, 200f), -60f, 400f + i * 600f), Quaternion.Euler(0, Rand(-30, 30), 0));
            }

            var c2 = Group("Capa2_CartelesHolograficos (media)", root).transform;
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                Place(_holoSign, c2, new Vector3(side * Rand(38f, 60f), Rand(-6f, 12f), 120f + i * 180f), Quaternion.Euler(0, -side * 25f, 0));
            }

            Place(_starfield, root, new Vector3(0, 0, 90f));
        }

        // ================================================================== MENÚ / RESULTADOS
        static void BuildMenuScene()
        {
            var scene = NewScene();
            SetupEnvironmentLighting(false);
            Lights(Group("--- ILUMINACION ---").transform);
            var cam = MainCamera(Group("--- CAMARAS ---").transform, false);
            cam.transform.position = new Vector3(0f, 1.2f, -9f);
            cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);

            var showcase = Group("Escaparate");
            var shipModel = new GameObject("Valkyria");
            shipModel.transform.SetParent(showcase.transform, false);
            shipModel.transform.position = new Vector3(0f, 0.2f, 0f);
            AddModel(shipModel.transform, "Nave_Valkyria", 4.5f, Vector3.zero);
            shipModel.AddComponent<Spinner>().degreesPerSecond = new Vector3(0, 25, 0);
            var planet = new GameObject("Planeta");
            planet.transform.SetParent(showcase.transform, false);
            planet.transform.position = new Vector3(14f, 5f, 30f);
            AddModel(planet.transform, "Planeta", 18f, new Vector3(-12, 0, 8));
            planet.AddComponent<Spinner>().degreesPerSecond = new Vector3(0, 6, 0);

            var ui = new GameObject("Menu");
            ui.AddComponent<PlayerInputReader>();
            AssignInput(ui.GetComponent<PlayerInputReader>());
            var menu = ui.AddComponent<MenuController>();
            menu.mode = MenuController.Mode.Title;
            new GameObject("Sfx").AddComponent<Sfx>();
            SaveSceneAt(scene, MenuScenePath);
        }

        static void BuildResultsScene()
        {
            var scene = NewScene();
            SetupEnvironmentLighting(false);
            Lights(Group("--- ILUMINACION ---").transform);
            var cam = MainCamera(Group("--- CAMARAS ---").transform, false);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var ui = new GameObject("Resultados");
            ui.AddComponent<PlayerInputReader>();
            AssignInput(ui.GetComponent<PlayerInputReader>());
            var menu = ui.AddComponent<MenuController>();
            menu.mode = MenuController.Mode.Results;
            var coin = new GameObject("Moneda");
            coin.transform.position = new Vector3(0f, -3.2f, 0f);
            AddModel(coin.transform, "Moneda_Rainbow", 2f, Vector3.zero);
            coin.AddComponent<Spinner>().degreesPerSecond = new Vector3(0, 90, 0);
            SaveSceneAt(scene, ResultsScenePath);
        }

        static void AssignInput(PlayerInputReader reader)
        {
#if ENABLE_INPUT_SYSTEM
            reader.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
#endif
        }
    }
}
