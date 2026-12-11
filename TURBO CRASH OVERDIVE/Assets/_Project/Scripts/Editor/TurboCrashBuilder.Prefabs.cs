using UnityEditor;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TurboCrash.EditorTools
{
    public static partial class TurboCrashBuilder
    {
        // Prefabs generados (rutas)
        static GameObject P(string sub, string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{sub}/{name}.prefab");

        static GameObject _fxExplosion, _fxSpark, _fxPickup, _fxBigExplosion;
        static GameObject _laserPlayer, _laserEnemy, _missile;
        static GameObject _player, _kamikaze, _mafia;
        static GameObject _meteor, _mine, _debris, _laserBarrier, _pipes;
        static GameObject _coin, _star, _puShield, _puRepair, _puRapid, _boostRing, _finishGate, _msgTrigger;
        static GameObject _tollGate, _tunnelSegment, _beacon, _holoSign, _freighter, _planet, _satellite, _brokenToll, _starfield;

        static void CreatePrefabs()
        {
            foreach (var sub in new[] { "FX", "Proyectiles", "Jugador", "Enemigos", "Peligros", "Coleccionables", "Triggers", "Escenario" })
                EnsureFolder($"{PrefabDir}/{sub}");

            _fxExplosion = Save(BuildExplosion("FX_Explosion", 40, new Color(1f, 0.48f, 0f), new Color(1f, 0.12f, 0.26f), 14f, 1.4f), "FX");
            _fxBigExplosion = Save(BuildExplosion("FX_ExplosionGrande", 90, new Color(1f, 0.7f, 0.2f), new Color(1f, 0.12f, 0.26f), 22f, 2.6f), "FX");
            _fxSpark = Save(BuildExplosion("FX_Chispa", 10, Color.white, new Color(0f, 0.94f, 1f), 9f, 0.5f), "FX");
            _fxPickup = Save(BuildExplosion("FX_Recoger", 24, new Color(0f, 0.94f, 1f), new Color(0.53f, 0.1f, 0.35f), 8f, 0.8f), "FX");

            _laserPlayer = Save(BuildLaser("Laser_Jugador", GameLayers.PlayerProjectile, _neonCyan, 0.35f, _fxSpark, true), "Proyectiles");
            _laserEnemy = Save(BuildLaser("Laser_Enemigo", GameLayers.EnemyProjectile, _neonRed, 0.45f, _fxSpark, false), "Proyectiles");
            _missile = Save(BuildMissile(), "Proyectiles");

            _player = Save(BuildPlayer(), "Jugador");

            _kamikaze = Save(BuildKamikaze(), "Enemigos");
            _mafia = Save(BuildMafia(), "Enemigos");

            _meteor = Save(BuildHazard("Peligro_Meteoro", "Meteoro", 3.2f, 3, 60, true, new Vector3(13, 27, 9)), "Peligros");
            _mine = Save(BuildHazard("Peligro_MinaCohete", "Cohete_Mina", 3.0f, 2, 80, true, new Vector3(0, 0, 90)), "Peligros");
            _debris = Save(BuildHazard("Peligro_PlacaMetalica", "Placa_Metalica", 4.0f, 2, 40, false, new Vector3(20, 35, 10)), "Peligros");
            _laserBarrier = Save(BuildLaserBarrier(), "Peligros");
            _pipes = Save(BuildPipes(), "Peligros");

            _coin = Save(BuildPickup("Moneda_Rainbow", "Moneda_Rainbow", PickupType.Coin, 1.8f, 100, Vector3.zero), "Coleccionables");
            _star = Save(BuildPickup("Estrella", "Estrella", PickupType.Star, 1.3f, 10, Vector3.zero), "Coleccionables");
            _puShield = Save(BuildPickup("PowerUp_Escudo", "PowerUp_Escudo", PickupType.ShieldPowerUp, 2.4f, 200, Vector3.zero), "Coleccionables");
            _puRepair = Save(BuildPickup("PowerUp_Reparar", "PowerUp_Reparar", PickupType.RepairPowerUp, 2.4f, 200, Vector3.zero), "Coleccionables");
            _puRapid = Save(BuildPickup("PowerUp_DisparoRapido", "PowerUp_Disparo", PickupType.RapidFirePowerUp, 2.4f, 200, Vector3.zero), "Coleccionables");

            _boostRing = Save(BuildBoostRing(), "Triggers");
            _finishGate = Save(BuildFinishGate(), "Triggers");
            _msgTrigger = Save(BuildMessageTrigger(), "Triggers");

            _tollGate = Save(BuildTollGate(), "Escenario");
            _tunnelSegment = Save(BuildTunnelSegment(), "Escenario");
            _beacon = Save(BuildBeacon(), "Escenario");
            _holoSign = Save(BuildHoloSign(), "Escenario");
            _freighter = Save(BuildDecor("Fondo_Carguero", "Cohete_Carguero", 70f, new Vector3(0, 90, 0), 0.8f, new Vector3(0, 0, 2)), "Escenario");
            _planet = Save(BuildDecor("Fondo_Planeta", "Planeta", 260f, new Vector3(-12, 0, 8), 0.985f, new Vector3(0, 4, 0)), "Escenario");
            _satellite = Save(BuildDecor("Fondo_Satelite", "Satelite", 18f, Vector3.zero, 0.7f, new Vector3(5, 12, 3)), "Escenario");
            _brokenToll = Save(BuildBrokenMegaStructure(), "Escenario");
            _starfield = Save(BuildStarfield(), "Escenario");
            AssetDatabase.SaveAssets();
        }

        static GameObject Save(GameObject go, string sub)
        {
            string path = $"{PrefabDir}/{sub}/{go.name}.prefab";
            var asset = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return asset;
        }

        // ------------------------------------------------------------------ HELPERS
        static GameObject NewGO(string name, Transform parent = null, int layer = 0)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.layer = layer;
            return go;
        }

        /// <summary>Instancia un FBX, lo escala para que su mayor dimensión sea targetSize y centra su pivote.</summary>
        static Transform AddModel(Transform parent, string fbx, float targetSize, Vector3 euler, string name = "Mesh")
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/{fbx}.fbx");
            GameObject inst;
            if (src != null) inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            else
            {
                Debug.LogWarning($"[TurboCrash] No se encontró {fbx}.fbx, se usa un cubo de greybox.");
                inst = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(inst.GetComponent<Collider>());
                inst.GetComponent<Renderer>().sharedMaterial = _greybox;
            }
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(euler);
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            Bounds b = LocalBounds(parent, inst);
            float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (max > 0.0001f) inst.transform.localScale = Vector3.one * (targetSize / max);
            b = LocalBounds(parent, inst);
            inst.transform.localPosition -= b.center;
            return inst.transform;
        }

        /// <summary>Bounds de los renderers de "go" expresados en el espacio local de "space".</summary>
        static Bounds LocalBounds(Transform space, GameObject go)
        {
            bool has = false;
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center, e = mb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!has) { bounds = new Bounds(p, Vector3.zero); has = true; } else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Material mat, Vector3 pos, Vector3 scale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        static Rigidbody Kinematic(GameObject go)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            return rb;
        }

        static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        // ------------------------------------------------------------------ FX
        static GameObject BuildExplosion(string name, int count, Color a, Color b, float speed, float size)
        {
            var go = NewGO(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count * 2;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = size * 0.3f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(a, 0.25f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.15f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleAdd;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            go.AddComponent<AutoDestroy>().lifetime = 2f;
            return go;
        }

        // ------------------------------------------------------------------ PROYECTILES
        static GameObject BuildLaser(string name, int layer, Material mat, float radius, GameObject impact, bool player)
        {
            var go = NewGO(name, null, layer);
            var vis = Prim(PrimitiveType.Capsule, "Visual", go.transform, mat, Vector3.zero, player ? new Vector3(0.18f, 1.1f, 0.18f) : new Vector3(0.5f, 0.9f, 0.5f));
            vis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.05f;
            trail.widthMultiplier = player ? 0.25f : 0.4f;
            trail.sharedMaterial = _trailMat;
            trail.startColor = player ? new Color(0f, 0.94f, 1f, 0.9f) : new Color(1f, 0.12f, 0.26f, 0.9f);
            trail.endColor = new Color(trail.startColor.r, trail.startColor.g, trail.startColor.b, 0f);
            var p = go.AddComponent<Projectile>();
            p.damage = 1;
            p.radius = radius;
            p.impactPrefab = impact;
            SetLayer(go, layer);
            NoShadows(go);
            return go;
        }

        static GameObject BuildMissile()
        {
            var go = NewGO("Misil_Mafia", null, GameLayers.EnemyProjectile);
            var model = NewGO("Model", go.transform);
            AddModel(model.transform, "Misil", 2.0f, Vector3.zero);
            Prim(PrimitiveType.Sphere, "Propulsor", go.transform, _neonOrange, new Vector3(0, 0, -1.0f), Vector3.one * 0.35f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.35f; trail.widthMultiplier = 0.45f; trail.sharedMaterial = _trailMat;
            trail.startColor = new Color(1f, 0.48f, 0f, 0.9f); trail.endColor = new Color(1f, 0.12f, 0.26f, 0f);
            Kinematic(go);
            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 2; col.radius = 0.4f; col.height = 2.0f;
            var d = go.AddComponent<Destructible>();
            d.maxHealth = 1; d.scoreValue = 25; d.explosionPrefab = _fxExplosion; d.explosionScale = 0.6f; d.punchTarget = model.transform;
            var cd = go.AddComponent<ContactDamage>();
            cd.damage = 1; cd.destroySelfOnContact = true;
            go.AddComponent<HomingMissile>();
            SetLayer(go, GameLayers.EnemyProjectile);
            return go;
        }

        // ------------------------------------------------------------------ JUGADOR
        static GameObject BuildPlayer()
        {
            var tuning = Tuning;
            var go = NewGO("Nave_Valkyria_Jugador", null, GameLayers.Player);
            go.tag = GameTags.Player;
            var banking = NewGO("Banking", go.transform);
            var animRoot = NewGO("AnimRoot", banking.transform);
            var model = NewGO("Model", animRoot.transform);
            var mesh = AddModel(model.transform, "Nave_Valkyria", 3.4f, Vector3.zero);

            var bounds = LocalBounds(go.transform, mesh.gameObject);
            // Propulsores con estela
            var engines = new[] { new Vector3(-0.55f, 0.05f, -bounds.extents.z), new Vector3(0.55f, 0.05f, -bounds.extents.z) };
            foreach (var e in engines)
            {
                var glow = Prim(PrimitiveType.Sphere, "Propulsor", model.transform, _neonCyan, e, Vector3.one * 0.35f);
                var trail = glow.AddComponent<TrailRenderer>();
                trail.time = 0.14f; trail.widthMultiplier = 0.3f; trail.minVertexDistance = 0.3f; trail.sharedMaterial = _trailMat;
                trail.startColor = new Color(0f, 0.94f, 1f, 0.8f); trail.endColor = new Color(0f, 0.47f, 1f, 0f);
            }
            var shield = Prim(PrimitiveType.Sphere, "Escudo", banking.transform, _shieldMat, Vector3.zero, Vector3.one * (bounds.size.magnitude * 0.75f));
            var muzzleL = NewGO("Cañon_L", banking.transform); muzzleL.transform.localPosition = new Vector3(-0.9f, -0.1f, bounds.extents.z);
            var muzzleR = NewGO("Cañon_R", banking.transform); muzzleR.transform.localPosition = new Vector3(0.9f, -0.1f, bounds.extents.z);

            var animator = animRoot.AddComponent<Animator>();
            animator.runtimeAnimatorController = _playerController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Kinematic(go);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = bounds.center;
            box.size = Vector3.Scale(bounds.size, new Vector3(tuning.hitboxScale, Mathf.Max(0.6f, tuning.hitboxScale), tuning.hitboxScale));

            var input = go.AddComponent<PlayerInputReader>();
#if ENABLE_INPUT_SYSTEM
            input.actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
#endif
            var ctrl = go.AddComponent<PlayerShipController>();
            var health = go.AddComponent<PlayerHealth>();
            var weapon = go.AddComponent<PlayerWeapon>();

            ctrl.tuning = tuning; ctrl.bankingPivot = banking.transform; ctrl.animator = animator; ctrl.weapon = weapon; ctrl.health = health;
            health.tuning = tuning; health.shieldVisual = shield; health.explosionPrefab = _fxBigExplosion;
            health.blinkRenderers = model.GetComponentsInChildren<Renderer>(true);
            weapon.tuning = tuning; weapon.projectilePrefab = _laserPlayer.GetComponent<Projectile>(); weapon.muzzles = new[] { muzzleL.transform, muzzleR.transform };

            SetLayer(go, GameLayers.Player);
            return go;
        }

        // ------------------------------------------------------------------ ENEMIGOS
        static GameObject BuildKamikaze()
        {
            var go = NewGO("Enemigo_AlienKamikaze", null, GameLayers.Enemy);
            var model = NewGO("Model", go.transform);
            AddModel(model.transform, "Alien_Kamikaze", 2.4f, Vector3.zero);
            var warn = Prim(PrimitiveType.Sphere, "LuzAviso", model.transform, _neonRed, new Vector3(0, 1.3f, 0), Vector3.one * 0.6f);
            var lightGo = NewGO("PuntoLuzAviso", go.transform);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.12f, 0.26f); light.range = 10f; light.intensity = 4f;
            Kinematic(go);
            var col = go.AddComponent<SphereCollider>(); col.radius = 1.15f;
            var d = go.AddComponent<Destructible>();
            d.maxHealth = 2; d.scoreValue = 150; d.explosionPrefab = _fxExplosion; d.punchTarget = model.transform;
            var cd = go.AddComponent<ContactDamage>(); cd.damage = 1; cd.destroySelfOnContact = true;
            var k = go.AddComponent<KamikazeAlien>();
            k.warningLight = warn.GetComponent<Renderer>(); k.warningPointLight = light; k.model = model.transform;
            SetLayer(go, GameLayers.Enemy);
            return go;
        }

        static GameObject BuildMafia()
        {
            var go = NewGO("Enemigo_NaveMafia", null, GameLayers.Enemy);
            var model = NewGO("Model", go.transform);
            var mesh = AddModel(model.transform, "Nave_Mafia", 7.5f, Vector3.zero);
            var b = LocalBounds(go.transform, mesh.gameObject);
            Kinematic(go);
            var box = go.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size * 0.85f;
            var muzzles = new Transform[3];
            float[] xs = { 0f, -b.extents.x * 0.6f, b.extents.x * 0.6f };
            for (int i = 0; i < 3; i++)
            {
                var m = NewGO("Cañon_" + i, go.transform);
                m.transform.localPosition = new Vector3(xs[i], 0f, b.extents.z + 0.5f);
                muzzles[i] = m.transform;
            }
            var lightGo = NewGO("LuzMotor", go.transform);
            lightGo.transform.localPosition = new Vector3(0, 0, -b.extents.z);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.48f, 0f); light.range = 14f; light.intensity = 3f;
            var d = go.AddComponent<Destructible>();
            d.maxHealth = 14; d.scoreValue = 600; d.explosionPrefab = _fxBigExplosion; d.punchTarget = model.transform;
            var cd = go.AddComponent<ContactDamage>(); cd.damage = 1;
            var mafia = go.AddComponent<MafiaShip>();
            mafia.missilePrefab = _missile.GetComponent<HomingMissile>();
            mafia.laserPrefab = _laserEnemy.GetComponent<Projectile>();
            mafia.muzzles = muzzles;
            SetLayer(go, GameLayers.Enemy);
            return go;
        }

        // ------------------------------------------------------------------ PELIGROS
        static GameObject BuildHazard(string name, string fbx, float size, int hp, int score, bool sphere, Vector3 spin)
        {
            var go = NewGO(name, null, GameLayers.Hazard);
            var model = NewGO("Model", go.transform);
            var mesh = AddModel(model.transform, fbx, size, Vector3.zero);
            var b = LocalBounds(go.transform, mesh.gameObject);
            Kinematic(go);
            if (sphere) { var s = go.AddComponent<SphereCollider>(); s.radius = Mathf.Min(b.extents.x, Mathf.Min(b.extents.y, b.extents.z)) * 0.95f + size * 0.05f; }
            else { var bc = go.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size * 0.85f; }
            var d = go.AddComponent<Destructible>();
            d.maxHealth = hp; d.scoreValue = score; d.explosionPrefab = _fxExplosion; d.punchTarget = model.transform;
            var cd = go.AddComponent<ContactDamage>(); cd.damage = 1; cd.destroySelfOnContact = true;
            var sp = model.AddComponent<Spinner>(); sp.degreesPerSecond = spin;
            SetLayer(go, GameLayers.Hazard);
            return go;
        }

        static GameObject BuildLaserBarrier()
        {
            // Barrera láser entre dos señales STOP. Se escala en X en la escena (ancho del carril).
            var go = NewGO("Peligro_BarreraLaser", null, GameLayers.Hazard);
            var beam = Prim(PrimitiveType.Cube, "Haz", go.transform, _neonRed, Vector3.zero, new Vector3(26f, 0.6f, 0.6f), true);
            var blink = beam.AddComponent<Blinker>(); blink.frequency = 9f; blink.duty = 0.8f;
            var cd = beam.AddComponent<ContactDamage>(); cd.damage = 1; cd.continuous = true; cd.continuousInterval = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                var post = NewGO(s < 0 ? "Señal_L" : "Señal_R", go.transform);
                post.transform.localPosition = new Vector3(s * 13.6f, 0f, 0f);
                AddModel(post.transform, "Senal_STOP", 5f, new Vector3(0, 180, 0));
            }
            var light = NewGO("Luz", go.transform).AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.12f, 0.26f); light.range = 16f; light.intensity = 3f;
            SetLayer(go, GameLayers.Hazard);
            NoShadows(go);
            return go;
        }

        static GameObject BuildPipes()
        {
            // Tuberías que cruzan el túnel (sólidas, capa Environment, dañan al contacto).
            var go = NewGO("Peligro_Tuberias", null, GameLayers.Environment);
            var model = NewGO("Model", go.transform);
            var mesh = AddModel(model.transform, "Tubos", 7f, Vector3.zero);
            var b = LocalBounds(go.transform, mesh.gameObject);
            var pipe = Prim(PrimitiveType.Cylinder, "Tubo", go.transform, _greyboxDark, new Vector3(0, 0, 0), new Vector3(1.3f, 15f, 1.3f), true);
            pipe.transform.localRotation = Quaternion.Euler(0, 0, 90);
            model.transform.localPosition = new Vector3(0, b.extents.y, 0);
            var cd = pipe.AddComponent<ContactDamage>(); cd.damage = 1;
            SetLayer(go, GameLayers.Environment);
            return go;
        }

        // ------------------------------------------------------------------ COLECCIONABLES / TRIGGERS
        static GameObject BuildPickup(string name, string fbx, PickupType type, float size, int score, Vector3 euler)
        {
            var go = NewGO("Coleccionable_" + name, null, GameLayers.Pickup);
            var visual = NewGO("Model", go.transform);
            AddModel(visual.transform, fbx, size, euler);
            var col = go.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = size * 0.75f;
            var p = go.AddComponent<Pickup>();
            p.type = type; p.scoreValue = score; p.visual = visual.transform; p.collectFxPrefab = _fxPickup;
            p.magnetRadius = type == PickupType.Coin || type == PickupType.Star ? 6f : 4f;
            p.spinSpeed = type == PickupType.Star ? 200f : 110f;
            if (type != PickupType.Coin && type != PickupType.Star)
            {
                var light = NewGO("Luz", go.transform).AddComponent<Light>();
                light.type = LightType.Point; light.range = 7f; light.intensity = 2.5f;
                light.color = type == PickupType.ShieldPowerUp ? new Color(0f, 0.94f, 1f) : type == PickupType.RepairPowerUp ? new Color(0.3f, 1f, 0.5f) : new Color(1f, 0.48f, 0f);
            }
            SetLayer(go, GameLayers.Pickup);
            NoShadows(go);
            return go;
        }

        static GameObject BuildBoostRing()
        {
            var go = NewGO("Trigger_AnilloEstelar", null, GameLayers.Trigger);
            var visual = NewGO("Model", go.transform);
            AddModel(visual.transform, "Anillo_Estelar", 9f, Vector3.zero);
            var inner = Prim(PrimitiveType.Cylinder, "Brillo", visual.transform, _shieldMat, Vector3.zero, new Vector3(8f, 0.02f, 8f));
            inner.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(7f, 7f, 3f);
            var r = go.AddComponent<BoostRing>(); r.visual = visual.transform;
            var light = NewGO("Luz", go.transform).AddComponent<Light>();
            light.type = LightType.Point; light.range = 14f; light.intensity = 2f; light.color = new Color(1f, 0.5f, 0.6f);
            SetLayer(go, GameLayers.Trigger);
            NoShadows(go);
            return go;
        }

        static GameObject BuildFinishGate()
        {
            var go = NewGO("Trigger_AroMeta_CambioNivel", null, GameLayers.Trigger);
            var visual = NewGO("Model", go.transform);
            AddModel(visual.transform, "Aro_Meta", 34f, Vector3.zero);
            var sp = visual.AddComponent<Spinner>(); sp.degreesPerSecond = new Vector3(0, 0, 25);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(40f, 26f, 4f);
            go.AddComponent<LevelExitTrigger>();
            var light = NewGO("Luz", go.transform).AddComponent<Light>();
            light.type = LightType.Point; light.range = 60f; light.intensity = 4f; light.color = new Color(0f, 0.94f, 1f);
            SetLayer(go, GameLayers.Trigger);
            return go;
        }

        static GameObject BuildMessageTrigger()
        {
            var go = NewGO("Trigger_MensajeHUD", null, GameLayers.Trigger);
            var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(40f, 24f, 2f);
            go.AddComponent<HudMessageTrigger>();
            return go;
        }

        // ------------------------------------------------------------------ ESCENARIO (Greybox + modelos)
        static GameObject BuildTollGate()
        {
            // Pórtico de peaje (greybox) con semáforo y cartel colgados: el cartel queda entre cámara y nave → prueba de anti-oclusión.
            var go = NewGO("Estructura_PorticoPeaje", null, GameLayers.Environment);
            Prim(PrimitiveType.Cube, "Pilar_L", go.transform, _greybox, new Vector3(-17f, 0f, 0f), new Vector3(3f, 30f, 5f), true);
            Prim(PrimitiveType.Cube, "Pilar_R", go.transform, _greybox, new Vector3(17f, 0f, 0f), new Vector3(3f, 30f, 5f), true);
            var beam = Prim(PrimitiveType.Cube, "Viga", go.transform, _greyboxDark, new Vector3(0f, 12f, 0f), new Vector3(37f, 3f, 5f), true);
            var neon = Prim(PrimitiveType.Cube, "NeonViga", go.transform, _neonCyan, new Vector3(0f, 10.4f, -2.6f), new Vector3(34f, 0.25f, 0.1f));
            var sem = NewGO("Semaforo", go.transform); sem.transform.localPosition = new Vector3(-6f, 8.2f, -1f);
            AddModel(sem.transform, "Semaforo", 6f, new Vector3(0, 180, 0));
            var sign = NewGO("Cartel", go.transform); sign.transform.localPosition = new Vector3(6f, 8.6f, -1f);
            AddModel(sign.transform, "Cartel_Holografico", 4.5f, new Vector3(0, 180, 0));
            var signCol = sign.AddComponent<BoxCollider>(); signCol.size = new Vector3(4.5f, 3.9f, 0.6f);
            foreach (var c in go.GetComponentsInChildren<Collider>()) if (c.gameObject != sign) c.gameObject.AddComponent<ContactDamage>();
            SetLayer(go, GameLayers.Environment);
            return go;
        }

        static GameObject BuildTunnelSegment()
        {
            // Segmento de túnel de 40 m: techo bajo (la cámara chocaría → CinemachineDeoccluder la recoloca).
            var go = NewGO("Estructura_TunelSegmento40m", null, GameLayers.Environment);
            float len = 40f;
            Prim(PrimitiveType.Cube, "Techo", go.transform, _greyboxDark, new Vector3(0f, 9f, 0f), new Vector3(30f, 2f, len), true);
            Prim(PrimitiveType.Cube, "Suelo", go.transform, _greyboxDark, new Vector3(0f, -9f, 0f), new Vector3(30f, 2f, len), true);
            Prim(PrimitiveType.Cube, "Pared_L", go.transform, _greybox, new Vector3(-14f, 0f, 0f), new Vector3(2f, 20f, len), true);
            Prim(PrimitiveType.Cube, "Pared_R", go.transform, _greybox, new Vector3(14f, 0f, 0f), new Vector3(2f, 20f, len), true);
            for (int i = 0; i < 2; i++)
            {
                float z = -len / 2f + 10f + i * 20f;
                Prim(PrimitiveType.Cube, "Anillo_Luz_T" + i, go.transform, _neonMagenta, new Vector3(0f, 7.9f, z), new Vector3(26f, 0.2f, 0.4f));
                Prim(PrimitiveType.Cube, "Anillo_Luz_L" + i, go.transform, _neonCyan, new Vector3(-12.9f, 0f, z), new Vector3(0.2f, 15f, 0.4f));
                Prim(PrimitiveType.Cube, "Anillo_Luz_R" + i, go.transform, _neonCyan, new Vector3(12.9f, 0f, z), new Vector3(0.2f, 15f, 0.4f));
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.gameObject.AddComponent<ContactDamage>();
            var light = NewGO("Luz", go.transform).AddComponent<Light>();
            light.type = LightType.Point; light.range = 30f; light.intensity = 1.6f; light.color = new Color(0.6f, 0.2f, 1f);
            SetLayer(go, GameLayers.Environment);
            return go;
        }

        static GameObject BuildBeacon()
        {
            var go = NewGO("Baliza_Carril", null, GameLayers.Background);
            var lamp = Prim(PrimitiveType.Cube, "Luz", go.transform, _beaconCyan, Vector3.zero, new Vector3(0.6f, 0.6f, 2.2f));
            Prim(PrimitiveType.Cube, "Base", go.transform, _greyboxDark, new Vector3(0, -0.6f, 0), new Vector3(1f, 0.6f, 2.6f));
            go.AddComponent<Blinker>().target = lamp.GetComponent<Renderer>();
            SetLayer(go, GameLayers.Background);
            NoShadows(go);
            return go;
        }

        static GameObject BuildHoloSign()
        {
            // Capa 2 del parallax: cartel holográfico averiado "ERROR DE RUTA".
            var go = NewGO("Fondo_CartelHolografico", null, GameLayers.Background);
            AddModel(go.transform, "Cartel_Holografico", 16f, new Vector3(0, 180, 0));
            var panel = Prim(PrimitiveType.Quad, "PanelTexto", go.transform, _holoPanel, new Vector3(0, 9.5f, -0.6f), new Vector3(15f, 3f, 1f));
            panel.transform.localRotation = Quaternion.Euler(0, 0, 0);
            var textGo = NewGO("Texto", go.transform);
            textGo.transform.localPosition = new Vector3(0, 9.5f, -0.8f);
            var tm = textGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font; tm.text = "ERROR DE RUTA"; tm.fontSize = 64; tm.characterSize = 0.18f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(1f, 0.12f, 0.26f);
            textGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            var bl = textGo.AddComponent<Blinker>(); bl.frequency = 1.3f; bl.duty = 0.85f; bl.glitchiness = 0.25f;
            go.AddComponent<ParallaxLayer>().followFactor = 0.45f;
            SetLayer(go, GameLayers.Background);
            NoShadows(go);
            return go;
        }

        static GameObject BuildDecor(string name, string fbx, float size, Vector3 euler, float parallax, Vector3 spin)
        {
            var go = NewGO(name, null, GameLayers.Background);
            var model = NewGO("Model", go.transform);
            AddModel(model.transform, fbx, size, euler);
            if (spin != Vector3.zero) model.AddComponent<Spinner>().degreesPerSecond = spin;
            go.AddComponent<ParallaxLayer>().followFactor = parallax;
            SetLayer(go, GameLayers.Background);
            NoShadows(go);
            return go;
        }

        static GameObject BuildBrokenMegaStructure()
        {
            // Capa 1: silueta de mega-estructura de peaje partida por la mitad.
            var go = NewGO("Fondo_PeajeRoto", null, GameLayers.Background);
            Prim(PrimitiveType.Cube, "Pilar", go.transform, _greyboxDark, new Vector3(-30f, 0f, 0f), new Vector3(14f, 120f, 14f));
            var a = Prim(PrimitiveType.Cube, "VigaRota", go.transform, _greyboxDark, new Vector3(5f, 55f, 0f), new Vector3(70f, 12f, 12f));
            a.transform.localRotation = Quaternion.Euler(0, 0, -8f);
            var b = Prim(PrimitiveType.Cube, "Fragmento", go.transform, _greyboxDark, new Vector3(58f, 30f, 4f), new Vector3(30f, 10f, 10f));
            b.transform.localRotation = Quaternion.Euler(10, 15, 32f);
            Prim(PrimitiveType.Cube, "Neon", go.transform, _neonMagenta, new Vector3(5f, 48.5f, -6.2f), new Vector3(60f, 0.8f, 0.2f)).transform.localRotation = Quaternion.Euler(0, 0, -8f);
            go.AddComponent<ParallaxLayer>().followFactor = 0.8f;
            SetLayer(go, GameLayers.Background);
            NoShadows(go);
            return go;
        }

        static GameObject BuildStarfield()
        {
            // Polvo estelar que pasa junto a la nave (sensación de velocidad).
            var go = NewGO("Fondo_PolvoEstelar", null, GameLayers.Background);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 5f; main.playOnAwake = true;
            main.startLifetime = 4f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.9f, 1f), new Color(0.9f, 0.6f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3000;
            var em = ps.emission; em.rateOverTime = 450f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(90f, 55f, 40f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _particleAdd;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.cameraVelocityScale = 0.06f;
            r.lengthScale = 1f;
            r.velocityScale = 0f;
            var follow = go.AddComponent<FollowRail>(); follow.offset = new Vector3(0, 0, 90f);
            SetLayer(go, GameLayers.Background);
            return go;
        }
    }
}
