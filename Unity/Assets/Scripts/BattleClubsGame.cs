using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ILHA FINAL - Battle Royale 3D em terceira pessoa.
// Jogo original: mundo, personagens, loot, bots, zona segura, minimapa e
// controles mobile sao criados neste unico arquivo. As superficies preferem
// texturas PBR reais CC0 (Poly Haven) em Resources/Textures, baixadas pelo
// BattleClubsProjectSetup durante o build; se alguma nao existir, o jogo usa
// a textura procedural equivalente gerada aqui (fallback, nunca quebra).
// A cena pode comecar vazia: BattleClubsProjectSetup cria a cena e adiciona
// este componente; todo o resto e construido em tempo de execucao.
namespace BattleClubs
{
    public enum GameState { Menu, Playing, Victory, Defeat }
    public enum LootKind { Pistol, Smg, Rifle, Shotgun, Ammo, Medkit, Armor }

    public class WeaponDef
    {
        public LootKind Kind;
        public string Name;
        public float Damage;
        public float FireInterval;
        public int Magazine;
        public float Range;
        public float ReloadTime;
        public int Pellets;
        public float Spread;
        public int Rank;

        public WeaponDef(LootKind kind, string name, float damage, float interval,
            int magazine, float range, float reload, int pellets, float spread, int rank)
        {
            Kind = kind; Name = name; Damage = damage; FireInterval = interval;
            Magazine = magazine; Range = range; ReloadTime = reload;
            Pellets = pellets; Spread = spread; Rank = rank;
        }
    }

    public class Obstacle
    {
        public Vector3 Min;
        public Vector3 Max;
        public Obstacle(Vector3 center, Vector3 size)
        {
            Min = center - size * 0.5f;
            Max = center + size * 0.5f;
        }
    }

    public class LootItem
    {
        public LootKind Kind;
        public GameObject Root;
        public Vector3 Position;
        public float BaseY;
        public bool Taken;
    }

    public class Tracer
    {
        public GameObject Root;
        public float Life;
    }

    // Pegada na areia (decal em pool, some com fade).
    public class Footprint
    {
        public GameObject Root;
        public MeshRenderer Renderer;
        public float Life;
    }

    // Personagem humanoide arredondado montado com primitivas suaves de baixa
    // contagem de vertices (esferas/capsulas/cilindros proprios), com pivos de
    // ombro, cotovelo, quadril e joelho para animacao procedural de corrida.
    public class CharacterRig
    {
        public GameObject Root;
        public Transform Body;       // inclina ao correr / cai ao morrer
        public Transform Torso;
        public Transform Head;
        public Transform ShoulderL, ShoulderR;
        public Transform ElbowL, ElbowR;
        public Transform HipL, HipR;
        public Transform KneeL, KneeR;
        public Transform GunRoot;
        public Transform Muzzle;
        public float Phase;
        public float DeathT;         // 0 vivo, 1 caido

