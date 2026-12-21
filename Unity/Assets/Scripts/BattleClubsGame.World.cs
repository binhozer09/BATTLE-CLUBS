using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ILHA FINAL - mundo, personagens, loot e zona (classe parcial de BattleClubsGame;
// ver BattleClubsGame.cs para a declaracao principal e os tipos).
namespace BattleClubs
{
    public partial class BattleClubsGame
    {
        void BuildWarehouse(Vector3 center)
        {
            float baseY = TerrainHeight(center.x, center.z);
            Transform root = new GameObject("Galpao").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(center.x, baseY, center.z);
            float w = 20f, d = 15f, h = 6.2f;

            // Piso e patio de concreto rachado na frente (como na referencia)
            StaticPart(root, "box", materials["concrete"], new Vector3(0f, 0.12f, 0f),
                new Vector3(w + 1f, 0.24f, d + 1f), Vector3.zero, false);
            StaticPart(root, "box", materials["concrete"], new Vector3(-w * 0.5f - 4.5f, 0.10f, 2f),
                new Vector3(9f, 0.2f, 13f), Vector3.zero, false);

            // Paredes de metal corrugado: fundo, laterais e frente com portao aberto
            StaticPart(root, "box", materials["metal"], new Vector3(0f, h * 0.5f, -d * 0.5f),
                new Vector3(w, h, 0.3f), Vector3.zero, true);
            StaticPart(root, "box", materials["metal"], new Vector3(w * 0.5f, h * 0.5f, 0f),
                new Vector3(0.3f, h, d), Vector3.zero, true);
            // Frente (-X local virado para a vila): dois trechos + verga, abertura larga
            StaticPart(root, "box", materials["metal"], new Vector3(-w * 0.5f, h * 0.5f, -d * 0.36f),
                new Vector3(0.3f, h, d * 0.28f), Vector3.zero, true);
            StaticPart(root, "box", materials["metal"], new Vector3(-w * 0.5f, h * 0.5f, d * 0.36f),
                new Vector3(0.3f, h, d * 0.28f), Vector3.zero, true);
            StaticPart(root, "box", materials["metal"], new Vector3(-w * 0.5f, h - 0.7f, 0f),
                new Vector3(0.3f, 1.4f, d * 0.46f), Vector3.zero, true);
            // Portao de correr entreaberto
            StaticPart(root, "box", materials["metal"], new Vector3(-w * 0.5f - 0.35f, 2.4f, d * 0.30f),
                new Vector3(0.16f, 4.8f, d * 0.34f), Vector3.zero, true);

            // Telhado inclinado de metal + vigas
            StaticPart(root, "box", materials["metal"], new Vector3(0f, h + 0.55f, 0f),
                new Vector3(w + 1.6f, 0.22f, d + 1.6f), new Vector3(4f, 0f, 0f), true);
            for (int i = -2; i <= 2; i++)
            {
                StaticPart(root, "box", materials["gunMetal"], new Vector3(i * 4f, h - 0.25f, 0f),
                    new Vector3(0.28f, 0.4f, d), Vector3.zero, false);
            }
            // Lampada externa (so o objeto; sem luz extra por performance)
            StaticPart(root, "cone", materials["black"], new Vector3(-w * 0.5f - 0.7f, 4.6f, -3f),
                new Vector3(0.7f, 0.5f, 0.7f), Vector3.zero, false);
            StaticPart(root, "sphereLow", materials["muzzle"], new Vector3(-w * 0.5f - 0.7f, 4.35f, -3f),
                new Vector3(0.22f, 0.22f, 0.22f), Vector3.zero, false);

            // Obstaculos das paredes (interior livre para entrar e pegar loot)
            AddObstacle(center + new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, 0.6f));
            AddObstacle(center + new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(0.6f, h, d));
            AddObstacle(center + new Vector3(-w * 0.5f, h * 0.5f, -d * 0.36f), new Vector3(0.6f, h, d * 0.28f));
            AddObstacle(center + new Vector3(-w * 0.5f, h * 0.5f, d * 0.36f), new Vector3(0.6f, h, d * 0.28f));
            // Lateral +Z fechada com parede parcial (janela alta aberta)
            StaticPart(root, "box", materials["metal"], new Vector3(0f, h * 0.32f, d * 0.5f),
                new Vector3(w, h * 0.64f, 0.3f), Vector3.zero, true);
            AddObstacle(center + new Vector3(0f, h * 0.32f, d * 0.5f), new Vector3(w, h * 0.64f, 0.6f));
        }

        void BuildCrate(Vector3 pos, float size, float yaw, bool detailed)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("CaixaMadeira").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY + size * 0.5f, pos.z);
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            StaticPart(root, "box", materials["wood"], Vector3.zero,
                new Vector3(size, size, size), Vector3.zero, true);
            if (detailed)
            {
                float e = size * 0.52f;
                float batten = size * 0.14f;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    StaticPart(root, "box", materials["woodDark"],
                        new Vector3(sx * e, 0f, sz * e),
                        new Vector3(batten, size * 1.02f, batten), Vector3.zero, false);
                }
                // Travessas diagonais nas faces (visual da referencia)
                StaticPart(root, "box", materials["woodDark"], new Vector3(0f, 0f, e),
                    new Vector3(size * 1.25f, batten, 0.06f), new Vector3(0f, 0f, 42f), false);
                StaticPart(root, "box", materials["woodDark"], new Vector3(0f, 0f, -e),
                    new Vector3(size * 1.25f, batten, 0.06f), new Vector3(0f, 0f, -42f), false);
                StaticPart(root, "box", materials["woodDark"], new Vector3(e, 0f, 0f),
                    new Vector3(0.06f, batten, size * 1.25f), new Vector3(42f, 0f, 0f), false);
                StaticPart(root, "box", materials["woodDark"], new Vector3(-e, 0f, 0f),
                    new Vector3(0.06f, batten, size * 1.25f), new Vector3(-42f, 0f, 0f), false);
                // Tampa
                StaticPart(root, "box", materials["woodDark"], new Vector3(0f, e, 0f),
                    new Vector3(size * 1.04f, batten * 0.7f, size * 1.04f), Vector3.zero, false);
            }
            AddObstacle(new Vector3(pos.x, baseY + size * 0.5f, pos.z),
                new Vector3(size, size, size));
        }

        void BuildBarrel(Vector3 pos, Material mat)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("Barril").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY, pos.z);
            StaticPart(root, "cylinder", mat, new Vector3(0f, 0.55f, 0f),
                new Vector3(0.85f, 1.1f, 0.85f), Vector3.zero, true);
            for (int i = 0; i < 3; i++)
            {
                StaticPart(root, "cylinder", materials["gunMetal"],
                    new Vector3(0f, 0.22f + i * 0.34f, 0f),
                    new Vector3(0.90f, 0.07f, 0.90f), Vector3.zero, false);
            }
            AddObstacle(new Vector3(pos.x, baseY + 0.55f, pos.z), new Vector3(0.9f, 1.1f, 0.9f));
        }

        void BuildPalm(Vector3 pos, float scale, float lean)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("Palmeira").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY - 0.2f, pos.z);
            root.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            float height = 7.5f * scale;
            Vector3 top = Vector3.zero;
            int segments = 5;
            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments;
                float t1 = (i + 1) / (float)segments;
                Vector3 p0 = new Vector3(Mathf.Pow(t0, 2f) * lean * height * 0.35f, t0 * height, 0f);
                Vector3 p1 = new Vector3(Mathf.Pow(t1, 2f) * lean * height * 0.35f, t1 * height, 0f);
                Vector3 mid = (p0 + p1) * 0.5f;
                float segLen = Vector3.Distance(p0, p1);
                float tilt = Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg;
                float radius = Mathf.Lerp(0.55f, 0.32f, t0) * scale;
                StaticPart(root, "cylinder", materials["bark"], mid,
                    new Vector3(radius, segLen * 1.05f, radius), new Vector3(0f, 0f, -tilt), true);
                top = p1;
            }
            // Folhas longas caindo + cocos
            int fronds = 9;
            for (int i = 0; i < fronds; i++)
            {
                float ang = i * (360f / fronds) + Rand(-12f, 12f);
                Transform frond = new GameObject("FolhaPalmeira").transform;
                frond.SetParent(root, false);
                frond.localPosition = top;
                frond.localRotation = Quaternion.Euler(0f, ang, 0f);
                float len = Rand(2.6f, 3.6f) * scale;
                StaticPart(frond, "sphereLow", materials["leafPalm"],
                    new Vector3(0f, 0.35f, len * 0.5f),
                    new Vector3(0.55f * scale, 0.16f * scale, len),
                    new Vector3(Rand(18f, 38f), 0f, 0f), true);
                StaticPart(frond, "sphereLow", materials["leaf"],
                    new Vector3(0f, 0.05f, len * 0.85f),
                    new Vector3(0.42f * scale, 0.12f * scale, len * 0.6f),
                    new Vector3(Rand(38f, 55f), 0f, 0f), false);
            }
            for (int i = 0; i < 3; i++)
            {
                StaticPart(root, "sphereLow", materials["woodDark"],
                    top + new Vector3(Rand(-0.35f, 0.35f), -0.35f, Rand(-0.35f, 0.35f)),
                    new Vector3(0.42f, 0.42f, 0.42f) * scale, Vector3.zero, false);
            }
            AddObstacle(new Vector3(pos.x, baseY + 1.5f, pos.z), new Vector3(0.8f, 3f, 0.8f));
        }

        void BuildTree(Vector3 pos, float scale)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("Arvore").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY - 0.2f, pos.z);
            root.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            float trunkH = 3.2f * scale;
            StaticPart(root, "cylinder", materials["bark"], new Vector3(0f, trunkH * 0.5f, 0f),
                new Vector3(0.65f * scale, trunkH, 0.65f * scale), new Vector3(Rand(-4f, 4f), 0f, Rand(-4f, 4f)), true);
            int blobs = 5;
            for (int i = 0; i < blobs; i++)
            {
                float ang = i * (360f / blobs) + Rand(-20f, 20f);
                float dist = i == 0 ? 0f : Rand(0.9f, 1.5f) * scale;
                Vector3 p = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * dist,
                    trunkH + Rand(0.8f, 1.9f) * scale,
                    Mathf.Sin(ang * Mathf.Deg2Rad) * dist);
                float s = Rand(2.4f, 3.6f) * scale;
                StaticPart(root, "sphereLow", i % 2 == 0 ? materials["leaf"] : materials["leafPalm"],
                    p, new Vector3(s, s * 0.82f, s), new Vector3(0f, Rand(0f, 360f), 0f), true);
            }
            AddObstacle(new Vector3(pos.x, baseY + 1.5f, pos.z), new Vector3(0.9f, 3f, 0.9f));
        }

        void BuildRock(Vector3 pos, float size)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            GameObject rock = StaticPart(worldRoot, "sphereLow", materials["rock"],
                new Vector3(pos.x, baseY + size * 0.22f, pos.z),
                new Vector3(size * Rand(1f, 1.5f), size * Rand(0.65f, 0.95f), size),
                new Vector3(Rand(-12f, 12f), Rand(0f, 360f), Rand(-12f, 12f)), true);
            rock.name = "PedraMusgo";
            if (size > 1.1f)
                AddObstacle(new Vector3(pos.x, baseY + size * 0.4f, pos.z),
                    new Vector3(size * 1.2f, size * 0.9f, size * 1.2f));
        }

        Transform dropRoot;
        Vector3 dropTarget;
        float dropTimer = 18f;
        bool dropLanded = true;

        Material ChainlinkMaterial()
        {
            if (materials.ContainsKey("chainlink")) return materials["chainlink"];
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int d1 = (x + y) % 16;
                int d2 = (x - y + size * 2) % 16;
                bool wire = d1 < 2 || d2 < 2;
                pixels[y * size + x] = wire
                    ? new Color(0.55f, 0.58f, 0.60f, 1f)
                    : new Color(0f, 0f, 0f, 0f);
            }
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(true, false);
            Material m = new Material(Shader.Find("Standard"));
            m.name = "Alambrado";
            m.SetTexture("_MainTex", tex);
            m.SetTextureScale("_MainTex", new Vector2(10f, 2f));
            m.SetFloat("_Mode", 1f); // Cutout
            m.SetFloat("_Cutoff", 0.45f);
            m.SetInt("_Cull", 0);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Glossiness", 0.5f);
            m.SetFloat("_Metallic", 0.6f);
            materials["chainlink"] = m;
            return m;
        }

        void BuildFence(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            Vector3 mid = (from + to) * 0.5f;
            float baseY = TerrainHeight(mid.x, mid.z);
            float yaw = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            Transform root = new GameObject("Alambrado").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(mid.x, baseY, mid.z);
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject mesh = Part(root, "quad", ChainlinkMaterial(),
                new Vector3(0f, 1.25f, 0f), new Vector3(length, 2.5f, 1f),
                new Vector3(0f, 90f, 0f), false);
            mesh.name = "Tela";
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 4f));
            for (int i = 0; i <= posts; i++)
            {
                float t = i / (float)posts - 0.5f;
                StaticPart(root, "cylinder", materials["gunMetal"],
                    new Vector3(0f, 1.35f, t * length),
                    new Vector3(0.14f, 2.7f, 0.14f), Vector3.zero, false);
            }
            StaticPart(root, "cylinder", materials["gunMetal"], new Vector3(0f, 2.52f, 0f),
                new Vector3(0.08f, length, 0.08f), new Vector3(90f, 0f, 0f), false);
        }

        void BuildWatchtower(Vector3 pos)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("TorreVigia").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY, pos.z);
            root.rotation = Quaternion.Euler(0f, 25f, 0f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                StaticPart(root, "cylinder", materials["woodDark"],
                    new Vector3(sx * 1.7f, 3.4f, sz * 1.7f),
                    new Vector3(0.32f, 7.2f, 0.32f),
                    new Vector3(sz * 7f, 0f, -sx * 7f), true);
            }
            StaticPart(root, "box", materials["wood"], new Vector3(0f, 6.9f, 0f),
                new Vector3(4.6f, 0.35f, 4.6f), Vector3.zero, true);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f;
                Transform rail = new GameObject("GuardaCorpo").transform;
                rail.SetParent(root, false);
                rail.localRotation = Quaternion.Euler(0f, ang, 0f);
                StaticPart(rail, "box", materials["woodDark"], new Vector3(0f, 7.9f, 2.15f),
                    new Vector3(4.4f, 0.16f, 0.16f), Vector3.zero, false);
                StaticPart(rail, "box", materials["wood"], new Vector3(0f, 7.45f, 2.15f),
                    new Vector3(4.4f, 0.75f, 0.12f), Vector3.zero, false);
            }
            GameObject roof = new GameObject("TelhadoTorre");
            roof.transform.SetParent(root, false);
            roof.transform.localPosition = new Vector3(0f, 9.6f, 0f);
            roof.transform.localScale = new Vector3(5.6f, 2.2f, 5.6f);
            roof.isStatic = true;
            MeshFilter mf = roof.AddComponent<MeshFilter>();
            mf.sharedMesh = meshes["prism"];
            MeshRenderer mr = roof.AddComponent<MeshRenderer>();
            mr.sharedMaterial = materials["roof"];
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                StaticPart(root, "cylinder", materials["woodDark"],
                    new Vector3(sx * 2f, 8.6f, sz * 2f),
                    new Vector3(0.2f, 2.6f, 0.2f), Vector3.zero, false);
            }
            AddObstacle(new Vector3(pos.x, baseY + 3f, pos.z), new Vector3(3.6f, 6f, 3.6f));
        }

        void BuildBananaPlant(Vector3 pos, float scale)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            Transform root = new GameObject("Bananeira").transform;
            root.SetParent(worldRoot, false);
            root.position = new Vector3(pos.x, baseY, pos.z);
            root.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            StaticPart(root, "cylinder", materials["leaf"], new Vector3(0f, 0.9f * scale, 0f),
                new Vector3(0.45f * scale, 1.8f * scale, 0.45f * scale), Vector3.zero, true);
            for (int i = 0; i < 7; i++)
            {
                float ang = i * (360f / 7f) + Rand(-10f, 10f);
                Transform leaf = new GameObject("FolhaGrande").transform;
                leaf.SetParent(root, false);
                leaf.localPosition = new Vector3(0f, 1.85f * scale, 0f);
                leaf.localRotation = Quaternion.Euler(0f, ang, 0f);
                StaticPart(leaf, "sphereLow", materials["leafPalm"],
                    new Vector3(0f, 0.35f * scale, 1.15f * scale),
                    new Vector3(0.85f * scale, 0.14f * scale, 2.5f * scale),
                    new Vector3(Rand(22f, 42f), 0f, 0f), true);
            }
        }

        // Faixa da rua: tinta branca GASTA, nada de branco chapado de prototipo.
        // Textura procedural com manchas, rachaduras, grao e bordas irregulares
        // que desbotam para o cinza do concreto rachado da rua.
        Material WornDashMaterial()
        {
            Material existing;
            if (materials.TryGetValue("roadDash", out existing)) return existing;
            Texture2D tex = MakeTexture("FaixaGasta", 256, (u, v) =>
            {
                // Tinta envelhecida: branco amarelado sujo, variando por mancha.
                float stain = Fbm(u * 6f + 17f, v * 6f, 4);
                Color paint = Color.Lerp(new Color(0.72f, 0.70f, 0.62f),
                    new Color(0.88f, 0.86f, 0.78f), stain);
                // Desgaste: trechos onde a tinta sumiu e aparece o concreto.
                float wear = SStep(0.52f, 0.78f, Fbm(u * 4f + 53f, v * 9f, 4));
                Color road = Color.Lerp(new Color(0.42f, 0.42f, 0.41f),
                    new Color(0.58f, 0.57f, 0.55f), Fbm(u * 14f, v * 14f, 3));
                Color c = Color.Lerp(paint, road, wear * 0.85f);
                // Rachaduras finas atravessando a faixa.
                float crack = Mathf.Abs(Fbm(u * 7f + 91f, v * 7f, 3) - 0.5f);
                if (crack < 0.008f) c *= 0.5f;
                float crack2 = Mathf.Abs(Fbm(u * 13f + 7f, v * 13f, 2) - 0.5f);
                if (crack2 < 0.006f) c *= 0.65f;
                // Bordas irregulares: a tinta morre para o concreto nas laterais
                // (u) e nas pontas (v), com recorte ruidoso em vez de linha reta.
                float edgeNoise = (Fbm(u * 3f + 31f, v * 18f, 3) - 0.5f) * 0.22f;
                float sideFade = SStep(0f, 0.16f, u + edgeNoise) *
                                 SStep(1f, 0.84f, u + edgeNoise);
                float endNoise = (Fbm(u * 18f + 5f, v * 3f, 3) - 0.5f) * 0.18f;
                float endFade = SStep(0f, 0.10f, v + endNoise) *
                                SStep(1f, 0.90f, v + endNoise);
                c = Color.Lerp(road, c, sideFade * endFade);
                // Grao de areia/poeira por cima de tudo.
                float g = Grain(u, v, 320f, 23f);
                if (g > 0.94f) c *= 0.7f;
                return c * (0.90f + g * 0.20f);
            });
            Texture2D nrm = MakeNormalMap("FaixaGastaN", 128,
                (u, v) => Fbm(u * 18f + 17f, v * 18f, 3) + Grain(u, v, 220f, 23f) * 0.3f, 1.2f);
            return MakeMaterial("roadDash", tex, nrm, Color.white, 0.08f, 0f, Vector2.one);
        }

        void BuildRoad(Vector3[] points, float width)
        {
            // Fita de asfalto subdividida seguindo a altura do terreno.
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            float lengthSoFar = 0f;
            for (int seg = 0; seg < points.Length - 1; seg++)
            {
                Vector3 a = points[seg];
                Vector3 b = points[seg + 1];
                float segLen = Vector3.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / 4f));
                Vector3 dir = (b - a).normalized;
                Vector3 side = new Vector3(dir.z, 0f, -dir.x);
                for (int i = 0; i <= steps; i++)
                {
                    if (seg > 0 && i == 0) continue;
                    float t = i / (float)steps;
                    Vector3 center = Vector3.Lerp(a, b, t);
                    Vector3 left = center - side * width * 0.5f;
                    Vector3 right = center + side * width * 0.5f;
                    left.y = TerrainHeight(left.x, left.z) + 0.09f;
                    right.y = TerrainHeight(right.x, right.z) + 0.09f;
                    verts.Add(left);
                    verts.Add(right);
                    float vCoord = (lengthSoFar + segLen * t) / 7f;
                    uvs.Add(new Vector2(0f, vCoord));
                    uvs.Add(new Vector2(1f, vCoord));
                }
                lengthSoFar += segLen;
            }
            for (int i = 0; i + 3 < verts.Count; i += 2)
            {
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + 2); tris.Add(i + 3);
            }
            Mesh mesh = new Mesh();
            mesh.name = "Estrada";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject("EstradaAsfalto");
            go.transform.SetParent(worldRoot, false);
            go.isStatic = true;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = materials["asphalt"];
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            // Faixa central tracejada
            Material dashMat = WornDashMaterial();
            for (int seg = 0; seg < points.Length - 1; seg++)
            {
                Vector3 a = points[seg];
                Vector3 b = points[seg + 1];
                float segLen = Vector3.Distance(a, b);
                Vector3 dir = (b - a).normalized;
                float yaw = YawFromDirection(dir);
                for (float d = 3f; d < segLen - 1f; d += 7f)
                {
                    Vector3 center = a + dir * d;
                    center.y = TerrainHeight(center.x, center.z) + 0.13f;
                    StaticPart(worldRoot, "box", dashMat, center,
                        new Vector3(0.28f, 0.04f, 2.6f), new Vector3(0f, yaw, 0f), false);
                }
            }
        }

        void BuildRoads()
        {
            // Rua principal norte-sul da vila ate a praia do sul
            BuildRoad(new[]
            {
                new Vector3(4f,0f,-98f), new Vector3(4f,0f,-42f), new Vector3(2f,0f,-4f),
                new Vector3(0f,0f,42f), new Vector3(-4f,0f,96f), new Vector3(-2f,0f,150f),
                new Vector3(6f,0f,188f)
            }, 7.5f);
            // Rua da vila (casas <-> galpao)
            BuildRoad(new[]
            {
                new Vector3(-60f,0f,-8f), new Vector3(-22f,0f,-8f),
                new Vector3(18f,0f,-8f), new Vector3(54f,0f,-8f)
            }, 7f);
            // Ramais para os outros povoados
            BuildRoad(new[]
            {
                new Vector3(0f,0f,42f), new Vector3(42f,0f,60f), new Vector3(80f,0f,74f)
            }, 6f);
            BuildRoad(new[]
            {
                new Vector3(0f,0f,42f), new Vector3(-34f,0f,66f), new Vector3(-60f,0f,84f)
            }, 6f);
            BuildRoad(new[]
            {
                new Vector3(-22f,0f,-8f), new Vector3(-52f,0f,-30f), new Vector3(-82f,0f,-42f)
            }, 6f);
            BuildRoad(new[]
            {
                new Vector3(18f,0f,-8f), new Vector3(56f,0f,-30f), new Vector3(80f,0f,-64f)
            }, 6f);
        }

        void BuildWorld()
        {
            meshes["prism"] = MakePrism();
            BuildTerrain();
            BuildRoads();

            // Casa de bloco/tijolo com pintura colorida sobre o reboco limpo
            // painted_plaster_wall (base ~0,65 neutra): tint >1 = cor viva
            // de pintura, sem escurecer. Madeira NAO entra aqui: casa de
            // madeira usa materials["woodHouse"] na cor natural.
            Material wallWhite = new Material(materials["wall"]);
            wallWhite.color = new Color(1.58f, 1.55f, 1.48f);
            materials["wallWhite"] = wallWhite;
            Material wallGreen = new Material(materials["wall"]);
            wallGreen.color = new Color(0.72f, 1.45f, 0.78f);
            materials["wallGreen"] = wallGreen;
            Material wallBlue = new Material(materials["wall"]);
            wallBlue.color = new Color(0.62f, 0.95f, 1.60f);
            materials["wallBlue"] = wallBlue;
            Material wallYellow = new Material(materials["wall"]);
            wallYellow.color = new Color(1.65f, 1.35f, 0.55f);
            materials["wallYellow"] = wallYellow;
            Material wallPink = new Material(materials["wall"]);
            wallPink.color = new Color(1.60f, 0.85f, 1.05f);
            materials["wallPink"] = wallPink;
            Material woodHouse = materials["woodHouse"];
            Material barrelRust = new Material(materials["metal"]);
            barrelRust.color = new Color(0.62f, 0.50f, 0.42f);
            materials["barrelRust"] = barrelRust;
            Material barrelBlue = new Material(materials["metal"]);
            barrelBlue.color = new Color(0.35f, 0.48f, 0.68f);
            materials["barrelBlue"] = barrelBlue;

            // ---- Vila principal (composicao da referencia) ----
            BuildWarehouse(new Vector3(36f, 0f, -2f));                 // galpao a direita
            BuildHouse(new Vector3(-30f, 0f, -4f), 11f, 9f, 4.2f, false, wallWhite); // casa a esquerda
            BuildHouse(new Vector3(-34f, 0f, 24f), 10f, 8.5f, 4f, true, woodHouse); // madeira natural, tabuas horizontais
            BuildHouse(new Vector3(-14f, 0f, 46f), 9f, 8f, 3.8f, false, wallBlue);
            BuildHouse(new Vector3(30f, 0f, 40f), 10f, 9f, 4.1f, true, woodHouse, true); // madeira natural, tabuas verticais
            BuildHouse(new Vector3(58f, 0f, -26f), 9.5f, 8f, 3.9f, false, wallGreen); // bloco pintado de verde
            BuildHouse(new Vector3(-52f, 0f, -30f), 10f, 8f, 4f, true, wallYellow);

            // Antena parabolica na casa da esquerda
            float dishY = TerrainHeight(-30f, -4f);
            StaticPart(worldRoot, "sphereLow", materials["white"],
                new Vector3(-34.5f, dishY + 5.6f, -8.5f),
                new Vector3(1.7f, 1.7f, 0.45f), new Vector3(-38f, 35f, 0f), false);
            StaticPart(worldRoot, "cylinder", materials["gunMetal"],
                new Vector3(-34.5f, dishY + 4.7f, -8.5f),
                new Vector3(0.12f, 1.6f, 0.12f), Vector3.zero, false);

            // Caixas e barris em primeiro plano (cobertura)
            BuildCrate(new Vector3(15f, 0f, -12f), 2.3f, 8f, true);
            BuildCrate(new Vector3(12.2f, 0f, -14.5f), 1.5f, -14f, true);
            BuildCrate(new Vector3(17.8f, 0f, -15.2f), 1.25f, 22f, true);
            BuildCrate(new Vector3(-19f, 0f, -12f), 1.7f, -10f, true);
            BuildCrate(new Vector3(24f, 0f, 6f), 1.9f, 30f, true);
            BuildBarrel(new Vector3(20.5f, 0f, -10f), barrelRust);
            BuildBarrel(new Vector3(21.6f, 0f, -11.2f), barrelBlue);
            BuildBarrel(new Vector3(-23f, 0f, 4f), barrelRust);
            // Interior do galpao
            BuildCrate(new Vector3(40f, 0f, 3f), 2.0f, 12f, true);
            BuildCrate(new Vector3(43f, 0f, -5f), 1.6f, -20f, true);
            BuildBarrel(new Vector3(31f, 0f, -7f), barrelRust);
            BuildBarrel(new Vector3(44f, 0f, 5f), barrelBlue);

            BuildFence(new Vector3(24f, 0f, 14f), new Vector3(58f, 0f, 14f));
            BuildFence(new Vector3(58f, 0f, 14f), new Vector3(58f, 0f, -16f));
            BuildWatchtower(new Vector3(16f, 0f, 82f));

            // ---- Outros povoados ----
            BuildHouse(new Vector3(78f, 0f, -72f), 10f, 9f, 4.2f, false, wallBlue);
            BuildHouse(new Vector3(92f, 0f, -58f), 9f, 8f, 3.8f, true, woodHouse, true);
            BuildHouse(new Vector3(-86f, 0f, -46f), 11f, 9f, 4.3f, false, wallPink);
            BuildHouse(new Vector3(-72f, 0f, -62f), 9f, 8f, 3.8f, true, wallGreen);
            BuildHouse(new Vector3(-64f, 0f, 86f), 10f, 8.5f, 4f, false, wallYellow);
            BuildHouse(new Vector3(-48f, 0f, 98f), 9f, 8f, 3.8f, true, woodHouse);
            BuildHouse(new Vector3(88f, 0f, 78f), 10.5f, 9f, 4.2f, true, wallPink);
            BuildHouse(new Vector3(72f, 0f, 94f), 9f, 8f, 3.8f, false, wallWhite);
            BuildHouse(new Vector3(6f, 0f, -122f), 9f, 7.5f, 3.7f, false, woodHouse, true);
            BuildWarehouse(new Vector3(-96f, 0f, 38f));

            // Caixas/barris espalhados como cobertura
            Vector3[] crateSpots =
            {
                new Vector3(70f,0f,-60f), new Vector3(-78f,0f,-36f), new Vector3(-56f,0f,76f),
                new Vector3(80f,0f,66f), new Vector3(0f,0f,-70f), new Vector3(-24f,0f,-96f),
                new Vector3(44f,0f,-96f), new Vector3(-110f,0f,-8f), new Vector3(112f,0f,8f),
                new Vector3(-18f,0f,64f), new Vector3(34f,0f,58f), new Vector3(4f,0f,104f),
                new Vector3(-120f,0f,70f), new Vector3(124f,0f,-52f), new Vector3(58f,0f,-118f),
            };
            for (int i = 0; i < crateSpots.Length; i++)
            {
                BuildCrate(crateSpots[i], Rand(1.4f, 2.2f), Rand(0f, 360f), i % 2 == 0);
                if (i % 3 == 0)
                    BuildBarrel(crateSpots[i] + new Vector3(Rand(2f, 3.4f), 0f, Rand(-2f, 2f)),
                        i % 2 == 0 ? barrelRust : barrelBlue);
            }

            // ---- Vegetacao e pedras ----
            // Palmeiras perto da praia e da vila (referencia), arvores no interior
            Vector3[] heroPalms =
            {
                new Vector3(-13f,0f,-24f), new Vector3(-20f,0f,14f), new Vector3(10f,0f,28f),
                new Vector3(-6f,0f,58f), new Vector3(22f,0f,64f), new Vector3(-30f,0f,84f),
                new Vector3(38f,0f,108f), new Vector3(-44f,0f,120f),
            };
            for (int i = 0; i < heroPalms.Length; i++)
                BuildPalm(heroPalms[i], Rand(0.95f, 1.25f), Rand(-0.7f, 0.7f));

            int placed = 0, guard = 0;
            while (placed < 54 && guard++ < 700)
            {
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = Rand(45f, 195f);
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                if (TerrainHeight(x, z) < 1.2f) continue;
                if (NearBuilding(x, z, 13f)) continue;
                BuildPalm(new Vector3(x, 0f, z), Rand(0.8f, 1.3f), Rand(-0.8f, 0.8f));
                placed++;
            }
            placed = 0; guard = 0;
            while (placed < 46 && guard++ < 700)
            {
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = Rand(38f, 190f);
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                if (TerrainHeight(x, z) < 1.6f) continue;
                if (NearBuilding(x, z, 13f)) continue;
                BuildTree(new Vector3(x, 0f, z), Rand(0.85f, 1.45f));
                placed++;
            }
            Vector3[] bananaSpots =
            {
                new Vector3(-22f,0f,-8f), new Vector3(24f,0f,-20f), new Vector3(-40f,0f,16f),
                new Vector3(48f,0f,28f), new Vector3(-18f,0f,34f), new Vector3(66f,0f,-40f),
            };
            for (int i = 0; i < bananaSpots.Length; i++)
                BuildBananaPlant(bananaSpots[i], Rand(0.9f, 1.3f));

            BuildRock(new Vector3(-14f, 0f, -18f), 2.6f);   // pedra com musgo em primeiro plano
            BuildRock(new Vector3(9f, 0f, 18f), 1.9f);
            BuildRock(new Vector3(-38f, 0f, -70f), 2.4f);
            placed = 0; guard = 0;
            while (placed < 46 && guard++ < 600)
            {
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = Rand(25f, 205f);
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                if (TerrainHeight(x, z) < 0.4f) continue;
                if (NearBuilding(x, z, 10f)) continue;
                BuildRock(new Vector3(x, 0f, z), Rand(0.7f, 2.6f));
                placed++;
            }

            // Touceiras de grama/arbustos (densidade perto da vila e do caminho)
            for (int i = 0; i < 240; i++)
            {
                float x, z;
                if (i < 140)
                {
                    x = Rand(-70f, 70f);
                    z = Rand(-55f, 90f);
                }
                else
                {
                    float ang = Rand(0f, Mathf.PI * 2f);
                    float rad = Rand(30f, 185f);
                    x = Mathf.Cos(ang) * rad;
                    z = Mathf.Sin(ang) * rad;
                }
                float h = TerrainHeight(x, z);
                if (h < 1.0f || NearBuilding(x, z, 7f)) continue;
                float s = Rand(0.55f, 1.15f);
                StaticPart(worldRoot, "sphereLow",
                    i % 3 == 0 ? materials["leafPalm"] : materials["leaf"],
                    new Vector3(x, h + s * 0.14f, z),
                    new Vector3(s, s * 0.38f, s),
                    new Vector3(0f, Rand(0f, 360f), 0f), false);
            }

            // Gramado balancando com o vento (shader GrassWind)
            BuildWindGrass();

            // Nuvens e ilha distante no horizonte
            for (int i = 0; i < 13; i++)
            {
                Transform cloud = new GameObject("Nuvem").transform;
                cloud.SetParent(worldRoot, false);
                cloud.position = new Vector3(Rand(-430f, 430f), Rand(135f, 190f), Rand(250f, 470f)); // altas e longe, sem cortar no topo da tela
                int puffs = RandInt(3, 6);
                for (int p = 0; p < puffs; p++)
                {
                    float s = Rand(14f, 30f);
                    Part(cloud, "sphereLow", materials["cloud"],
                        new Vector3(p * s * 0.55f - puffs * s * 0.25f, Rand(-2f, 2f), Rand(-5f, 5f)),
                        new Vector3(s, s * 0.36f, s * 0.7f), Vector3.zero, false);
                }
            }
            GameObject farIsland = Part(worldRoot, "sphereLow", materials["leaf"],
                new Vector3(215f, -4f, -330f), new Vector3(190f, 42f, 90f),
                new Vector3(0f, 24f, 0f), false);
            farIsland.name = "IlhaDistante";
            Part(worldRoot, "sphereLow", materials["rock"],
                new Vector3(150f, -3f, -285f), new Vector3(80f, 30f, 55f),
                new Vector3(0f, -18f, 0f), false);

            BuildDropCrate();

            // Agrupa geometria estatica para reduzir draw calls no celular.
            StaticBatchingUtility.Combine(worldRoot.gameObject);
        }

        // ---- Gramado que se mexe (vento) ----
        // Milhares de touceiras cruzadas (3 quads a 60 graus) combinadas em
        // malhas por chunk de 36 m: poucos draw calls, culling por chunk e
        // fade por distancia no shader. Fora do worldRoot para o
        // StaticBatchingUtility nao fundir tudo numa malha so.
        static readonly Vector2[][] RoadSegments =
        {
            new[] { new Vector2(4f,-98f), new Vector2(4f,-42f), new Vector2(2f,-4f),
                    new Vector2(0f,42f), new Vector2(-4f,96f), new Vector2(-2f,150f),
                    new Vector2(6f,188f) },
            new[] { new Vector2(-60f,-8f), new Vector2(-22f,-8f),
                    new Vector2(18f,-8f), new Vector2(54f,-8f) },
            new[] { new Vector2(0f,42f), new Vector2(42f,60f), new Vector2(80f,74f) },
            new[] { new Vector2(0f,42f), new Vector2(-34f,66f), new Vector2(-60f,84f) },
            new[] { new Vector2(-22f,-8f), new Vector2(-52f,-30f), new Vector2(-82f,-42f) },
            new[] { new Vector2(18f,-8f), new Vector2(56f,-30f), new Vector2(80f,-64f) },
        };

        bool NearRoad(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            for (int r = 0; r < RoadSegments.Length; r++)
            {
                Vector2[] pts = RoadSegments[r];
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    Vector2 a = pts[i], b = pts[i + 1];
                    Vector2 ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    if (Vector2.Distance(p, a + ab * t) < margin) return true;
                }
            }
            return false;
        }

        // Textura procedural de laminas com alpha: feixes curvos afinando
        // ate a ponta, quase brancos (o shader tinge base->topo).
        Texture2D MakeGrassBladeTexture()
        {
            const int w = 128, h = 256;
            var pixels = new Color[w * h]; // transparente
            for (int blade = 0; blade < 30; blade++)
            {
                float baseX = Rand(0.06f, 0.94f) * w;
                float lean = Rand(-26f, 26f);
                float topY = Rand(0.62f, 1.0f) * h;
                float halfWidth = Rand(2.6f, 4.2f);
                float shade = Rand(0.72f, 1.05f);
                for (int step = 0; step <= 40; step++)
                {
                    float t = step / 40f;
                    float cx = baseX + lean * t * t;
                    float cy = topY * t;
                    float r = halfWidth * (1f - t * 0.92f);
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r));
                    int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + r));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r));
                    int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + r));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float dx = x - cx, dy = (y - cy) * 0.6f;
                            if (dx * dx + dy * dy > r * r) continue;
                            float edge = 1f - Mathf.Abs(dx) / Mathf.Max(0.001f, r);
                            var c = new Color(0.82f * shade, 0.98f * shade,
                                0.70f * shade, 1f) * (0.75f + edge * 0.35f);
                            c.a = 1f;
                            if (pixels[y * w + x].a < 0.5f || c.g > pixels[y * w + x].g)
                                pixels[y * w + x] = c;
                        }
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.name = "LaminasGrama";
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            tex.Apply(true, false);
            return tex;
        }

        void BuildWindGrass()
        {
            Shader shader = Shader.Find("BattleClubs/GrassWind");
            Material mat;
            if (shader != null)
            {
                mat = new Material(shader);
                mat.SetTexture("_MainTex", MakeGrassBladeTexture());
            }
            else
            {
                // Fallback sem balanco (shader removido do build): cutout
                // Standard com a mesma textura, para nunca sumir o gramado.
                mat = new Material(Shader.Find("Standard"));
                mat.SetTexture("_MainTex", MakeGrassBladeTexture());
                mat.SetFloat("_Mode", 1f); // Cutout
                mat.SetFloat("_Cutoff", 0.42f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.color = new Color(0.35f, 0.62f, 0.22f);
            }
            mat.name = "GramadoVento";

            const float chunkSize = 36f;
            const int targetTufts = 12000;
            var chunks = new Dictionary<long, List<Vector3>>();
            var chunkUvs = new Dictionary<long, List<Vector2>>();
            var chunkCols = new Dictionary<long, List<Color>>();
            var chunkTris = new Dictionary<long, List<int>>();

            int placed = 0, guard = 0;
            while (placed < targetTufts && guard++ < targetTufts * 4)
            {
                float x, z;
                if (placed < targetTufts * 0.55f)
                {
                    // Densidade maior perto da vila/spawn.
                    float ang = Rand(0f, Mathf.PI * 2f);
                    float rad = Mathf.Sqrt(Rand(0f, 1f)) * 95f;
                    x = Mathf.Cos(ang) * rad;
                    z = -8f + Mathf.Sin(ang) * rad;
                }
                else
                {
                    float ang = Rand(0f, Mathf.PI * 2f);
                    float rad = Mathf.Sqrt(Rand(0f, 1f)) * 198f;
                    x = Mathf.Cos(ang) * rad;
                    z = Mathf.Sin(ang) * rad;
                }
                float h = TerrainHeight(x, z);
                if (h < 0.9f) continue;                    // praia/areia sem grama
                if (NearBuilding(x, z, 1.2f)) continue;    // fora das casas
                if (NearRoad(x, z, 4.6f)) continue;        // fora do asfalto
                // Manchas naturais: clareiras onde o ruido e baixo.
                if (Fbm(x * 0.02f + 55f, z * 0.02f, 3) < 0.34f && Rand(0f, 1f) < 0.8f)
                    continue;

                long key = ((long)Mathf.FloorToInt(x / chunkSize) << 32) |
                           (uint)Mathf.FloorToInt(z / chunkSize);
                List<Vector3> verts;
                if (!chunks.TryGetValue(key, out verts))
                {
                    verts = new List<Vector3>();
                    chunks[key] = verts;
                    chunkUvs[key] = new List<Vector2>();
                    chunkCols[key] = new List<Color>();
                    chunkTris[key] = new List<int>();
                }
                List<Vector2> uvs = chunkUvs[key];
                List<Color> cols = chunkCols[key];
                List<int> tris = chunkTris[key];

                float width = Rand(0.95f, 1.55f);
                float height = Rand(0.55f, 1.05f);
                float yaw = Rand(0f, Mathf.PI);
                float tint = Rand(0.78f, 1.18f);
                float warm = Rand(0f, 0.16f);
                var col = new Color(tint, tint * (1f - warm * 0.4f),
                    tint * (1f - warm), Rand(0f, 1f)); // alpha = fase do vento
                var basePos = new Vector3(x, h - 0.04f, z);

                for (int q = 0; q < 3; q++)
                {
                    float a = yaw + q * Mathf.PI / 3f;
                    var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (width * 0.5f);
                    int start = verts.Count;
                    verts.Add(basePos - side);
                    verts.Add(basePos + side);
                    verts.Add(basePos - side + Vector3.up * height);
                    verts.Add(basePos + side + Vector3.up * height);
                    uvs.Add(new Vector2(0f, 0f));
                    uvs.Add(new Vector2(1f, 0f));
                    uvs.Add(new Vector2(0f, 1f));
                    uvs.Add(new Vector2(1f, 1f));
                    for (int k = 0; k < 4; k++) cols.Add(col);
                    tris.Add(start); tris.Add(start + 2); tris.Add(start + 1);
                    tris.Add(start + 1); tris.Add(start + 2); tris.Add(start + 3);
                }
                placed++;
            }

            Transform grassRoot = new GameObject("GramadoVento").transform;
            foreach (KeyValuePair<long, List<Vector3>> entry in chunks)
            {
                var mesh = new Mesh();
                mesh.name = "GramaChunk";
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(entry.Value);
                mesh.SetUVs(0, chunkUvs[entry.Key]);
                mesh.SetColors(chunkCols[entry.Key]);
                mesh.SetTriangles(chunkTris[entry.Key], 0);
                mesh.RecalculateBounds();
                // Bounds folgados: o balanco desloca o topo alem da caixa.
                Bounds b = mesh.bounds;
                b.Expand(0.6f);
                mesh.bounds = b;

                GameObject go = new GameObject("GramaChunk");
                go.transform.SetParent(grassRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            Debug.Log("[BattleClubs] Gramado: " + placed + " touceiras em " +
                chunks.Count + " chunks.");
        }

        bool NearBuilding(float x, float z, float margin)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle o = obstacles[i];
                if (x > o.Min.x - margin && x < o.Max.x + margin &&
                    z > o.Min.z - margin && z < o.Max.z + margin)
                    return true;
            }
            return false;
        }

        void BuildDropCrate()
        {
            dropRoot = new GameObject("DropParaquedas").transform;
            dropRoot.SetParent(worldRoot, false);
            Part(dropRoot, "box", materials["wood"], Vector3.zero,
                new Vector3(1.5f, 1.5f, 1.5f), Vector3.zero, true);
            Part(dropRoot, "box", materials["redCross"], new Vector3(0f, 0.78f, 0f),
                new Vector3(1.55f, 0.12f, 0.45f), Vector3.zero, false);
            Part(dropRoot, "sphere", materials["redCross"], new Vector3(0f, 2.6f, 0f),
                new Vector3(4.4f, 1.7f, 4.4f), Vector3.zero, false);
            Part(dropRoot, "sphere", materials["white"], new Vector3(0f, 2.75f, 0f),
                new Vector3(3.2f, 1.45f, 3.2f), Vector3.zero, false);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + 45f;
                Vector3 edge = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * 1.9f, 2.1f,
                    Mathf.Sin(ang * Mathf.Deg2Rad) * 1.9f);
                Part(dropRoot, "cylinder", materials["black"], edge * 0.55f + new Vector3(0f, 0.8f, 0f),
                    new Vector3(0.05f, 2.4f, 0.05f),
                    new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * 38f, 0f,
                        -Mathf.Cos(ang * Mathf.Deg2Rad) * 38f), false);
            }
            dropRoot.gameObject.SetActive(false);
        }

        // =====================================================================
        // PERSONAGENS ARREDONDADOS
        // =====================================================================
        struct Outfit
        {
            public Color Shirt, Shorts, Skin, Hair, Cap, Pack, Shoes;
            public bool TankTop;
        }

        Outfit GetOutfit(int index, bool isPlayer)
        {
            if (isPlayer)
            {
                // Visual da referencia: bone preto, regata branca, bermuda
                // escura, mochila tatica verde-oliva, tenis claro.
                return new Outfit
                {
                    Shirt = new Color(0.94f, 0.93f, 0.90f),
                    Shorts = new Color(0.16f, 0.17f, 0.19f),
                    Skin = new Color(0.78f, 0.55f, 0.40f),
                    Hair = new Color(0.10f, 0.08f, 0.07f),
                    Cap = new Color(0.07f, 0.07f, 0.09f),
                    Pack = new Color(0.30f, 0.34f, 0.22f),
                    Shoes = new Color(0.88f, 0.88f, 0.86f),
                    TankTop = true
                };
            }
            Color[] shirts =
            {
                new Color(0.20f,0.42f,0.72f), new Color(0.75f,0.22f,0.18f),
                new Color(0.18f,0.55f,0.34f), new Color(0.92f,0.72f,0.20f),
                new Color(0.45f,0.28f,0.62f), new Color(0.90f,0.90f,0.88f),
                new Color(0.16f,0.16f,0.18f), new Color(0.85f,0.45f,0.16f),
            };
            Color[] skins =
            {
                new Color(0.92f,0.70f,0.55f), new Color(0.78f,0.55f,0.40f),
                new Color(0.58f,0.38f,0.26f), new Color(0.42f,0.27f,0.18f),
            };
            Color[] packs =
            {
                new Color(0.30f,0.34f,0.22f), new Color(0.25f,0.28f,0.36f),
                new Color(0.42f,0.30f,0.20f), new Color(0.20f,0.20f,0.22f),
            };
            return new Outfit
            {
                Shirt = shirts[index % shirts.Length],
                Shorts = index % 3 == 0 ? new Color(0.25f, 0.32f, 0.45f)
                    : new Color(0.18f, 0.19f, 0.21f),
                Skin = skins[index % skins.Length],
                Hair = index % 4 == 0 ? new Color(0.35f, 0.22f, 0.12f)
                    : new Color(0.10f, 0.08f, 0.07f),
                Cap = shirts[(index + 3) % shirts.Length],
                Pack = packs[index % packs.Length],
                Shoes = index % 2 == 0 ? new Color(0.88f, 0.88f, 0.86f)
                    : new Color(0.15f, 0.15f, 0.17f),
                TankTop = index % 3 == 0
            };
        }

        Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        CharacterRig BuildCharacter(bool isPlayer, int outfitIndex)
        {
            Outfit o = GetOutfit(outfitIndex, isPlayer);
            string tag = isPlayer ? "Jogador" : "Bot" + outfitIndex;
            Material skin = SkinMaterial("skin_" + tag, o.Skin);
            Material shirt = FabricMaterial("shirt_" + tag, o.Shirt);
            Material shorts = FabricMaterial("shorts_" + tag, o.Shorts);
            Material hair = FabricMaterial("hair_" + tag, o.Hair);
            Material cap = FabricMaterial("cap_" + tag, o.Cap);
            Material pack = FabricMaterial("pack_" + tag, o.Pack);
            Material packDark = FabricMaterial("packDark_" + tag, o.Pack * 0.72f);
            Material shoes = FabricMaterial("shoes_" + tag, o.Shoes);

            CharacterRig rig = new CharacterRig();
            rig.Root = new GameObject(tag);
            rig.Body = Pivot(rig.Root.transform, "Corpo", Vector3.zero);
            Transform body = rig.Body;

            // Quadril / bermuda
            Part(body, "sphere", shorts, new Vector3(0f, 0.98f, 0f),
                new Vector3(0.44f, 0.34f, 0.33f), Vector3.zero, true);
            Part(body, "capsule", shorts, new Vector3(0f, 1.06f, 0f),
                new Vector3(0.42f, 0.30f, 0.32f), Vector3.zero, true);
            // Cinto
            Part(body, "cylinder", materials["black"], new Vector3(0f, 1.14f, 0f),
                new Vector3(0.44f, 0.09f, 0.35f), Vector3.zero, false);

            // Tronco afunilado (regata/camiseta) + peito e ombros
            rig.Torso = Pivot(body, "Tronco", new Vector3(0f, 1.12f, 0f));
            Part(rig.Torso, "capsule", shirt, new Vector3(0f, 0.24f, 0f),
                new Vector3(0.50f, 0.62f, 0.35f), Vector3.zero, true);
            Part(rig.Torso, "sphere", shirt, new Vector3(0f, 0.44f, 0.02f),
                new Vector3(0.54f, 0.36f, 0.38f), Vector3.zero, true);
            if (o.TankTop)
            {
                // Alcas da regata sobre os ombros
                Part(rig.Torso, "capsule", shirt, new Vector3(-0.17f, 0.52f, 0f),
                    new Vector3(0.13f, 0.24f, 0.30f), Vector3.zero, false);
                Part(rig.Torso, "capsule", shirt, new Vector3(0.17f, 0.52f, 0f),
                    new Vector3(0.13f, 0.24f, 0.30f), Vector3.zero, false);
            }

            // Pescoco e cabeca
            Part(body, "cylinder", skin, new Vector3(0f, 1.62f, 0f),
                new Vector3(0.17f, 0.22f, 0.17f), Vector3.zero, true);
            rig.Head = Pivot(body, "Cabeca", new Vector3(0f, 1.66f, 0f));
            Part(rig.Head, "sphere", skin, new Vector3(0f, 0.16f, 0f),
                new Vector3(0.35f, 0.42f, 0.37f), Vector3.zero, true);
            Part(rig.Head, "sphere", skin, new Vector3(0f, 0.05f, 0.05f),
                new Vector3(0.30f, 0.26f, 0.32f), Vector3.zero, false); // mandibula
            Part(rig.Head, "sphereLow", skin, new Vector3(0f, 0.13f, 0.19f),
                new Vector3(0.09f, 0.12f, 0.10f), Vector3.zero, false); // nariz
            Part(rig.Head, "sphereLow", skin, new Vector3(-0.185f, 0.16f, 0f),
                new Vector3(0.07f, 0.11f, 0.07f), Vector3.zero, false);
            Part(rig.Head, "sphereLow", skin, new Vector3(0.185f, 0.16f, 0f),
                new Vector3(0.07f, 0.11f, 0.07f), Vector3.zero, false);
            if (!isPlayer)
            {
                Part(rig.Head, "sphereLow", materials["black"], new Vector3(-0.075f, 0.20f, 0.175f),
                    new Vector3(0.045f, 0.045f, 0.03f), Vector3.zero, false);
                Part(rig.Head, "sphereLow", materials["black"], new Vector3(0.075f, 0.20f, 0.175f),
                    new Vector3(0.045f, 0.045f, 0.03f), Vector3.zero, false);
            }
            // Cabelo curto atras/laterais + bone com aba
            Part(rig.Head, "sphere", hair, new Vector3(0f, 0.24f, -0.045f),
                new Vector3(0.37f, 0.34f, 0.38f), Vector3.zero, true);
            Part(rig.Head, "sphere", cap, new Vector3(0f, 0.335f, -0.01f),
                new Vector3(0.40f, 0.25f, 0.42f), Vector3.zero, true);
            Part(rig.Head, "cylinder", cap, new Vector3(0f, 0.285f, 0.27f),
                new Vector3(0.34f, 0.045f, 0.34f), new Vector3(6f, 0f, 0f), true);
            Part(rig.Head, "sphereLow", cap, new Vector3(0f, 0.46f, -0.01f),
                new Vector3(0.09f, 0.06f, 0.09f), Vector3.zero, false);

            // Bracos com ombro/cotovelo (pele na regata, manga na camiseta)
            rig.ShoulderL = BuildArm(body, -1f, skin, shirt, o.TankTop, out rig.ElbowL);
            rig.ShoulderR = BuildArm(body, 1f, skin, shirt, o.TankTop, out rig.ElbowR);

            // Pernas com quadril/joelho, bermuda, canela e tenis
            rig.HipL = BuildLeg(body, -1f, skin, shorts, shoes, out rig.KneeL);
            rig.HipR = BuildLeg(body, 1f, skin, shorts, shoes, out rig.KneeR);

            // Mochila tatica detalhada nas costas
            BuildBackpack(body, pack, packDark, isPlayer);

            // Arma nas maos (modelo trocado conforme o loot)
            rig.GunRoot = Pivot(body, "Arma", new Vector3(0.20f, 1.40f, 0.34f));
            rig.Muzzle = Pivot(rig.GunRoot, "BocaDoCano", new Vector3(0f, 0.03f, 0.85f));

            rig.Animate(0f, 0f, false);
            return rig;
        }

        Transform BuildArm(Transform body, float side, Material skin, Material shirt,
            bool tankTop, out Transform elbow)
        {
            Transform shoulder = Pivot(body, side < 0 ? "OmbroE" : "OmbroD",
                new Vector3(side * 0.30f, 1.52f, 0f));
            // Deltoide arredondado
            Part(shoulder, "sphere", tankTop ? skin : shirt, Vector3.zero,
                new Vector3(0.23f, 0.25f, 0.23f), Vector3.zero, true);
            // Braco superior
            Part(shoulder, "capsule", tankTop ? skin : shirt, new Vector3(side * 0.02f, -0.17f, 0f),
                new Vector3(0.185f, 0.42f, 0.185f), Vector3.zero, true);
            if (!tankTop)
            {
                Part(shoulder, "capsule", skin, new Vector3(side * 0.02f, -0.30f, 0f),
                    new Vector3(0.165f, 0.24f, 0.165f), Vector3.zero, true);
            }
            elbow = Pivot(shoulder, "Cotovelo", new Vector3(side * 0.03f, -0.37f, 0f));
            Part(elbow, "sphereLow", skin, Vector3.zero,
                new Vector3(0.15f, 0.15f, 0.15f), Vector3.zero, false);
            Part(elbow, "capsule", skin, new Vector3(0f, -0.15f, 0f),
                new Vector3(0.155f, 0.38f, 0.155f), Vector3.zero, true);
            // Mao
            Part(elbow, "sphere", skin, new Vector3(0f, -0.36f, 0.02f),
                new Vector3(0.14f, 0.18f, 0.16f), Vector3.zero, true);
            return shoulder;
        }

        Transform BuildLeg(Transform body, float side, Material skin, Material shorts,
            Material shoes, out Transform knee)
        {
            Transform hip = Pivot(body, side < 0 ? "QuadrilE" : "QuadrilD",
                new Vector3(side * 0.145f, 0.97f, 0f));
            // Coxa (pele) + perna da bermuda por cima
            Part(hip, "capsule", skin, new Vector3(0f, -0.24f, 0f),
                new Vector3(0.215f, 0.54f, 0.215f), Vector3.zero, true);
            Part(hip, "capsule", shorts, new Vector3(0f, -0.13f, 0f),
                new Vector3(0.27f, 0.38f, 0.27f), Vector3.zero, true);
            // Bolso lateral da bermuda cargo
            Part(hip, "box", shorts, new Vector3(side * 0.15f, -0.16f, 0.03f),
                new Vector3(0.07f, 0.20f, 0.18f), Vector3.zero, false);
            knee = Pivot(hip, "Joelho", new Vector3(0f, -0.49f, 0f));
            Part(knee, "sphereLow", skin, Vector3.zero,
                new Vector3(0.17f, 0.17f, 0.17f), Vector3.zero, false);
            // Canela com panturrilha
            Part(knee, "capsule", skin, new Vector3(0f, -0.21f, -0.015f),
                new Vector3(0.175f, 0.48f, 0.185f), Vector3.zero, true);
            // Meia + tenis com sola
            Part(knee, "cylinder", materials["white"], new Vector3(0f, -0.42f, 0f),
                new Vector3(0.16f, 0.10f, 0.16f), Vector3.zero, false);
            Part(knee, "sphere", shoes, new Vector3(0f, -0.485f, 0.075f),
                new Vector3(0.20f, 0.14f, 0.36f), Vector3.zero, true);
            Part(knee, "capsule", materials["black"], new Vector3(0f, -0.535f, 0.075f),
                new Vector3(0.21f, 0.07f, 0.38f), new Vector3(90f, 0f, 0f), false);
            return hip;
        }

        void BuildBackpack(Transform body, Material pack, Material packDark, bool detailed)
        {
            Transform bp = Pivot(body, "Mochila", new Vector3(0f, 1.34f, -0.31f));
            // Corpo principal arredondado
            Part(bp, "sphere", pack, Vector3.zero,
                new Vector3(0.54f, 0.72f, 0.36f), Vector3.zero, true);
            Part(bp, "sphere", pack, new Vector3(0f, -0.10f, -0.15f),
                new Vector3(0.46f, 0.52f, 0.24f), Vector3.zero, true);
            // Bolso frontal e bolsos laterais
            Part(bp, "sphere", packDark, new Vector3(0f, -0.16f, -0.26f),
                new Vector3(0.36f, 0.34f, 0.16f), Vector3.zero, true);
            Part(bp, "sphere", packDark, new Vector3(-0.30f, -0.12f, -0.05f),
                new Vector3(0.18f, 0.36f, 0.28f), Vector3.zero, true);
            Part(bp, "sphere", packDark, new Vector3(0.30f, -0.12f, -0.05f),
                new Vector3(0.18f, 0.36f, 0.28f), Vector3.zero, true);
            // Tiras MOLLE horizontais
            int rows = detailed ? 5 : 3;
            for (int i = 0; i < rows; i++)
            {
                float y = 0.24f - i * 0.13f;
                Part(bp, "box", packDark, new Vector3(0f, y, -0.335f),
                    new Vector3(0.40f, 0.055f, 0.035f), Vector3.zero, false);
            }
            // Fivelas / patch
            Part(bp, "box", FabricMaterial("patchTan", new Color(0.62f, 0.50f, 0.32f)),
                new Vector3(-0.13f, 0.16f, -0.36f), new Vector3(0.11f, 0.16f, 0.03f),
                Vector3.zero, false);
            Part(bp, "box", materials["black"], new Vector3(0.14f, -0.02f, -0.36f),
                new Vector3(0.10f, 0.08f, 0.03f), Vector3.zero, false);
            // Alca superior
            Part(bp, "capsule", packDark, new Vector3(0f, 0.40f, -0.02f),
                new Vector3(0.07f, 0.26f, 0.07f), new Vector3(0f, 0f, 90f), false);
            // Alcas de ombro passando pela frente do tronco
            for (int s = -1; s <= 1; s += 2)
            {
                Part(body, "capsule", packDark, new Vector3(s * 0.19f, 1.50f, 0.10f),
                    new Vector3(0.11f, 0.34f, 0.11f), new Vector3(38f, 0f, 0f), false);
                Part(body, "capsule", packDark, new Vector3(s * 0.20f, 1.28f, 0.20f),
                    new Vector3(0.10f, 0.30f, 0.10f), new Vector3(-8f, 0f, 0f), false);
            }
        }

        void BuildGunModel(CharacterRig rig, LootKind kind)
        {
            // Limpa o modelo anterior
            for (int i = rig.GunRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = rig.GunRoot.GetChild(i);
                if (child == rig.Muzzle) continue;
                Destroy(child.gameObject);
            }
            Transform g = rig.GunRoot;
            Material metal = materials["gunMetal"];
            Material grip = materials["gunGrip"];
            float len = kind == LootKind.Pistol ? 0.34f :
                        kind == LootKind.Smg ? 0.62f :
                        kind == LootKind.Shotgun ? 0.85f : 0.95f;
            // Corpo principal
            Part(g, "box", metal, new Vector3(0f, 0f, len * 0.28f),
                new Vector3(0.085f, 0.14f, len * 0.62f), Vector3.zero, true);
            // Cano
            Part(g, "cylinder", metal, new Vector3(0f, 0.035f, len * 0.72f),
                new Vector3(0.045f, len * 0.42f, 0.045f), new Vector3(90f, 0f, 0f), false);
            // Guarda-mao
            if (kind != LootKind.Pistol)
            {
                Part(g, "capsule", grip, new Vector3(0f, -0.015f, len * 0.58f),
                    new Vector3(0.09f, len * 0.34f, 0.09f), new Vector3(90f, 0f, 0f), false);
            }
            // Carregador curvo (duas partes)
            Part(g, "box", metal, new Vector3(0f, -0.16f, len * 0.30f),
                new Vector3(0.07f, 0.26f, 0.11f), new Vector3(14f, 0f, 0f), false);
            Part(g, "box", metal, new Vector3(0f, -0.30f, len * 0.36f),
                new Vector3(0.065f, 0.16f, 0.10f), new Vector3(28f, 0f, 0f), false);
            // Empunhadura e coronha
            Part(g, "capsule", grip, new Vector3(0f, -0.15f, len * 0.08f),
                new Vector3(0.075f, 0.24f, 0.075f), new Vector3(18f, 0f, 0f), false);
            if (kind == LootKind.Rifle || kind == LootKind.Shotgun)
            {
                Part(g, "box", grip, new Vector3(0f, -0.03f, -len * 0.16f),
                    new Vector3(0.08f, 0.16f, len * 0.30f), new Vector3(-6f, 0f, 0f), false);
                // Mira optica
                Part(g, "cylinder", metal, new Vector3(0f, 0.13f, len * 0.30f),
                    new Vector3(0.07f, 0.22f, 0.07f), new Vector3(90f, 0f, 0f), false);
                Part(g, "sphereLow", materials["glass"], new Vector3(0f, 0.13f, len * 0.42f),
                    new Vector3(0.055f, 0.055f, 0.03f), Vector3.zero, false);
            }
            else
            {
                Part(g, "box", metal, new Vector3(0f, 0.10f, len * 0.55f),
                    new Vector3(0.03f, 0.07f, 0.03f), Vector3.zero, false);
            }
            rig.Muzzle.localPosition = new Vector3(0f, 0.035f, len + 0.06f);
        }

        // =====================================================================
        // LOOT
        // =====================================================================
        Material LootGlowMaterial(LootKind kind)
        {
            string key = "lootGlow_" + kind;
            if (materials.ContainsKey(key)) return materials[key];
            Color c = kind == LootKind.Medkit ? new Color(0.2f, 0.9f, 0.35f) :
                      kind == LootKind.Armor ? new Color(0.3f, 0.6f, 1f) :
                      kind == LootKind.Ammo ? new Color(1f, 0.8f, 0.25f) :
                      new Color(1f, 0.45f, 0.15f);
            Material m = new Material(Shader.Find("Standard"));
            m.name = key;
            m.color = new Color(c.r, c.g, c.b, 0.55f);
            m.SetColor("_EmissionColor", c * 0.9f);
            m.EnableKeyword("_EMISSION");
            SetTransparent(m, 0.55f);
            materials[key] = m;
            return m;
        }

        void SpawnLootAt(LootKind kind, Vector3 pos)
        {
            float baseY = TerrainHeight(pos.x, pos.z);
            GameObject root = new GameObject("Loot_" + kind);
            root.transform.SetParent(lootRoot, false);
            root.transform.position = new Vector3(pos.x, baseY, pos.z);
            // Anel de brilho no chao para enxergar de longe
            Part(root.transform, "cylinder", LootGlowMaterial(kind), new Vector3(0f, 0.06f, 0f),
                new Vector3(1.15f, 0.05f, 1.15f), Vector3.zero, false);

            Transform item = Pivot(root.transform, "Item", new Vector3(0f, 0.55f, 0f));
            if (kind == LootKind.Medkit)
            {
                Part(item, "box", materials["white"], Vector3.zero,
                    new Vector3(0.62f, 0.42f, 0.30f), Vector3.zero, true);
                Part(item, "box", materials["redCross"], new Vector3(0f, 0f, 0.17f),
                    new Vector3(0.34f, 0.12f, 0.04f), Vector3.zero, false);
                Part(item, "box", materials["redCross"], new Vector3(0f, 0f, 0.17f),
                    new Vector3(0.12f, 0.34f, 0.04f), Vector3.zero, false);
                Part(item, "capsule", materials["black"], new Vector3(0f, 0.30f, 0f),
                    new Vector3(0.06f, 0.34f, 0.06f), new Vector3(0f, 0f, 90f), false);
            }
            else if (kind == LootKind.Armor)
            {
                Part(item, "sphere", FabricMaterial("armorMat", new Color(0.22f, 0.28f, 0.38f)),
                    Vector3.zero, new Vector3(0.58f, 0.68f, 0.34f), Vector3.zero, true);
                Part(item, "box", materials["gunMetal"], new Vector3(0f, 0.02f, 0.19f),
                    new Vector3(0.42f, 0.48f, 0.06f), Vector3.zero, false);
            }
            else if (kind == LootKind.Ammo)
            {
                Part(item, "box", FabricMaterial("ammoBox", new Color(0.32f, 0.38f, 0.22f)),
                    Vector3.zero, new Vector3(0.55f, 0.34f, 0.38f), Vector3.zero, true);
                for (int i = 0; i < 3; i++)
                {
                    Part(item, "cylinder", PlainMaterial("brass", new Color(0.85f, 0.65f, 0.25f), 0.6f, 0.8f),
                        new Vector3(-0.15f + i * 0.15f, 0.28f, 0f),
                        new Vector3(0.07f, 0.24f, 0.07f), Vector3.zero, false);
                }
            }
            else
            {
                // Arma flutuando girando sobre uma caixinha
                Part(item, "box", materials["woodDark"], new Vector3(0f, -0.34f, 0f),
                    new Vector3(0.95f, 0.28f, 0.55f), Vector3.zero, true);
                CharacterRig fake = new CharacterRig();
                fake.GunRoot = Pivot(item, "ArmaLoot", new Vector3(0f, 0.05f, -0.25f));
                fake.Muzzle = Pivot(fake.GunRoot, "Boca", Vector3.zero);
                BuildGunModel(fake, kind);
                fake.GunRoot.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            loots.Add(new LootItem
            {
                Kind = kind,
                Root = root,
                Position = new Vector3(pos.x, baseY, pos.z),
                BaseY = baseY,
                Taken = false
            });
        }

        void SpawnLoot()
        {
            // Loot garantido nos pontos principais
            SpawnLootAt(LootKind.Rifle, new Vector3(38f, 0f, -1f));       // galpao
            SpawnLootAt(LootKind.Smg, new Vector3(30f, 0f, 3f));
            SpawnLootAt(LootKind.Medkit, new Vector3(42f, 0f, -7f));
            SpawnLootAt(LootKind.Armor, new Vector3(34f, 0f, -8f));
            SpawnLootAt(LootKind.Shotgun, new Vector3(-27f, 0f, -10f));   // casa esquerda
            SpawnLootAt(LootKind.Ammo, new Vector3(-33f, 0f, -12f));
            SpawnLootAt(LootKind.Smg, new Vector3(-31f, 0f, 20f));
            SpawnLootAt(LootKind.Rifle, new Vector3(16f, 0f, 78f));     // torre
            SpawnLootAt(LootKind.Medkit, new Vector3(8f, 0f, 34f));
            SpawnLootAt(LootKind.Armor, new Vector3(-8f, 0f, 38f));
            SpawnLootAt(LootKind.Rifle, new Vector3(80f, 0f, -66f));
            SpawnLootAt(LootKind.Shotgun, new Vector3(-84f, 0f, -40f));
            SpawnLootAt(LootKind.Smg, new Vector3(-60f, 0f, 80f));
            SpawnLootAt(LootKind.Rifle, new Vector3(86f, 0f, 72f));
            SpawnLootAt(LootKind.Medkit, new Vector3(4f, 0f, -112f));

            LootKind[] pool =
            {
                LootKind.Pistol, LootKind.Smg, LootKind.Smg, LootKind.Rifle,
                LootKind.Shotgun, LootKind.Ammo, LootKind.Ammo, LootKind.Medkit,
                LootKind.Armor, LootKind.Ammo
            };
            int placed = 0, guard = 0;
            while (placed < 55 && guard++ < 800)
            {
                float ang = Rand(0f, Mathf.PI * 2f);
                float rad = Rand(12f, 185f);
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                if (TerrainHeight(x, z) < 1.1f) continue;
                if (NearBuilding(x, z, 2.5f)) continue;
                SpawnLootAt(pool[RandInt(0, pool.Length)], new Vector3(x, 0f, z));
                placed++;
            }
        }

        WeaponDef WeaponFor(LootKind kind)
        {
            for (int i = 0; i < Weapons.Length; i++)
                if (Weapons[i].Kind == kind) return Weapons[i];
            return Weapons[0];
        }

        void SpawnPlayerAndBots()
        {
            playerPos = new Vector3(0f, TerrainHeight(0f, -36f), -36f);
            playerYaw = 0f; // olhando para a vila (+Z): galpao a direita, casa a esquerda, mar ao fundo
            camYaw = playerYaw;
            playerRig = BuildCharacter(true, 0);
            playerWeapon = Weapons[0];
            weaponSlots[0] = Weapons[0];
            weaponSlots[1] = null;
            slotAmmo[0] = Weapons[0].Magazine;
            slotAmmo[1] = 0;
            activeSlot = 0;
            ammoInMag = playerWeapon.Magazine;
            BuildGunModel(playerRig, playerWeapon.Kind);
            playerRig.Root.transform.position = playerPos;
            playerRig.Root.transform.rotation = Quaternion.Euler(0f, playerYaw, 0f);

            for (int i = 0; i < BotCount; i++)
            {
                float ang = (i / (float)BotCount) * Mathf.PI * 2f + Rand(-0.15f, 0.15f);
                float rad = Rand(55f, 165f);
                float x = Mathf.Cos(ang) * rad;
                float z = Mathf.Sin(ang) * rad;
                int guard = 0;
                while ((TerrainHeight(x, z) < 1.3f || NearBuilding(x, z, 4f)) && guard++ < 60)
                {
                    ang += 0.35f;
                    rad = Rand(45f, 160f);
                    x = Mathf.Cos(ang) * rad;
                    z = Mathf.Sin(ang) * rad;
                }
                Bot bot = new Bot();
                bot.Name = BotNames[i % BotNames.Length];
                bot.Position = new Vector3(x, TerrainHeight(x, z), z);
                bot.Yaw = Rand(0f, 360f);
                bot.Weapon = Weapons[RandInt(0, Weapons.Length)];
                bot.AmmoInMag = bot.Weapon.Magazine;
                bot.Speed = Rand(4.1f, 5.3f);
                bot.ShootCooldown = Rand(7f, 13f); // nao atira assim que a partida comeca
                bot.MoveTarget = bot.Position;
                bot.Rig = BuildCharacter(false, i + 1);
                BuildGunModel(bot.Rig, bot.Weapon.Kind);
                bot.Rig.Root.transform.position = bot.Position;
                bot.Rig.Root.transform.rotation = Quaternion.Euler(0f, bot.Yaw, 0f);
                bots.Add(bot);
            }
        }

        // =====================================================================
        // ZONA SEGURA
        // =====================================================================
        void BuildZoneWall()
        {
            int segments = 64;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float ang = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(ang), z = Mathf.Sin(ang);
                verts.Add(new Vector3(x, -4f, z));
                verts.Add(new Vector3(x, 55f, z));
                uvs.Add(new Vector2(i / (float)segments * 24f, 0f));
                uvs.Add(new Vector2(i / (float)segments * 24f, 3f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                tris.Add(a); tris.Add(a + 1); tris.Add(a + 2);
                tris.Add(a + 1); tris.Add(a + 3); tris.Add(a + 2);
            }
            Mesh mesh = new Mesh();
            mesh.name = "ParedeZona";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            Material zoneMat = new Material(Shader.Find("Standard"));
            zoneMat.name = "ZonaSegura";
            zoneMat.color = new Color(0.25f, 0.65f, 1f, 0.20f);
            zoneMat.SetColor("_EmissionColor", new Color(0.1f, 0.4f, 0.9f) * 0.7f);
            zoneMat.EnableKeyword("_EMISSION");
            zoneMat.SetInt("_Cull", 0);
            SetTransparent(zoneMat, 0.20f);
            materials["zone"] = zoneMat;

            zoneWall = new GameObject("ZonaSegura");
            MeshFilter mf = zoneWall.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = zoneWall.AddComponent<MeshRenderer>();
            mr.sharedMaterial = zoneMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            UpdateZoneWall();
        }

        void UpdateZoneWall()
        {
            if (zoneWall == null) return;
            zoneWall.transform.position = new Vector3(zoneCenter.x, 0f, zoneCenter.z);
            zoneWall.transform.localScale = new Vector3(zoneRadius, 1f, zoneRadius);
        }

        void UpdateZone(float dt)
        {
            if (zonePhase >= ZoneRadii.Length - 1)
            {
                // Fase final: dano continuo fora do circulo pequeno
                ApplyZoneDamage(dt);
                return;
            }
            zoneTimer -= dt;
            if (!zoneShrinking && zoneTimer <= 0f)
            {
                zoneShrinking = true;
                zoneFromCenter = zoneCenter;
                zoneFromRadius = zoneRadius;
                zonePhase++;
                zoneToRadius = ZoneRadii[zonePhase];
                float maxShift = Mathf.Max(0f, zoneFromRadius - zoneToRadius) * 0.75f;
                float ang = Rand(0f, Mathf.PI * 2f);
                float shift = Rand(0f, maxShift);
                zoneToCenter = zoneFromCenter + new Vector3(
                    Mathf.Cos(ang) * shift, 0f, Mathf.Sin(ang) * shift);
                zoneTimer = ZoneShrinkTime[zonePhase];
                ShowMessage("A zona segura esta encolhendo!", 3.5f);
            }
            else if (zoneShrinking)
            {
                float total = ZoneShrinkTime[zonePhase];
                float t = 1f - Mathf.Clamp01(zoneTimer / total);
                zoneCenter = Vector3.Lerp(zoneFromCenter, zoneToCenter, t);
                zoneRadius = Mathf.Lerp(zoneFromRadius, zoneToRadius, t);
                if (zoneTimer <= 0f)
                {
                    zoneShrinking = false;
                    zoneTimer = ZoneWait[zonePhase];
                    ShowMessage("Nova zona segura definida", 2.5f);
                }
            }
            UpdateZoneWall();
            ApplyZoneDamage(dt);
        }

        bool InsideZone(Vector3 pos)
        {
            float dx = pos.x - zoneCenter.x;
            float dz = pos.z - zoneCenter.z;
            return dx * dx + dz * dz <= zoneRadius * zoneRadius;
        }

        float zoneDamageTick;
        void ApplyZoneDamage(float dt)
        {
            zoneDamageTick += dt;
            if (zoneDamageTick < 1f) return;
            zoneDamageTick = 0f;
            float dps = 2f + zonePhase * 1.6f;
            if (!InsideZone(playerPos) && state == GameState.Playing)
            {
                DamagePlayer(dps, "a zona segura");
                ShowMessage("Voce esta fora da zona segura!", 1.2f);
            }
            for (int i = 0; i < bots.Count; i++)
            {
                Bot b = bots[i];
                if (b.Alive && !InsideZone(b.Position))
                    DamageBot(b, dps, false, null);
            }
        }

        // =====================================================================
        // FISICA SIMPLES / COLISOES / VISADA
        // =====================================================================
        // =====================================================================
        // PEGADAS NA AREIA: decal procedural (sola escura com relevo via alpha
        // + normal map), pool de 200, fade em ~20 s. So em terreno baixo
        // (praia, h < 1.2); na grama/rua nao deixa marca.
        // =====================================================================
        const int FootprintPoolSize = 200;
        const float FootprintLife = 20f;

        // Forma da sola 0..1: antepe oval + calcanhar + arco estreito
        // deslocado (o espelhamento diferencia pe esquerdo/direito).
        static float FootprintShape(float u, float v)
        {
            float fore = EllipseDist(u, v, 0.50f, 0.70f, 0.30f, 0.26f);
            float heel = EllipseDist(u, v, 0.50f, 0.20f, 0.24f, 0.17f);
            float arch = EllipseDist(u, v, 0.62f, 0.45f, 0.15f, 0.20f);
            float d = Mathf.Min(fore, Mathf.Min(heel, arch));
            return SStep(1.05f, 0.72f, d); // borda suave
        }

        static float EllipseDist(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx;
            float dy = (v - cy) / ry;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        Material FootprintMaterial()
        {
            if (footprintMaterial != null) return footprintMaterial;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.name = "Pegada";
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float shape = FootprintShape(u, v);
                    // Sulcos da sola: faixas transversais alternadas.
                    float tread = 0.72f + 0.28f * Mathf.Sin(v * 46f);
                    float grain = Grain(u, v, 260f, 41f);
                    // Interior: areia seca clara prensada (aprovado: nao molhada).
                    Color inside = new Color(0.62f, 0.52f, 0.38f) * (0.88f + grain * 0.24f);
                    // Borda: areia empurrada para fora, mais clara (relevo).
                    float rim = SStep(0.02f, 0.30f, shape) * SStep(0.85f, 0.45f, shape);
                    Color c = Color.Lerp(new Color(0.78f, 0.68f, 0.50f), inside,
                        SStep(0.25f, 0.75f, shape));
                    float alpha = shape * tread * 0.88f + rim * 0.35f;
                    pixels[y * size + x] = new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
                }
            }
            tex.SetPixels(pixels);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true, false);
            // Normal map: depressao da sola + sulcos (luz pega o relevo).
            Texture2D nrm = MakeNormalMap("PegadaN", 128,
                (u, v) => -FootprintShape(u, v) * (0.8f + 0.2f * Mathf.Sin(v * 46f)), 2.2f);
            nrm.wrapMode = TextureWrapMode.Clamp;

            Material m = new Material(Shader.Find("Standard"));
            m.name = "footprint";
            m.SetTexture("_MainTex", tex);
            m.SetTexture("_BumpMap", nrm);
            m.SetFloat("_BumpScale", 1.4f);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Glossiness", 0.05f);
            m.SetFloat("_Metallic", 0f);
            // Transparente com fade (alpha da textura x alpha do _Color via
            // MaterialPropertyBlock, sem clonar material por pegada).
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            footprintMaterial = m;
            footprintBlock = new MaterialPropertyBlock();
            return m;
        }

        Vector3 TerrainNormalAt(float x, float z)
        {
            const float e = 0.6f;
            float hl = TerrainHeight(x - e, z), hr = TerrainHeight(x + e, z);
            float hd = TerrainHeight(x, z - e), hu = TerrainHeight(x, z + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        // Deixa uma pegada em pos andando na direcao dir (so na praia).
        void SpawnFootprint(Vector3 pos, Vector3 dir, bool leftFoot)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            Vector3 footPos = pos + side * (leftFoot ? -0.11f : 0.11f);
            float h = TerrainHeight(footPos.x, footPos.z);
            if (h >= 1.2f) return; // grama/rua: sem marca

            Footprint fp;
            if (footprints.Count < FootprintPoolSize)
            {
                GameObject go = Part(fxRoot, "quad", FootprintMaterial(),
                    Vector3.zero, Vector3.one, Vector3.zero, false);
                go.name = "Pegada";
                fp = new Footprint { Root = go, Renderer = go.GetComponent<MeshRenderer>() };
                fp.Renderer.receiveShadows = false;
                footprints.Add(fp);
            }
            else
            {
                fp = footprints[footprintCursor]; // recicla a mais antiga
                footprintCursor = (footprintCursor + 1) % FootprintPoolSize;
            }

            Vector3 normal = TerrainNormalAt(footPos.x, footPos.z);
            fp.Root.transform.position = new Vector3(footPos.x, h, footPos.z) + normal * 0.025f;
            // Quad XY: +Z = normal do terreno, +Y (dedos, v=1) = direcao.
            // scale.x negativo espelha o arco para o outro pe (Cull Off).
            fp.Root.transform.rotation = Quaternion.LookRotation(normal, dir);
            fp.Root.transform.localScale = new Vector3(leftFoot ? 0.17f : -0.17f, 0.34f, 1f);
            fp.Life = FootprintLife;
            fp.Root.SetActive(true);
            SetFootprintAlpha(fp, 1f);
        }

        void SetFootprintAlpha(Footprint fp, float alpha)
        {
            footprintBlock.SetColor("_Color", new Color(1f, 1f, 1f, alpha));
            fp.Renderer.SetPropertyBlock(footprintBlock);
        }

        void UpdateFootprints(float dt)
        {
            for (int i = 0; i < footprints.Count; i++)
            {
                Footprint fp = footprints[i];
                if (fp.Life <= 0f) continue;
                fp.Life -= dt;
                if (fp.Life <= 0f)
                {
                    fp.Root.SetActive(false);
                }
                else if (fp.Life < 6f) // ultimos 6 s: fade suave
                {
                    SetFootprintAlpha(fp, fp.Life / 6f);
                }
            }
        }

        Vector3 ForwardFromYaw(float yawDeg)
        {
            float r = yawDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
        }

        float YawFromDirection(Vector3 dir)
        {
            return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }

        float AngleDifference(float a, float b)
        {
            float d = (a - b) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }

        void ResolveCollisions(ref Vector3 pos, float radius)
        {
            float distFromCenter = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
            float maxDist = IslandRadius + 6f;
            if (distFromCenter > maxDist)
            {
                float s = maxDist / distFromCenter;
                pos.x *= s;
                pos.z *= s;
            }
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle o = obstacles[i];
                if (pos.y > o.Max.y - 0.25f) continue;      // acima do obstaculo
                if (pos.y + 1.7f < o.Min.y) continue;       // abaixo dele
                float closestX = Mathf.Clamp(pos.x, o.Min.x, o.Max.x);
                float closestZ = Mathf.Clamp(pos.z, o.Min.z, o.Max.z);
                float dx = pos.x - closestX;
                float dz = pos.z - closestZ;
                float d2 = dx * dx + dz * dz;
                if (d2 > radius * radius) continue;
                if (d2 > 0.0001f)
                {
                    float d = Mathf.Sqrt(d2);
                    pos.x = closestX + dx / d * radius;
                    pos.z = closestZ + dz / d * radius;
                }
                else
                {
                    // Dentro da caixa: empurra pelo eixo de menor penetracao
                    float left = pos.x - o.Min.x;
                    float right = o.Max.x - pos.x;
                    float back = pos.z - o.Min.z;
                    float front = o.Max.z - pos.z;
                    float min = Mathf.Min(Mathf.Min(left, right), Mathf.Min(back, front));
                    if (min == left) pos.x = o.Min.x - radius;
                    else if (min == right) pos.x = o.Max.x + radius;
                    else if (min == back) pos.z = o.Min.z - radius;
                    else pos.z = o.Max.z + radius;
                }
            }
        }

    }
}