        public void Animate(float speed01, float dt, bool aiming)
        {
            Phase += dt * Mathf.Lerp(2.2f, 11f, speed01);
            float swing = Mathf.Sin(Phase) * Mathf.Lerp(0.06f, 0.85f, speed01);
            float swing2 = Mathf.Sin(Phase + Mathf.PI) * Mathf.Lerp(0.06f, 0.85f, speed01);
            float bob = Mathf.Abs(Mathf.Sin(Phase)) * 0.07f * speed01;

            if (Body != null)
            {
                Vector3 p = Body.localPosition;
                p.y = bob;
                Body.localPosition = p;
                float lean = Mathf.Lerp(2f, 14f, speed01);
                Body.localRotation = Quaternion.Euler(lean, 0f, Mathf.Sin(Phase) * 2.5f * speed01);
            }
            if (HipL != null) HipL.localRotation = Quaternion.Euler(swing * 55f, 0f, 0f);
            if (HipR != null) HipR.localRotation = Quaternion.Euler(swing2 * 55f, 0f, 0f);
            if (KneeL != null) KneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -swing) * 70f + 4f, 0f, 0f);
            if (KneeR != null) KneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, -swing2) * 70f + 4f, 0f, 0f);

            if (aiming)
            {
                // Braco direito estendido segurando a arma, esquerdo de apoio.
                if (ShoulderR != null) ShoulderR.localRotation = Quaternion.Euler(-82f, 0f, -6f);
                if (ElbowR != null) ElbowR.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                if (ShoulderL != null) ShoulderL.localRotation = Quaternion.Euler(-68f, 0f, 22f);
                if (ElbowL != null) ElbowL.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            }
            else
            {
                if (ShoulderL != null) ShoulderL.localRotation = Quaternion.Euler(swing2 * 48f, 0f, 7f);
                if (ShoulderR != null) ShoulderR.localRotation = Quaternion.Euler(swing * 48f, 0f, -7f);
                if (ElbowL != null) ElbowL.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, swing2) * 35f, 0f, 0f);
                if (ElbowR != null) ElbowR.localRotation = Quaternion.Euler(-18f - Mathf.Max(0f, swing) * 35f, 0f, 0f);
            }
            if (Head != null)
                Head.localRotation = Quaternion.Euler(-Mathf.Lerp(2f, 10f, speed01), Mathf.Sin(Phase * 0.5f) * 3f, 0f);
        }

        public void AnimateDeath(float dt)
        {
            DeathT = Mathf.Min(1f, DeathT + dt * 2.2f);
            float t = DeathT * DeathT * (3f - 2f * DeathT);
            if (Body != null)
            {
                Body.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -88f, t), 0f, Mathf.Lerp(0f, 12f, t));
                Vector3 p = Body.localPosition;
                p.y = Mathf.Lerp(0f, 0.22f, t);
                Body.localPosition = p;
            }
        }
    }

    public class Bot
    {
        public CharacterRig Rig;
        public Vector3 Position;
        public float Yaw;
        public float Health = 100f;
        public float Armor;
        public bool Alive = true;
        public WeaponDef Weapon;
        public int AmmoInMag;
        public float ShootCooldown;
        public float ThinkTimer;
        public Vector3 MoveTarget;
        public float StrafeDir = 1f;
        public float Speed = 4.6f;
        public string Name = "Bot";
        public float JumpOffset;
        public float VerticalVelocity;
        public float StepAccum;   // distancia desde a ultima pegada
        public bool LeftFoot;
    }

    public partial class BattleClubsGame : MonoBehaviour
    {
        // ---------- Constantes do mundo ----------
        const float IslandRadius = 215f;
        const float WorldSize = 520f;
        const int BotCount = 19;

        static readonly WeaponDef[] Weapons =
        {
            new WeaponDef(LootKind.Pistol,  "Pistola",        16f, 0.34f, 12, 55f, 1.1f, 1, 0.020f, 1),
            new WeaponDef(LootKind.Smg,     "Submetralhadora",11f, 0.095f,32, 48f, 1.5f, 1, 0.045f, 2),
            new WeaponDef(LootKind.Rifle,   "Rifle",          24f, 0.16f, 30, 85f, 1.8f, 1, 0.018f, 3),
            new WeaponDef(LootKind.Shotgun, "Escopeta",       11f, 0.85f, 6,  26f, 2.2f, 6, 0.085f, 2),
        };

        static readonly string[] BotNames =
        {
            "Rafa", "Leo", "Maya", "Enzo", "Luna", "Kaique", "Bia", "Davi", "Sofia",
            "Lucas", "Gabi", "Pedro", "Alice", "Bruno", "Clara", "Thiago", "Julia",
            "Felipe", "Marina"
        };

        // ---------- Estado geral ----------
        GameState state = GameState.Menu;
        Camera cam;
        Transform camTransform;
        Light sun;
        System.Random rng = new System.Random(20261221);

        Dictionary<string, Material> materials = new Dictionary<string, Material>();
        Dictionary<string, Texture2D> realTextures = new Dictionary<string, Texture2D>();
        bool usingRealFabric;
        Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        List<Obstacle> obstacles = new List<Obstacle>();
        List<LootItem> loots = new List<LootItem>();
        List<Bot> bots = new List<Bot>();
        List<Tracer> tracers = new List<Tracer>();
        List<Footprint> footprints = new List<Footprint>();
        int footprintCursor;
        Material footprintMaterial;
        MaterialPropertyBlock footprintBlock;
        Transform worldRoot;
        Transform lootRoot;
        Transform fxRoot;
        Material waterMaterial;
        GameObject zoneWall;

        // ---------- Jogador ----------
        CharacterRig playerRig;
        Vector3 playerPos;
        float playerYaw;
        float camYaw;
        float camPitch = 14f;
        float playerHealth = 100f;
        float playerArmor;
        int medkits = 1;
        WeaponDef playerWeapon;
        WeaponDef[] weaponSlots = new WeaponDef[2];
        int[] slotAmmo = new int[2];
        int activeSlot;
        float swapCooldown;
        bool crouching;
        int coverWalls = 3;
        bool backpackOpen;
        int ammoInMag;
        int ammoReserve = 60;
        float fireCooldown;
        float reloadTimer;
        float healTimer;
        float jumpOffset;
        float verticalVelocity;
        bool grounded = true;
        float playerSpeed01;
        float playerStepAccum;    // distancia desde a ultima pegada
        bool playerLeftFoot;
        int kills;
        int placement;
        float damageFlash;
        float spawnProtection; // segundos sem dano de bots no inicio
        float hitmarkerTimer;
        string message = "";
        float messageTimer;
        string killFeed = "";
        float killFeedTimer;

        // ---------- Zona segura ----------
        Vector3 zoneCenter = Vector3.zero;
        float zoneRadius = 205f;
        Vector3 zoneFromCenter;
        float zoneFromRadius;
        Vector3 zoneToCenter;
        float zoneToRadius;
        int zonePhase;
        float zoneTimer = 35f;
        bool zoneShrinking;
        static readonly float[] ZoneRadii = { 205f, 130f, 78f, 42f, 20f, 9f };
        static readonly float[] ZoneWait = { 35f, 28f, 24f, 20f, 16f, 9999f };
        static readonly float[] ZoneShrinkTime = { 22f, 18f, 15f, 12f, 10f, 1f };

        // ---------- Entrada (toque/teclado) ----------
        int joyTouchId = -1;
        Vector2 joyOrigin;
        Vector2 joyValue;
        int camTouchId = -1;
        Vector2 lastCamTouch;
        bool fireHeld;
        bool runHeld;

        // ---------- HUD ----------
        Texture2D whiteTex;
        Texture2D circleTex;
        Texture2D minimapTex;
        GUIStyle styleTitle, styleBig, styleNormal, styleSmall, styleButton, styleCenter;
        bool stylesReady;
        float menuOrbit;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.shadowDistance = 95f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 2;
            QualitySettings.vSyncCount = 0;
            UnityEngine.Random.InitState(20261221);
        }

        void Start()
        {
            BuildEnvironment();
            BuildMaterials();
            BuildMeshes();
            BuildWorld();
            SpawnLoot();
            SpawnPlayerAndBots();
            BuildZoneWall();
            BuildHudTextures();
            SetState(GameState.Menu);
            ShowMessage("Bem-vindo a Ilha Final!", 3f);
        }

        void SetState(GameState s)
        {
            state = s;
            if (s == GameState.Playing)
            {
                camYaw = playerYaw;
                camPitch = 14f;
                spawnProtection = 8f;
            }
        }

        float Rand(float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        int RandInt(int minInclusive, int maxExclusive)
        {
            return rng.Next(minInclusive, maxExclusive);
        }

        // =====================================================================
        // TEXTURAS PROCEDURAIS REALISTAS
        // =====================================================================
        delegate Color TexPainter(float u, float v);
        delegate float HeightPainter(float u, float v);

        // GLSL smoothstep(min,max,x): 0 abaixo de min, 1 acima de max (inverso se min>max).
        // Mathf.SmoothStep interpola entre from/to -- NAO usar direto como smoothstep.
        static float SStep(float min, float max, float x)
        {
            float t = Mathf.Clamp01((x - min) / (max - min));
            return t * t * (3f - 2f * t);
        }

        float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.55f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, y * freq) * amp;
                norm += amp;
                amp *= 0.55f;
                freq *= 2.13f;
            }
            return sum / norm;
        }

        float Grain(float u, float v, float scale, float seed)
        {
            // Ruido fino deterministico para grao de areia/concreto/tecido.
            float x = Mathf.Floor(u * scale) + seed * 131f;
            float y = Mathf.Floor(v * scale) + seed * 57f;
            float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        Texture2D MakeTexture(string name, int size, TexPainter painter)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.name = name;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    pixels[y * size + x] = painter(u, v);
                }
            }
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 6;
            tex.Apply(true, false);
            return tex;
        }

        Texture2D MakeNormalMap(string name, int size, HeightPainter height, float strength)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.name = name;
            Color[] pixels = new Color[size * size];
            float e = 1f / size;
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float hl = height(u - e, v), hr = height(u + e, v);
                    float hd = height(u, v - e), hu = height(u, v + e);
                    Vector3 n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 6;
            tex.Apply(true, false);
            return tex;
        }

        Material MakeMaterial(string key, Texture2D tex, Texture2D normal, Color tint,
            float gloss, float metallic, Vector2 tiling)
        {
            Shader shader = Shader.Find("Standard");
            Material m = new Material(shader);
            m.name = key;
            m.color = tint;
            if (tex != null)
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", tiling);
            }
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", tiling);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metallic);
            materials[key] = m;
            return m;
        }

        // Textura real CC0 (Poly Haven) em Assets/Resources/Textures, ex.
        // "Textures/grass_diff". Retorna null se nao foi baixada no build.
        Texture2D LoadRealTexture(string mapName)
        {
            Texture2D tex;
            if (realTextures.TryGetValue(mapName, out tex)) return tex;
            tex = Resources.Load<Texture2D>("Textures/" + mapName);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 8;
            }
            realTextures[mapName] = tex;
            return tex;
        }

        bool HasRealTexture(string mapName)
        {
            return LoadRealTexture(mapName) != null;
        }

        // Material que prefere o conjunto PBR real da superficie (ex. "grass"
        // -> grass_diff/grass_nor/grass_ao) e cai para as texturas procedurais
        // quando o download nao aconteceu. O mapa _rough nao e usado em tempo
        // de execucao: o shader Standard nao tem slot de roughness, entao o
        // brilho e o escalar "gloss" (smoothness) de cada material.
        Material MakeRealMaterial(string key, string surface, Texture2D fallbackTex,
            Texture2D fallbackNormal, Color tint, float gloss, float metallic,
            Vector2 tiling, float bumpScale)
        {
            Texture2D diff = LoadRealTexture(surface + "_diff");
            if (key == "fabricBase" && diff != null) usingRealFabric = true;
            Texture2D tex = diff != null ? diff : fallbackTex;
            Texture2D normal = LoadRealTexture(surface + "_nor");
            if (normal == null) normal = fallbackNormal;
            Texture2D ao = LoadRealTexture(surface + "_ao");

            Material m = new Material(Shader.Find("Standard"));
            m.name = key;
            m.color = tint;
            if (tex != null)
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", tiling);
            }
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", tiling);
                m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (ao != null)
            {
                m.SetTexture("_OcclusionMap", ao);
                m.SetTextureScale("_OcclusionMap", tiling);
                m.SetFloat("_OcclusionStrength", 1f);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metallic);
            materials[key] = m;
            return m;
        }

        Material PlainMaterial(string key, Color color, float gloss, float metallic)
        {
            if (materials.ContainsKey(key)) return materials[key];
            return MakeMaterial(key, null, null, color, gloss, metallic, Vector2.one);
        }

        void BuildMaterials()
        {
            // ---- Grama: base verde com manchas secas, terra e laminas finas ----
            Texture2D grassTex = HasRealTexture("grass_diff") ? null : MakeTexture("Grama", 256, (u, v) =>
            {
                float patch = Fbm(u * 6f + 10f, v * 6f + 10f, 4);
                float blades = Fbm(u * 90f, v * 90f, 2);
                float dry = SStep(0.62f, 0.85f, Fbm(u * 3f + 40f, v * 3f, 3));
                Color lush = new Color(0.16f, 0.38f, 0.13f);
                Color light = new Color(0.35f, 0.55f, 0.20f);
                Color dryC = new Color(0.55f, 0.48f, 0.24f);
                Color c = Color.Lerp(lush, light, patch * 0.8f + blades * 0.35f);
                c = Color.Lerp(c, dryC, dry * 0.65f);
                float g = Grain(u, v, 256f, 1f);
                return c * (0.88f + g * 0.24f);
            });
            Texture2D grassN = HasRealTexture("grass_nor") ? null : MakeNormalMap("GramaN", 128,
                (u, v) => Fbm(u * 60f, v * 60f, 3), 1.4f);

            // ---- Areia: grao fino, ondulacoes e conchas claras ----
            Texture2D sandTex = HasRealTexture("sand_diff") ? null : MakeTexture("Areia", 256, (u, v) =>
            {
                float ripple = Mathf.Sin((u * 22f + Fbm(u * 4f, v * 4f, 3) * 3f) * Mathf.PI) * 0.5f + 0.5f;
                float g = Grain(u, v, 320f, 2f);
                Color baseC = new Color(0.82f, 0.70f, 0.48f);
                Color dark = new Color(0.66f, 0.53f, 0.34f);
                Color c = Color.Lerp(dark, baseC, 0.45f + ripple * 0.35f + Fbm(u * 8f, v * 8f, 3) * 0.3f);
                if (g > 0.985f) c = new Color(0.95f, 0.90f, 0.80f);
                return c * (0.90f + g * 0.20f);
            });
            Texture2D sandN = HasRealTexture("sand_nor") ? null : MakeNormalMap("AreiaN", 128,
                (u, v) => Mathf.Sin(u * 70f + Fbm(u * 5f, v * 5f, 2) * 6f) * 0.5f + Grain(u, v, 160f, 3f) * 0.4f, 1.1f);

            // ---- Terra / caminho ----
            Texture2D dirtTex = MakeTexture("Terra", 256, (u, v) =>
            {
                float n = Fbm(u * 10f + 70f, v * 10f, 4);
                float g = Grain(u, v, 220f, 4f);
                Color c = Color.Lerp(new Color(0.32f, 0.23f, 0.14f), new Color(0.52f, 0.39f, 0.24f), n);
                if (g > 0.97f) c = new Color(0.55f, 0.52f, 0.48f); // pedrinhas
                return c * (0.85f + g * 0.3f);
            });

            // ---- Pedra com musgo ----
            Texture2D rockTex = HasRealTexture("rock_diff") ? null : MakeTexture("Pedra", 256, (u, v) =>
            {
                float n = Fbm(u * 7f + 20f, v * 7f + 20f, 5);
                float crack = Mathf.Abs(Fbm(u * 5f + 90f, v * 5f, 3) - 0.5f);
                Color c = Color.Lerp(new Color(0.30f, 0.30f, 0.31f), new Color(0.58f, 0.57f, 0.54f), n);
                if (crack < 0.015f) c *= 0.45f;
                float moss = SStep(0.6f, 0.8f, Fbm(u * 6f + 5f, v * 6f + 60f, 3));
                c = Color.Lerp(c, new Color(0.22f, 0.38f, 0.16f), moss * 0.55f);
                return c * (0.88f + Grain(u, v, 260f, 5f) * 0.24f);
            });
            Texture2D rockN = HasRealTexture("rock_nor") ? null : MakeNormalMap("PedraN", 128,
                (u, v) => Fbm(u * 9f + 20f, v * 9f + 20f, 5), 2.2f);

            // ---- Concreto com rachaduras, sujeira e juntas ----
            Texture2D concreteTex = HasRealTexture("concrete_diff") ? null : MakeTexture("Concreto", 256, (u, v) =>
            {
                float n = Fbm(u * 9f + 33f, v * 9f, 4);
                Color c = Color.Lerp(new Color(0.48f, 0.48f, 0.47f), new Color(0.68f, 0.67f, 0.64f), n);
                float crack = Mathf.Abs(Fbm(u * 4f + 120f, v * 4f + 8f, 3) - 0.5f);
                if (crack < 0.008f) c *= 0.5f;
                float stain = SStep(0.65f, 0.9f, Fbm(u * 3f + 80f, v * 3f, 3));
                c = Color.Lerp(c, new Color(0.36f, 0.34f, 0.30f), stain * 0.5f);
                if (u < 0.012f || v < 0.012f) c *= 0.55f; // junta entre placas
                return c * (0.90f + Grain(u, v, 300f, 6f) * 0.2f);
            });
            Texture2D concreteN = HasRealTexture("concrete_nor") ? null : MakeNormalMap("ConcretoN", 128,
                (u, v) => Fbm(u * 14f + 33f, v * 14f, 3) + Grain(u, v, 180f, 6f) * 0.3f, 1.2f);

            // ---- Madeira: tabuas com veios, nos e desgaste ----
            Texture2D woodTex = HasRealTexture("wood_diff") ? null : MakeTexture("Madeira", 256, (u, v) =>
            {
                float plank = Mathf.Floor(v * 5f);
                float plankTone = Grain(plank * 0.37f, 0.11f, 1f, 7f) * 0.25f;
                float vein = Fbm(u * 3f + plank * 7f, v * 46f, 3);
                Color c = Color.Lerp(new Color(0.42f, 0.27f, 0.14f), new Color(0.66f, 0.46f, 0.26f),
                    vein * 0.75f + plankTone);
                float pv = v * 5f - plank;
                if (pv < 0.045f) c *= 0.42f;                    // fresta entre tabuas
                float knot = Vector2.Distance(new Vector2(u, v),
                    new Vector2(Grain(plank, 0.3f, 1f, 8f), (plank + 0.5f) / 5f));
                if (knot < 0.035f) c = Color.Lerp(new Color(0.25f, 0.15f, 0.07f), c, knot / 0.035f);
                return c * (0.90f + Grain(u, v, 240f, 9f) * 0.2f);
            });
            Texture2D woodN = HasRealTexture("wood_nor") ? null : MakeNormalMap("MadeiraN", 128, (u, v) =>
            {
                float plank = Mathf.Floor(v * 5f);
                float pv = v * 5f - plank;
                return Fbm(u * 3f + plank * 7f, v * 46f, 2) + (pv < 0.045f ? -0.8f : 0f);
            }, 1.6f);

            // ---- Metal do galpao: chapas onduladas, ferrugem e rebites ----
            Texture2D metalTex = HasRealTexture("metal_diff") ? null : MakeTexture("MetalGalpao", 256, (u, v) =>
            {
                float wave = Mathf.Sin(u * Mathf.PI * 24f) * 0.5f + 0.5f;
                Color c = Color.Lerp(new Color(0.34f, 0.40f, 0.44f), new Color(0.55f, 0.62f, 0.66f), wave);
                float rust = SStep(0.58f, 0.85f, Fbm(u * 6f + 15f, v * 6f + 44f, 4));
                c = Color.Lerp(c, new Color(0.48f, 0.26f, 0.13f), rust * 0.75f);
                float streak = SStep(0.7f, 0.95f, Fbm(u * 40f, v * 2f, 2));
                c = Color.Lerp(c, new Color(0.40f, 0.24f, 0.14f), streak * rust * 0.6f);
                if (v < 0.02f || v > 0.98f) c *= 0.6f;
                return c;
            });
            Texture2D metalN = HasRealTexture("metal_nor") ? null : MakeNormalMap("MetalN", 128,
                (u, v) => Mathf.Sin(u * Mathf.PI * 24f) * 0.5f + 0.5f, 2.4f);

            // ---- Parede de casa: reboco com tijolos aparecendo ----
            Texture2D wallTex = (HasRealTexture("plaster_diff") && HasRealTexture("brick_diff")) ? null : MakeTexture("Parede", 256, (u, v) =>
            {
                float n = Fbm(u * 8f + 51f, v * 8f, 4);
                Color c = Color.Lerp(new Color(0.78f, 0.72f, 0.60f), new Color(0.88f, 0.83f, 0.72f), n);
                float brickArea = SStep(0.68f, 0.8f, Fbm(u * 2.5f + 99f, v * 2.5f, 3));
                float row = Mathf.Floor(v * 14f);
                float offset = (row % 2f) * 0.5f;
                float bx = (u * 6f + offset) % 1f;
                float by = (v * 14f) % 1f;
                Color brick = new Color(0.62f, 0.32f, 0.22f) * (0.85f + Grain(u, v, 200f, 10f) * 0.3f);
                if (bx < 0.06f || by < 0.12f) brick = new Color(0.72f, 0.68f, 0.60f);
                c = Color.Lerp(c, brick, brickArea);
                float grime = SStep(0.25f, 0f, v);
                c = Color.Lerp(c, new Color(0.42f, 0.40f, 0.34f), grime * 0.45f);
                return c;
            });
            Texture2D wallN = (HasRealTexture("plaster_nor") && HasRealTexture("brick_nor")) ? null : MakeNormalMap("ParedeN", 128,
                (u, v) => Fbm(u * 10f + 51f, v * 10f, 3), 1.0f);

            // ---- Telha de barro ----
            Texture2D roofTex = HasRealTexture("roof_diff") ? null : MakeTexture("Telha", 256, (u, v) =>
            {
                float col = Mathf.Sin(u * Mathf.PI * 16f) * 0.5f + 0.5f;
                float row = (v * 7f) % 1f;
                Color c = Color.Lerp(new Color(0.45f, 0.20f, 0.12f), new Color(0.72f, 0.36f, 0.20f),
                    col * 0.7f + Fbm(u * 6f, v * 6f, 3) * 0.3f);
                if (row < 0.14f) c *= 0.55f;
                return c * (0.9f + Grain(u, v, 220f, 11f) * 0.2f);
            });
            Texture2D roofN = HasRealTexture("roof_nor") ? null : MakeNormalMap("TelhaN", 128,
                (u, v) => Mathf.Sin(u * Mathf.PI * 16f) * 0.5f + ((v * 7f) % 1f) * 0.4f, 2.0f);

            // ---- Folhas / copa ----
            Texture2D leafTex = MakeTexture("Folha", 256, (u, v) =>
            {
                float n = Fbm(u * 14f + 77f, v * 14f, 4);
                float veins = Fbm(u * 60f, v * 60f, 2);
                Color c = Color.Lerp(new Color(0.05f, 0.22f, 0.06f), new Color(0.38f, 0.62f, 0.20f),
                    n * 0.85f + veins * 0.45f);
                float speck = Grain(u, v, 260f, 12f);
                if (speck > 0.82f) c = Color.Lerp(c, new Color(0.55f, 0.75f, 0.30f), 0.6f);
                if (speck < 0.18f) c *= 0.55f;
                return c * (0.80f + speck * 0.4f);
            });

            // ---- Tronco ----
            Texture2D barkTex = MakeTexture("Tronco", 256, (u, v) =>
            {
                float rings = Mathf.Sin(v * Mathf.PI * 30f + Fbm(u * 4f, v * 4f, 2) * 4f) * 0.5f + 0.5f;
                Color c = Color.Lerp(new Color(0.30f, 0.21f, 0.13f), new Color(0.52f, 0.40f, 0.27f),
                    rings * 0.6f + Fbm(u * 12f, v * 12f, 3) * 0.4f);
                return c;
            });
            Texture2D barkN = MakeNormalMap("TroncoN", 128,
                (u, v) => Mathf.Sin(v * Mathf.PI * 30f) * 0.5f + Fbm(u * 12f, v * 12f, 2) * 0.5f, 1.8f);

            // ---- Tecido (roupas): trama fina, usado com tint de cor ----
            Texture2D fabricTex = HasRealTexture("fabric_diff") ? null : MakeTexture("Tecido", 128, (u, v) =>
            {
                float weave = ((Mathf.Floor(u * 64f) + Mathf.Floor(v * 64f)) % 2f) * 0.08f;
                float n = Fbm(u * 10f + 3f, v * 10f, 3) * 0.16f;
                float s = 0.82f + weave + n;
                return new Color(s, s, s);
            });
            Texture2D fabricN = HasRealTexture("fabric_nor") ? null : MakeNormalMap("TecidoN", 64,
                (u, v) => ((Mathf.Floor(u * 32f) + Mathf.Floor(v * 32f)) % 2f), 0.7f);

            // ---- Pele: tom base com variacao sutil (tint define o tom) ----
            Texture2D skinTex = MakeTexture("Pele", 128, (u, v) =>
            {
                float n = Fbm(u * 8f + 21f, v * 8f, 3);
                float s = 0.92f + n * 0.12f;
                return new Color(s, s * 0.97f, s * 0.94f);
            });

            // ---- Agua ----
            Texture2D waterTex = MakeTexture("Agua", 256, (u, v) =>
            {
                float waves = Fbm(u * 7f + 60f, v * 7f, 4);
                float sparkle = Mathf.Pow(Fbm(u * 26f, v * 26f, 2), 3f);
                Color c = Color.Lerp(new Color(0.05f, 0.32f, 0.45f), new Color(0.16f, 0.55f, 0.62f), waves);
                c += new Color(sparkle, sparkle, sparkle) * 0.35f;
                return c;
            });
            Texture2D waterN = MakeNormalMap("AguaN", 128,
                (u, v) => Fbm(u * 9f + 60f, v * 9f, 4), 1.5f);


            // Materiais do mundo (reutilizados em tudo)
            // Grama real Grass001 (ambientCG, ja verde): tint quase neutro,
            // so um realce. (O tint verde forte era para o leafy_grass bege.)
            MakeRealMaterial("grass", "grass", grassTex, grassN,
                new Color(0.95f, 1.14f, 0.85f), 0.05f, 0f, new Vector2(180f, 180f), 1.4f);
            MakeRealMaterial("sand", "sand", sandTex, sandN, Color.white, 0.08f, 0f,
                new Vector2(80f, 80f), 1.2f);
            MakeMaterial("dirt", dirtTex, null, Color.white, 0.03f, 0f, new Vector2(18f, 18f));
            MakeRealMaterial("rock", "rock", rockTex, rockN, Color.white, 0.12f, 0f,
                new Vector2(6f, 6f), 1.8f);
            MakeRealMaterial("concrete", "concrete", concreteTex, concreteN, Color.white,
                0.10f, 0f, new Vector2(9f, 9f), 1.6f);
            MakeRealMaterial("wood", "wood", woodTex, woodN, Color.white, 0.15f, 0f,
                new Vector2(4f, 4f), 1.6f);
            MakeRealMaterial("woodDark", "wood", woodTex, woodN,
                new Color(0.72f, 0.62f, 0.55f), 0.12f, 0f, new Vector2(3f, 3f), 1.6f);
            // Metal enferrujado: pouco metalico (ferrugem nao reflete como metal).
            MakeRealMaterial("metal", "metal", metalTex, metalN,
                new Color(1.25f, 0.88f, 0.68f), 0.22f, 0.05f,
                new Vector2(14f, 7f), 1.9f);
            // Casa de madeira: tabuas marrons naturais (weathered_brown_planks
            // 2K baixado no CI como woodhouse_*), tint branco = cor de madeira
            // normal, SEM pintura colorida. Tiling para tabua de ~0,5 m.
            MakeRealMaterial("woodHouse", "woodhouse", woodTex, woodN,
                Color.white, 0.12f, 0f, new Vector2(2.5f, 1.6f), 1.8f);
            // Casa de bloco/tijolo: reboco limpo painted_plaster_wall 2K
            // (plaster_* no CI), base neutra clara; os clones coloridos
            // (verde/azul/amarelo/rosa/branco) sao a pintura por cima.
            // Tijolo real vai na chamine e detalhes.
            MakeRealMaterial("wall", "plaster", wallTex, wallN,
                new Color(1.45f, 1.38f, 1.22f), 0.06f, 0f,
                new Vector2(5f, 3.3f), 1.9f);
            // Faixa da base da parede: mesmo reboco, tingido de terra/umidade,
            // para a casa nao parecer uma caixa limpa flutuando no terreno.
            MakeRealMaterial("wallBase", "plaster", wallTex, wallN,
                new Color(0.74f, 0.69f, 0.57f), 0.05f, 0f,
                new Vector2(5f, 0.8f), 2.2f);
            MakeRealMaterial("brick", "brick", wallTex, wallN, Color.white, 0.06f, 0f,
                new Vector2(3f, 4.5f), 1.8f);
            // Telha de barro com relevo bem forte: o normal map real precisa
            // aparecer de longe, nao virar uma mancha laranja lisa.
            MakeRealMaterial("roof", "roof", roofTex, roofN,
                new Color(1.35f, 1.05f, 0.85f), 0.22f, 0f,
                new Vector2(9f, 6f), 3.0f);
            // Calcada em volta da casa: concreto rachado em escala de placa
            // (o material "concrete" repete 9x e some na laje grande).
            MakeRealMaterial("sidewalk", "concrete", concreteTex, concreteN,
                new Color(0.84f, 0.83f, 0.79f), 0.08f, 0f,
                new Vector2(2.6f, 2.6f), 2.4f);
            MakeMaterial("leaf", leafTex, MakeNormalMap("FolhaN", 128, (u, v) => Fbm(u * 40f + 77f, v * 40f, 3), 1.8f), Color.white, 0.05f, 0f, new Vector2(9f, 9f));
            MakeMaterial("leafPalm", leafTex, null, new Color(0.85f, 1.05f, 0.80f), 0.05f, 0f, new Vector2(3f, 1.5f));
            MakeMaterial("bark", barkTex, barkN, Color.white, 0.05f, 0f, new Vector2(2f, 4f));
            // Estrada: concreto rachado claro (cracked_concrete 2K, surface
            // "concrete") como na referencia -- nada de asfalto escuro.
            // Tint cinza 0.75, tiling fino (UV da rua: u=largura, v=comprimento/7)
            // e relevo forte para as rachaduras aparecerem.
            MakeRealMaterial("asphalt", "concrete", concreteTex, concreteN,
                new Color(0.75f, 0.75f, 0.75f), 0.08f, 0f, new Vector2(2f, 2f), 2.0f);

            // Agua realista: shader proprio (turquesa na beira, azul no
            // fundo, espuma animada na costa, brilho do sol). Se o shader
            // nao entrar no build, cai no material Standard de antes.
            Shader waterShader = Shader.Find("BattleClubs/Water");
            if (waterShader != null)
            {
                waterMaterial = new Material(waterShader);
                // Foto real aerial_beach_01 (baixada no CI como water_*):
                // base de cor/espuma das ondas. Sem ela, o shader usa
                // so o turquesa por profundidade (fallback atual).
                Texture2D beachDiff = LoadRealTexture("water_diff");
                if (beachDiff != null)
                {
                    waterMaterial.SetTexture("_MainTex", beachDiff);
                    waterMaterial.SetFloat("_PhotoStrength", 1f);
                }
                Texture2D beachNor = LoadRealTexture("water_nor");
                if (beachNor != null)
                    waterMaterial.SetTexture("_BumpMap", beachNor);
                materials["water"] = waterMaterial;
            }
            else
            {
                waterMaterial = MakeMaterial("water", waterTex, waterN,
                    new Color(0.75f, 0.95f, 1f, 0.82f), 0.85f, 0.1f, new Vector2(40f, 40f));
                SetTransparent(waterMaterial, 0.82f);
            }

            // Guardados para roupas/pele dos personagens
            materials["fabricTexHolder"] = MakeRealMaterial("fabricBase", "fabric",
                fabricTex, fabricN, Color.white, 0.08f, 0f, new Vector2(2f, 2f), 0.5f);
            materials["skinBase"] = MakeMaterial("skinBase", skinTex, null,
                Color.white, 0.25f, 0f, Vector2.one);

            PlainMaterial("gunMetal", new Color(0.16f, 0.17f, 0.19f), 0.55f, 0.75f);
            PlainMaterial("gunGrip", new Color(0.25f, 0.18f, 0.12f), 0.2f, 0.1f);
            // Vidro escuro e refletivo: base quase preta azulada, brilho alto
            // para pegar o reflexo do sol e um toque de ceu na emissao (sem
            // isso, sem mapa de reflexo no cenario, o vidro vira preto fosco).
            PlainMaterial("glass", new Color(0.05f, 0.10f, 0.14f), 0.96f, 0.85f);
            materials["glass"].SetColor("_EmissionColor", new Color(0.10f, 0.17f, 0.23f));
            materials["glass"].EnableKeyword("_EMISSION");
            // Molduras, cantos, beiral e peitoris das casas.
            PlainMaterial("trim", new Color(0.96f, 0.93f, 0.85f), 0.25f, 0f);
            PlainMaterial("white", new Color(0.95f, 0.95f, 0.93f), 0.3f, 0f);
            PlainMaterial("black", new Color(0.08f, 0.08f, 0.09f), 0.3f, 0f);
            PlainMaterial("redCross", new Color(0.85f, 0.12f, 0.12f), 0.3f, 0f);
            PlainMaterial("cloud", new Color(1f, 1f, 1f), 0f, 0f);
            PlainMaterial("muzzle", new Color(1f, 0.75f, 0.25f), 0f, 0f);
            materials["muzzle"].SetColor("_EmissionColor", new Color(1f, 0.6f, 0.15f) * 2.2f);
            materials["muzzle"].EnableKeyword("_EMISSION");
            PlainMaterial("tracer", new Color(1f, 0.85f, 0.4f), 0f, 0f);
            materials["tracer"].SetColor("_EmissionColor", new Color(1f, 0.8f, 0.3f) * 1.8f);
            materials["tracer"].EnableKeyword("_EMISSION");
        }

        void SetTransparent(Material m, float alpha)
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            Color c = m.color;
            c.a = alpha;
            m.color = c;
        }

        Material FabricMaterial(string key, Color tint)
        {
            if (materials.ContainsKey(key)) return materials[key];
            Material baseMat = materials["fabricBase"];
            Material m = new Material(baseMat);
            m.name = key;
            // A juta real e bege: compensa o tint para a cor da roupa/mochila
            // continuar sendo a cor pedida (regata branca nao vira bege).
            m.color = usingRealFabric
                ? new Color(Mathf.Min(tint.r * 1.55f, 2.4f),
                            Mathf.Min(tint.g * 1.80f, 2.4f),
                            Mathf.Min(tint.b * 2.30f, 2.4f), tint.a)
                : tint;
            materials[key] = m;
            return m;
        }

        Material SkinMaterial(string key, Color tint)
        {
            if (materials.ContainsKey(key)) return materials[key];
            Material m = new Material(materials["skinBase"]);
            m.name = key;
            m.color = tint;
            materials[key] = m;
            return m;
        }

        // =====================================================================
        // MESHES SUAVES DE BAIXA CONTAGEM (para nao parecer quadrado nem pesar)
        // =====================================================================
        void BuildMeshes()
        {
            meshes["sphere"] = MakeSphere(16, 12);
            meshes["sphereLow"] = MakeSphere(10, 8);
            meshes["capsule"] = MakeCapsule(12, 5);
            meshes["cylinder"] = MakeCylinder(14, false);
            meshes["cone"] = MakeCylinder(12, true);
            meshes["box"] = MakeBox();
            meshes["quad"] = MakeQuad();
        }

        Mesh MakeSphere(int radial, int rings)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                float y = Mathf.Cos(phi) * 0.5f;
                float rad = Mathf.Sin(phi) * 0.5f;
                for (int s = 0; s <= radial; s++)
                {
                    float theta = 2f * Mathf.PI * s / radial;
                    Vector3 p = new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad);
                    verts.Add(p);
                    normals.Add(p.normalized);
                    uvs.Add(new Vector2((float)s / radial, 1f - (float)r / rings));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < radial; s++)
                {
                    int a = r * (radial + 1) + s;
                    int b = a + radial + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(b); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
            return FinishMesh("EsferaSuave", verts, normals, uvs, tris);
        }

        Mesh MakeCapsule(int radial, int capRings)
        {
            // Capsula de raio 0.5 e altura total 1 (cilindro central + calotas).
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            int rows = capRings * 2 + 2;
            for (int r = 0; r <= rows; r++)
            {
                float y, rad;
                if (r <= capRings)
                {
                    float phi = Mathf.PI * 0.5f * r / capRings; // calota superior
                    y = 0.25f + Mathf.Cos(phi) * 0.25f;
                    rad = Mathf.Sin(phi) * 0.5f;
                }
                else if (r == capRings + 1)
                {
                    y = -0.25f; rad = 0.5f;
                }
                else
                {
                    float phi = Mathf.PI * 0.5f * (r - capRings - 1) / capRings;
                    y = -0.25f - Mathf.Sin(phi) * 0.25f;
                    rad = Mathf.Cos(phi) * 0.5f;
                }
                for (int s = 0; s <= radial; s++)
                {
                    float theta = 2f * Mathf.PI * s / radial;
                    Vector3 p = new Vector3(Mathf.Cos(theta) * rad, y, Mathf.Sin(theta) * rad);
                    verts.Add(p);
                    Vector3 center = new Vector3(0f, Mathf.Clamp(y, -0.25f, 0.25f), 0f);
                    Vector3 n = p - center;
                    normals.Add(n.sqrMagnitude > 0.0001f ? n.normalized : Vector3.up);
                    uvs.Add(new Vector2((float)s / radial, (float)r / rows));
                }
            }
            for (int r = 0; r < rows; r++)
            {
                for (int s = 0; s < radial; s++)
                {
                    int a = r * (radial + 1) + s;
                    int b = a + radial + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(b); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
            return FinishMesh("CapsulaSuave", verts, normals, uvs, tris);
        }

        Mesh MakeCylinder(int radial, bool cone)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            float topRad = cone ? 0.02f : 0.5f;
            for (int s = 0; s <= radial; s++)
            {
                float theta = 2f * Mathf.PI * s / radial;
                float cx = Mathf.Cos(theta), cz = Mathf.Sin(theta);
                verts.Add(new Vector3(cx * topRad, 0.5f, cz * topRad));
                verts.Add(new Vector3(cx * 0.5f, -0.5f, cz * 0.5f));
                Vector3 n = new Vector3(cx, cone ? 0.45f : 0f, cz).normalized;
                normals.Add(n); normals.Add(n);
                uvs.Add(new Vector2((float)s / radial, 1f));
                uvs.Add(new Vector2((float)s / radial, 0f));
            }
            for (int s = 0; s < radial; s++)
            {
                int a = s * 2;
                tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
                tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2);
            }
            // Tampas simples (leque)
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.5f, 0f)); normals.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -0.5f, 0f)); normals.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < radial; s++)
            {
                tris.Add(topCenter); tris.Add(s * 2 + 2); tris.Add(s * 2);
                tris.Add(botCenter); tris.Add(s * 2 + 1); tris.Add(s * 2 + 3);
            }
            return FinishMesh(cone ? "Cone" : "Cilindro", verts, normals, uvs, tris);
        }

        Mesh MakeBox()
        {
            // Caixa unitaria com UV por face (para textura de parede/madeira).
            Vector3[] corners =
            {
                new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f),
                new Vector3(0.5f,0.5f,-0.5f),   new Vector3(-0.5f,0.5f,-0.5f),
                new Vector3(-0.5f,-0.5f,0.5f),  new Vector3(0.5f,-0.5f,0.5f),
                new Vector3(0.5f,0.5f,0.5f),    new Vector3(-0.5f,0.5f,0.5f),
            };
            int[][] faces =
            {
                new[]{4,5,6,7}, new[]{1,0,3,2}, new[]{5,1,2,6},
                new[]{0,4,7,3}, new[]{7,6,2,3}, new[]{0,1,5,4},
            };
            Vector3[] faceNormals =
            {
                Vector3.forward, Vector3.back, Vector3.right,
                Vector3.left, Vector3.up, Vector3.down,
            };
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            Vector2[] faceUv = { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            for (int f = 0; f < 6; f++)
            {
                int baseIndex = verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(corners[faces[f][i]]);
                    normals.Add(faceNormals[f]);
                    uvs.Add(faceUv[i]);
                }
                tris.Add(baseIndex); tris.Add(baseIndex + 1); tris.Add(baseIndex + 2);
                tris.Add(baseIndex); tris.Add(baseIndex + 2); tris.Add(baseIndex + 3);
            }
            return FinishMesh("Caixa", verts, normals, uvs, tris);
        }

        Mesh MakeQuad()
        {
            List<Vector3> verts = new List<Vector3>
            {
                new Vector3(-0.5f,-0.5f,0f), new Vector3(0.5f,-0.5f,0f),
                new Vector3(0.5f,0.5f,0f),   new Vector3(-0.5f,0.5f,0f),
            };
            List<Vector3> normals = new List<Vector3>
                { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            List<Vector2> uvs = new List<Vector2>
                { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            List<int> tris = new List<int> { 0, 1, 2, 0, 2, 3 };
            return FinishMesh("Quad", verts, normals, uvs, tris);
        }

        Mesh FinishMesh(string name, List<Vector3> verts, List<Vector3> normals,
            List<Vector2> uvs, List<int> tris)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        GameObject Part(Transform parent, string meshKey, Material mat, Vector3 pos,
            Vector3 scale, Vector3 euler, bool castShadow)
        {
            GameObject go = new GameObject(meshKey);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = meshes[meshKey];
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        // =====================================================================
        // AMBIENTE: ceu, sol, neblina, camera
        // =====================================================================
        void BuildEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.84f, 0.92f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 340f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.50f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.28f, 0.20f);
            RenderSettings.ambientIntensity = 0.85f;

            GameObject sunGo = new GameObject("Sol");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.5f;
            sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

            GameObject camGo = new GameObject("CameraPrincipal");
            cam = camGo.AddComponent<Camera>();
            camTransform = camGo.transform;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 520f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.68f, 0.90f);
            camGo.tag = "MainCamera";
            // Sem AudioListener: o modulo de audio pode nao estar no manifest.

            worldRoot = new GameObject("Mundo").transform;
            lootRoot = new GameObject("Loot").transform;
            fxRoot = new GameObject("Efeitos").transform;
        }

        // =====================================================================
        // TERRENO DA ILHA
        // =====================================================================
        struct FlatSpot { public Vector2 Center; public float Radius; public float Height; }
        static readonly FlatSpot[] FlatSpots =
        {
            new FlatSpot { Center = new Vector2(0f, -8f),   Radius = 78f, Height = 2.6f }, // vila / spawn
            new FlatSpot { Center = new Vector2(78f, -72f), Radius = 40f, Height = 4.2f },
            new FlatSpot { Center = new Vector2(-86f, -46f),Radius = 42f, Height = 5.0f },
            new FlatSpot { Center = new Vector2(-64f, 86f), Radius = 46f, Height = 4.0f },
            new FlatSpot { Center = new Vector2(88f, 78f),  Radius = 44f, Height = 3.6f },
            new FlatSpot { Center = new Vector2(10f, -118f),Radius = 42f, Height = 2.0f }, // perto da praia
        };

        float TerrainHeight(float x, float z)
        {
            float dist = Mathf.Sqrt(x * x + z * z);
            float falloff = Mathf.Lerp(1f, 0.52f, SStep(0f, 1f, dist / IslandRadius));
            float hills = Fbm(x * 0.011f + 31f, z * 0.011f + 7f, 4);
            float ridge = Mathf.Pow(Fbm(x * 0.006f + 80f, z * 0.006f, 3), 2f);
            float h = -2.6f + falloff * (3.4f + hills * 7.5f + ridge * 10f);
            for (int i = 0; i < FlatSpots.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(x, z), FlatSpots[i].Center);
                float t = Mathf.Lerp(1f, 0.35f, SStep(0f, 1f, d / FlatSpots[i].Radius));
                h = Mathf.Lerp(h, FlatSpots[i].Height, t * 0.92f);
            }
            return h;
        }

        Vector3 GroundPoint(float x, float z, float lift)
        {
            return new Vector3(x, TerrainHeight(x, z) + lift, z);
        }

        void BuildTerrain()
        {
            const int res = 110;
            float half = WorldSize * 0.5f;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector2> uv2 = new List<Vector2>();
            List<int> tris = new List<int>();
            for (int iz = 0; iz <= res; iz++)
            {
                for (int ix = 0; ix <= res; ix++)
                {
                    float x = -half + WorldSize * ix / res;
                    float z = -half + WorldSize * iz / res;
                    verts.Add(new Vector3(x, TerrainHeight(x, z), z));
                    uvs.Add(new Vector2(ix / (float)res, iz / (float)res));
                    uv2.Add(new Vector2(x * 0.22f, z * 0.22f));
                }
            }
            for (int iz = 0; iz < res; iz++)
            {
                for (int ix = 0; ix < res; ix++)
                {
                    int a = iz * (res + 1) + ix;
                    int b = a + res + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(b); tris.Add(b + 1); tris.Add(a + 1);
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "Ilha";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, uv2);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Textura pintada da ilha inteira (areia/grama/terra/pedra por
            // altura e inclinacao, caminho de terra da vila ate a praia).
            // Se as texturas reais de grama/areia existirem e forem legiveis
            // na CPU (o setup marca grass_diff/sand_diff como readable), a
            // pintura amostra os pixels reais; senao usa as cores procedurais.
            Texture2D grassReal = LoadRealTexture("grass_diff");
            Texture2D sandReal = LoadRealTexture("sand_diff");
            bool sampleRealGround = grassReal != null && grassReal.isReadable &&
                                    sandReal != null && sandReal.isReadable;
            Texture2D paint = MakeTexture("IlhaPintada", 1024, (u, v) =>
            {
                float x = (u - 0.5f) * WorldSize;
                float z = (v - 0.5f) * WorldSize;
                float h = TerrainHeight(x, z);
                float slope = Mathf.Abs(TerrainHeight(x + 3f, z) - h) +
                              Mathf.Abs(TerrainHeight(x, z + 3f) - h);
                float n = Fbm(x * 0.05f + 12f, z * 0.05f, 3);
                Color sand = new Color(0.84f, 0.72f, 0.50f);
                Color grass = Color.Lerp(new Color(0.18f, 0.40f, 0.14f),
                    new Color(0.38f, 0.56f, 0.22f), n);
                if (sampleRealGround)
                {
                    // Repeticao a cada ~4,5 m, igual ao detalhe do terreno.
                    float gu = x * 0.22f; gu -= Mathf.Floor(gu);
                    float gv = z * 0.22f; gv -= Mathf.Floor(gv);
                    // Grama real e seca: mesmo tint verde do material "grass",
                    // modulado pela mancha larga "n" para nao ficar uniforme.
                    // Tint verde forte + mistura com verde saturado: a
                    // textura real (sparse_grass) e seca/amarelada e sem
                    // isso a ilha inteira parecia deserto no celular.
                    // leafy_grass e bege claro (folha seca): usar so a
                    // luminancia dela sobre verde saturado, senao a ilha
                    // inteira vira areia bege no celular.
                    Color sample = grassReal.GetPixelBilinear(gu, gv);
                    if (sample.g > sample.r)
                    {
                        // Grass001 (ambientCG) ja e verde de verdade: usar a
                        // cor real da foto, so realcada e variada por mancha.
                        grass = new Color(sample.r * 1.05f, sample.g * 1.22f,
                            sample.b * 0.95f) * (0.88f + n * 0.28f);
                    }
                    else
                    {
                        // Fallback leafy_grass bege: so a luminancia sobre
                        // verde saturado, senao a ilha vira areia bege.
                        float lum = 0.55f + (sample.r + sample.g + sample.b) / 3f;
                        grass = Color.Lerp(new Color(0.10f, 0.38f, 0.10f),
                            new Color(0.24f, 0.58f, 0.16f), n) * lum;
                    }
                    sand = sandReal.GetPixelBilinear(gu, gv) * (0.92f + n * 0.16f);
                }
                Color dirt = new Color(0.50f, 0.38f, 0.24f);
                Color rock = new Color(0.48f, 0.47f, 0.45f);
                Color c = grass;
                c = Color.Lerp(sand, c, SStep(-0.55f, 0.05f, h)); // areia so faixa estreita da praia
                if (h < -0.1f) c = Color.Lerp(new Color(0.55f, 0.50f, 0.36f), sand,
                    SStep(-1.5f, -0.1f, h));
                // Caminho principal: curva suave da vila (z=40) ate a praia (z=-170)
                float pathX = Mathf.Sin(z * 0.018f) * 14f + 2f;
                float pathDist = Mathf.Abs(x - pathX);
                if (z > -46f && z < 185f)
                    c = Color.Lerp(Color.Lerp(dirt, grass, 0.55f), c, SStep(1.4f, 3.2f, pathDist));
                // Terreiro de terra batida da vila
                float villageDist = Vector2.Distance(new Vector2(x, z), new Vector2(0f, -8f));
                c = Color.Lerp(Color.Lerp(dirt, grass, 0.92f), c,
                    SStep(6f, 14f, villageDist));
                c = Color.Lerp(c, rock, SStep(1.1f, 2.4f, slope));
                c = Color.Lerp(c, dirt, SStep(0.80f, 0.95f,
                    Fbm(x * 0.03f + 90f, z * 0.03f, 3)) * 0.25f);
                return c * (0.92f + Grain(u, v, 512f, 13f) * 0.16f);
            });
            paint.wrapMode = TextureWrapMode.Clamp;

            Material terrainMat = new Material(Shader.Find("Standard"));
            terrainMat.name = "TerrenoIlha";
            terrainMat.SetTexture("_MainTex", paint);
            terrainMat.SetFloat("_Glossiness", 0.04f);
            terrainMat.SetFloat("_Metallic", 0f);
            // Detalhe fino repetido para o chao nao ficar borrado de perto:
            // grama real CC0 quando baixada, senao detalhe procedural.
            Texture2D grassDetail = LoadRealTexture("grass_diff");
            // Se a pintura ja amostrou a grama real, o detalhe procedural
            // sutil evita contraste dobrado; senao a grama real entra aqui.
            // Detalhe SEMPRE procedural neutro: a textura real bege
            // (leafy_grass) no _DetailAlbedoMap lavava a pintura verde
            // e a ilha inteira voltava a parecer areia no celular.
            Texture2D detail = MakeTexture("DetalheChao", 256, (u, v) =>
                {
                    float s = 0.34f + Fbm(u * 46f, v * 46f, 3) * 0.26f +
                              Grain(u, v, 256f, 14f) * 0.16f;
                    return new Color(s, s, s);
                });
            terrainMat.SetTexture("_DetailAlbedoMap", detail);
            terrainMat.SetTextureScale("_DetailAlbedoMap", new Vector2(150f, 150f));
            terrainMat.EnableKeyword("_DETAIL_MULX2");
            Texture2D grassBump = LoadRealTexture("grass_nor");
            if (grassBump != null)
            {
                terrainMat.SetTexture("_BumpMap", grassBump);
                // UV0 do terreno cobre a ilha inteira: repetir ~a cada 4-5 m.
                terrainMat.SetTextureScale("_BumpMap", new Vector2(150f, 150f));
                terrainMat.SetFloat("_BumpScale", 1.3f);
                terrainMat.EnableKeyword("_NORMALMAP");
            }
            materials["terrain"] = terrainMat;

            GameObject go = new GameObject("Ilha");
            go.transform.SetParent(worldRoot, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            // Mar ao redor
            GameObject water = Part(worldRoot, "quad", waterMaterial,
                new Vector3(0f, 0.12f, 0f), new Vector3(1100f, 1100f, 1f),
                new Vector3(90f, 0f, 0f), false);
            water.name = "Mar";
        }

        // =====================================================================
        // CONSTRUCOES E PROPS
        // =====================================================================
        GameObject StaticPart(Transform parent, string meshKey, Material mat, Vector3 pos,
            Vector3 scale, Vector3 euler, bool castShadow)
        {
            GameObject go = Part(parent, meshKey, mat, pos, scale, euler, castShadow);
            go.isStatic = true;
            return go;
        }

        void AddObstacle(Vector3 center, Vector3 size)
        {
            obstacles.Add(new Obstacle(center, size));
        }

        Mesh MakePrism()
        {
            // Telhado de duas aguas: prisma triangular ao longo de Z.
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f), b = new Vector3(0.5f, 0f, -0.5f);
            Vector3 c = new Vector3(0f, 0.5f, -0.5f);
            Vector3 d = new Vector3(-0.5f, 0f, 0.5f), e = new Vector3(0.5f, 0f, 0.5f);
            Vector3 f = new Vector3(0f, 0.5f, 0.5f);
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            Action<Vector3, Vector3, Vector3, Vector3> quad = (p1, p2, p3, p4) =>
            {
                int i = verts.Count;
                verts.Add(p1); verts.Add(p2); verts.Add(p3); verts.Add(p4);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(2, 0));
                uvs.Add(new Vector2(2, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            };
            Action<Vector3, Vector3, Vector3> tri = (p1, p2, p3) =>
            {
                int i = verts.Count;
                verts.Add(p1); verts.Add(p2); verts.Add(p3);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(0.5f, 1));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            };
            quad(a, c, f, d);       // agua esquerda
            quad(c, b, e, f);       // agua direita
            tri(b, a, c);           // fundo
            tri(d, e, f);           // frente
            quad(a, b, e, d);       // base (fecha o solido)
            Mesh mesh = new Mesh();
            mesh.name = "Telhado";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void BuildHouse(Vector3 center, float w, float d, float h, bool rotate90, Material wallMat,
            bool verticalBoards = false)
        {
            float baseY = TerrainHeight(center.x, center.z);
            Transform root = new GameObject("Casa").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(center.x, baseY, center.z);
            root.rotation = Quaternion.Euler(0f, rotate90 ? 90f : 0f, 0f);

            // Calcada de concreto rachado em volta da casa inteira, avancando
            // mais na frente para receber a varanda e os degraus.
            StaticPart(root, "box", materials["sidewalk"], new Vector3(0f, 0.06f, 0.7f),
                new Vector3(w + 3.2f, 0.24f, d + 4.6f), Vector3.zero, false);
            // Fundacao e paredes
            StaticPart(root, "box", materials["concrete"], new Vector3(0f, 0.25f, 0f),
                new Vector3(w + 0.5f, 0.5f, d + 0.5f), Vector3.zero, false);
            StaticPart(root, "box", wallMat, new Vector3(0f, h * 0.5f + 0.4f, 0f),
                new Vector3(w, h, d), Vector3.zero, true);

            // Casa de madeira: cor natural, cantos/base em madeira escura
            // (nada de reboco/pintura). Casa de bloco: reboco pintado com
            // faixa de umidade e moldura clara.
            bool isWoodHouse = wallMat.name == "woodHouse";
            Material baseMat = isWoodHouse ? materials["woodDark"] : materials["wallBase"];
            Material cornerMat = isWoodHouse ? materials["woodDark"] : materials["trim"];

            // Tabuas verticais (board-and-batten): ripas verticais de madeira
            // sobre as tabuas horizontais da textura, nas 4 paredes.
            if (isWoodHouse && verticalBoards)
            {
                for (float x = -w * 0.5f + 0.45f; x < w * 0.5f; x += 0.9f)
                for (int sz = -1; sz <= 1; sz += 2)
                    StaticPart(root, "box", materials["woodDark"],
                        new Vector3(x, h * 0.5f + 0.4f, sz * (d * 0.5f + 0.04f)),
                        new Vector3(0.16f, h, 0.08f), Vector3.zero, false);
                for (float z = -d * 0.5f + 0.45f; z < d * 0.5f; z += 0.9f)
                for (int sx = -1; sx <= 1; sx += 2)
                    StaticPart(root, "box", materials["woodDark"],
                        new Vector3(sx * (w * 0.5f + 0.04f), h * 0.5f + 0.4f, z),
                        new Vector3(0.08f, h, 0.16f), Vector3.zero, false);
            }

            // Faixa manchada na base das 4 paredes (terra/umidade do chao)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                StaticPart(root, "box", baseMat,
                    new Vector3(0f, 0.72f, sz * (d * 0.5f + 0.035f)),
                    new Vector3(w + 0.14f, 0.78f, 0.14f), Vector3.zero, false);
                StaticPart(root, "box", baseMat,
                    new Vector3(sz * (w * 0.5f + 0.035f), 0.72f, 0f),
                    new Vector3(0.14f, 0.78f, d + 0.14f), Vector3.zero, false);
            }
            // Cantos com pilastra clara e faixa sob o beiral: quebram a
            // silhueta de caixa quadrada da parede lisa.
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                StaticPart(root, "box", cornerMat,
                    new Vector3(sx * (w * 0.5f - 0.02f), h * 0.5f + 0.4f, sz * (d * 0.5f - 0.02f)),
                    new Vector3(0.30f, h, 0.30f), Vector3.zero, false);
            }
            for (int sz = -1; sz <= 1; sz += 2)
            {
                StaticPart(root, "box", cornerMat,
                    new Vector3(0f, h + 0.18f, sz * (d * 0.5f + 0.03f)),
                    new Vector3(w + 0.12f, 0.28f, 0.14f), Vector3.zero, false);
                StaticPart(root, "box", cornerMat,
                    new Vector3(sz * (w * 0.5f + 0.03f), h + 0.18f, 0f),
                    new Vector3(0.14f, 0.28f, d + 0.12f), Vector3.zero, false);
            }

            // Fechamento triangular das empenas na cor da parede (o prisma do
            // telhado e maior e cobre as aguas; so as pontas aparecem).
            GameObject gable = new GameObject("Empena");
            gable.transform.SetParent(root, false);
            gable.transform.localPosition = new Vector3(0f, h + 0.35f, 0f);
            gable.transform.localScale = new Vector3(w, h * 0.85f, d);
            gable.isStatic = true;
            MeshFilter gmf = gable.AddComponent<MeshFilter>();
            gmf.sharedMesh = meshes["prism"];
            MeshRenderer gmr = gable.AddComponent<MeshRenderer>();
            gmr.sharedMaterial = wallMat;
            gmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            gmr.receiveShadows = true;

            // Telhado de telha com beiral sobrando 1,2 m para cada lado
            GameObject roof = new GameObject("Telhado");
            roof.transform.SetParent(root, false);
            roof.transform.localPosition = new Vector3(0f, h + 0.35f, 0f);
            roof.transform.localScale = new Vector3(w + 2.4f, h * 0.9f, d + 2.4f);
            roof.isStatic = true;
            MeshFilter rmf = roof.AddComponent<MeshFilter>();
            rmf.sharedMesh = meshes["prism"];
            MeshRenderer rmr = roof.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = materials["roof"];
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rmr.receiveShadows = true;
            // Cumeeira grossa acompanhando o beiral
            StaticPart(root, "cylinder", materials["roof"], new Vector3(0f, h + 0.35f + h * 0.45f, 0f),
                new Vector3(0.42f, d + 2.4f, 0.42f), new Vector3(90f, 0f, 0f), true);
            // Testeira de madeira na borda das duas aguas
            for (int sx = -1; sx <= 1; sx += 2)
            {
                StaticPart(root, "box", materials["woodDark"],
                    new Vector3(sx * (w * 0.5f + 1.16f), h + 0.26f, 0f),
                    new Vector3(0.18f, 0.34f, d + 2.4f), Vector3.zero, true);
            }
            // Tabuas inclinadas do beiral nas empenas (frente e fundo)
            float slopeLen = Mathf.Sqrt(Mathf.Pow(w * 0.5f + 1.2f, 2f) + Mathf.Pow(h * 0.45f, 2f));
            float slopeAng = Mathf.Atan2(h * 0.45f, w * 0.5f + 1.2f) * Mathf.Rad2Deg;
            for (int sz = -1; sz <= 1; sz += 2)
            for (int sx = -1; sx <= 1; sx += 2)
            {
                StaticPart(root, "box", materials["woodDark"],
                    new Vector3(sx * (w * 0.25f + 0.3f), h + 0.35f + h * 0.225f, sz * (d * 0.5f + 1.18f)),
                    new Vector3(slopeLen, 0.22f, 0.14f),
                    new Vector3(0f, 0f, -sx * slopeAng), true);
            }

            // Porta com moldura clara, folha de madeira com paineis e macaneta
            float doorX = -w * 0.22f;
            StaticPart(root, "box", materials["trim"], new Vector3(doorX, 1.50f, d * 0.5f + 0.07f),
                new Vector3(1.44f, 2.80f, 0.14f), Vector3.zero, false);
            StaticPart(root, "box", materials["woodDark"], new Vector3(doorX, 1.45f, d * 0.5f + 0.11f),
                new Vector3(1.12f, 2.52f, 0.16f), Vector3.zero, false);
            StaticPart(root, "box", materials["wood"], new Vector3(doorX, 1.98f, d * 0.5f + 0.20f),
                new Vector3(0.78f, 0.92f, 0.05f), Vector3.zero, false);
            StaticPart(root, "box", materials["wood"], new Vector3(doorX, 0.88f, d * 0.5f + 0.20f),
                new Vector3(0.78f, 0.92f, 0.05f), Vector3.zero, false);
            StaticPart(root, "sphereLow", materials["gunMetal"], new Vector3(doorX + 0.40f, 1.45f, d * 0.5f + 0.24f),
                new Vector3(0.13f, 0.13f, 0.13f), Vector3.zero, false);
            // Soleira de concreto
            StaticPart(root, "box", materials["sidewalk"], new Vector3(doorX, 0.24f, d * 0.5f + 0.30f),
                new Vector3(1.7f, 0.16f, 0.65f), Vector3.zero, false);

            // Janelas com moldura, vidro escuro, peitoril e venezianas
            AddWindow(root, new Vector3(w * 0.26f, 2.1f, d * 0.5f + 0.05f), 0f);
            AddWindow(root, new Vector3(-w * 0.5f - 0.05f, 2.1f, 0f), -90f);
            AddWindow(root, new Vector3(w * 0.5f + 0.05f, 2.1f, -d * 0.2f), 90f);
            AddWindow(root, new Vector3(w * 0.15f, 2.1f, -d * 0.5f - 0.05f), 180f);

            // Varanda coberta: piso, telha inclinada, viga e pilares com
            // base e capitel (vila tropical)
            StaticPart(root, "box", materials["sidewalk"], new Vector3(0f, 0.28f, d * 0.5f + 1.15f),
                new Vector3(w * 0.78f, 0.22f, 2.5f), Vector3.zero, false);
            StaticPart(root, "box", materials["roof"], new Vector3(0f, 3.12f, d * 0.5f + 1.15f),
                new Vector3(w * 0.84f, 0.18f, 2.7f), new Vector3(12f, 0f, 0f), true);
            StaticPart(root, "box", materials["woodDark"], new Vector3(0f, 2.80f, d * 0.5f + 2.18f),
                new Vector3(w * 0.78f, 0.22f, 0.22f), Vector3.zero, true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                StaticPart(root, "cylinder", materials["woodDark"],
                    new Vector3(sx * w * 0.34f, 1.55f, d * 0.5f + 2.18f),
                    new Vector3(0.26f, 2.35f, 0.26f), Vector3.zero, true);
                StaticPart(root, "box", materials["trim"],
                    new Vector3(sx * w * 0.34f, 0.48f, d * 0.5f + 2.18f),
                    new Vector3(0.44f, 0.20f, 0.44f), Vector3.zero, false);
                StaticPart(root, "box", materials["trim"],
                    new Vector3(sx * w * 0.34f, 2.62f, d * 0.5f + 2.18f),
                    new Vector3(0.44f, 0.18f, 0.44f), Vector3.zero, false);
            }
            // Degraus de concreto descendo da varanda para a calcada
            StaticPart(root, "box", materials["sidewalk"], new Vector3(doorX, 0.16f, d * 0.5f + 2.65f),
                new Vector3(2.4f, 0.32f, 0.8f), Vector3.zero, false);
            StaticPart(root, "box", materials["sidewalk"], new Vector3(doorX, 0.07f, d * 0.5f + 3.15f),
                new Vector3(2.7f, 0.14f, 0.8f), Vector3.zero, false);

            // Chamine de tijolo com rufo, tampa e boca escura
            StaticPart(root, "box", materials["brick"], new Vector3(w * 0.30f, h + 0.9f, -d * 0.18f),
                new Vector3(0.85f, 2.0f, 0.85f), Vector3.zero, true);
            StaticPart(root, "box", materials["concrete"], new Vector3(w * 0.30f, h + 1.12f, -d * 0.18f),
                new Vector3(1.18f, 0.18f, 1.18f), Vector3.zero, false);
            StaticPart(root, "box", materials["concrete"], new Vector3(w * 0.30f, h + 1.98f, -d * 0.18f),
                new Vector3(1.08f, 0.20f, 1.08f), Vector3.zero, false);
            StaticPart(root, "box", materials["black"], new Vector3(w * 0.30f, h + 2.12f, -d * 0.18f),
                new Vector3(0.55f, 0.16f, 0.55f), Vector3.zero, false);

            // Colisao inalterada: mesmo obstaculo de antes, loot intacto.
            float ow = rotate90 ? d : w;
            float od = rotate90 ? w : d;
            AddObstacle(new Vector3(center.x, baseY + h * 0.5f, center.z),
                new Vector3(ow, h + 1f, od));
        }

        void AddWindow(Transform parent, Vector3 pos, float yaw)
        {
            Transform win = new GameObject("Janela").transform;
            win.SetParent(parent, false);
            win.localPosition = pos;
            win.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // Moldura externa clara, caixilho de madeira e vidro escuro
            StaticPart(win, "box", materials["trim"], Vector3.zero,
                new Vector3(1.46f, 1.66f, 0.12f), Vector3.zero, false);
            StaticPart(win, "box", materials["woodDark"], new Vector3(0f, 0f, 0.03f),
                new Vector3(1.28f, 1.48f, 0.14f), Vector3.zero, false);
            StaticPart(win, "box", materials["glass"], new Vector3(0f, 0f, 0.08f),
                new Vector3(1.08f, 1.28f, 0.07f), Vector3.zero, false);
            // Travessas do caixilho sobre o vidro
            StaticPart(win, "box", materials["woodDark"], new Vector3(0f, 0f, 0.13f),
                new Vector3(0.08f, 1.28f, 0.05f), Vector3.zero, false);
            StaticPart(win, "box", materials["woodDark"], new Vector3(0f, 0f, 0.13f),
                new Vector3(1.08f, 0.08f, 0.05f), Vector3.zero, false);
            // Peitoril saliente e verga
            StaticPart(win, "box", materials["trim"], new Vector3(0f, -0.90f, 0.08f),
                new Vector3(1.62f, 0.14f, 0.30f), Vector3.zero, false);
            StaticPart(win, "box", materials["trim"], new Vector3(0f, 0.92f, 0.06f),
                new Vector3(1.62f, 0.16f, 0.24f), Vector3.zero, false);
            // Venezianas de madeira dos dois lados
            for (int sx = -1; sx <= 1; sx += 2)
            {
                StaticPart(win, "box", materials["woodDark"], new Vector3(sx * 0.98f, 0f, 0.02f),
                    new Vector3(0.44f, 1.48f, 0.07f), Vector3.zero, false);
            }
        }

    }
}
