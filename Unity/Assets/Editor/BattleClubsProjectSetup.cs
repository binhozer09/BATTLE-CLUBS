#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ILHA FINAL - preparacao do projeto (Editor/CI).
//
// Contrato preservado do repositorio: GenerateForCI() e o buildMethod do
// workflow game-ci (.github/workflows/android-apk.yml). Ele deixa a cena
// pronta para o builder compilar o APK em seguida.
//
// O que ele faz, nesta ordem:
//   1) Baixa as texturas PBR reais CC0 (Poly Haven, 2K JPG; rough 1K, nao usado em runtime) que faltam para
//      Assets/Resources/Textures. O repositorio so carrega arquivos de
//      texto, entao as imagens vem do CDN publico durante o build.
//      Falha de download NUNCA aborta o build: loga aviso e segue, porque o
//      jogo tem fallback procedural para cada superficie.
//   2) Configura a importacao das texturas (normal map, linear, sRGB,
//      wrap Repeat, compressao padrao mobile).
//   3) Cria a cena vazia com o componente BattleClubsGame, salva em
//      Assets/Scenes/BattleClubs.unity e registra em EditorBuildSettings.
[InitializeOnLoad]
public static class BattleClubsProjectSetup
{
    const string ScenePath = "Assets/Scenes/BattleClubs.unity";
    const string TexturesAssetDir = "Assets/Resources/Textures";
    const int DownloadTimeoutMs = 60000;

    static bool autoGenerateAttempted;

    // Arquivo local -> URL direta publica (Poly Haven CDN, CC0, sem token,
    // sem cookie, sem expiracao). Tabela completa em TEXTURES_SOURCES.md.
    static readonly string[][] TextureFiles =
    {
            new[] { "grass_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/leafy_grass/leafy_grass_diff_2k.jpg" },
            new[] { "grass_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/leafy_grass/leafy_grass_nor_gl_2k.jpg" },
            new[] { "grass_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/leafy_grass/leafy_grass_rough_1k.jpg" },
            new[] { "grass_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/leafy_grass/leafy_grass_ao_2k.jpg" },
            new[] { "sand_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/sand_01/sand_01_diff_2k.jpg" },
            new[] { "sand_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/sand_01/sand_01_nor_gl_2k.jpg" },
            new[] { "sand_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/sand_01/sand_01_rough_1k.jpg" },
            new[] { "sand_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/sand_01/sand_01_ao_2k.jpg" },
            new[] { "concrete_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cracked_concrete/cracked_concrete_diff_2k.jpg" },
            new[] { "concrete_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cracked_concrete/cracked_concrete_nor_gl_2k.jpg" },
            new[] { "concrete_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/cracked_concrete/cracked_concrete_rough_1k.jpg" },
            new[] { "concrete_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/cracked_concrete/cracked_concrete_ao_2k.jpg" },
            new[] { "wood_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/wooden_planks/wooden_planks_diff_2k.jpg" },
            new[] { "wood_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/wooden_planks/wooden_planks_nor_gl_2k.jpg" },
            new[] { "wood_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/wooden_planks/wooden_planks_rough_1k.jpg" },
            new[] { "wood_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/wooden_planks/wooden_planks_ao_2k.jpg" },
            new[] { "metal_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/worn_corrugated_iron/worn_corrugated_iron_diff_2k.jpg" },
            new[] { "metal_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/worn_corrugated_iron/worn_corrugated_iron_nor_gl_2k.jpg" },
            new[] { "metal_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/worn_corrugated_iron/worn_corrugated_iron_rough_1k.jpg" },
            new[] { "metal_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/worn_corrugated_iron/worn_corrugated_iron_ao_2k.jpg" },
            new[] { "brick_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/red_brick_03/red_brick_03_diff_2k.jpg" },
            new[] { "brick_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/red_brick_03/red_brick_03_nor_gl_2k.jpg" },
            new[] { "brick_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick_03/red_brick_03_rough_1k.jpg" },
            new[] { "brick_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/red_brick_03/red_brick_03_ao_2k.jpg" },
            new[] { "plaster_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/painted_plaster_wall/painted_plaster_wall_diff_2k.jpg" },
            new[] { "plaster_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/painted_plaster_wall/painted_plaster_wall_nor_gl_2k.jpg" },
            new[] { "plaster_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/painted_plaster_wall/painted_plaster_wall_rough_1k.jpg" },
            new[] { "plaster_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/painted_plaster_wall/painted_plaster_wall_ao_2k.jpg" },
            new[] { "roof_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/clay_roof_tiles_02/clay_roof_tiles_02_diff_2k.jpg" },
            new[] { "roof_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/clay_roof_tiles_02/clay_roof_tiles_02_nor_gl_2k.jpg" },
            new[] { "roof_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/clay_roof_tiles_02/clay_roof_tiles_02_rough_1k.jpg" },
            new[] { "roof_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/clay_roof_tiles_02/clay_roof_tiles_02_ao_2k.jpg" },
            new[] { "rock_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/mossy_rock/mossy_rock_diff_2k.jpg" },
            new[] { "rock_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/mossy_rock/mossy_rock_nor_gl_2k.jpg" },
            new[] { "rock_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/mossy_rock/mossy_rock_rough_1k.jpg" },
            new[] { "rock_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/mossy_rock/mossy_rock_ao_2k.jpg" },
            new[] { "fabric_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/hessian_380/hessian_380_diff_2k.jpg" },
            new[] { "fabric_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/hessian_380/hessian_380_nor_gl_2k.jpg" },
            new[] { "fabric_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/hessian_380/hessian_380_rough_1k.jpg" },
            new[] { "fabric_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/hessian_380/hessian_380_ao_2k.jpg" },
            // Foto real de praia (aerial_beach_01, Poly Haven CC0 2K):
            // base de cor/espuma das ondas no shader BattleClubs/Water.
            new[] { "water_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/aerial_beach_01/aerial_beach_01_diff_2k.jpg" },
            // Casa de madeira: tabuas marrons naturais (weathered_brown_planks,
            // Poly Haven CC0 2K), cor de madeira normal, sem pintura.
            new[] { "woodhouse_diff.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/weathered_brown_planks/weathered_brown_planks_diff_2k.jpg" },
            new[] { "woodhouse_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/weathered_brown_planks/weathered_brown_planks_nor_gl_2k.jpg" },
            new[] { "woodhouse_rough.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/weathered_brown_planks/weathered_brown_planks_rough_1k.jpg" },
            new[] { "woodhouse_ao.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/weathered_brown_planks/weathered_brown_planks_ao_2k.jpg" },
            new[] { "water_nor.jpg", "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/aerial_beach_01/aerial_beach_01_nor_gl_2k.jpg" },
    };

    static BattleClubsProjectSetup()
    {
        // Primeira abertura no Editor sem cena: gera uma unica vez por sessao.
        // DownloadMissingTextures so baixa o que falta, entao nao ha loop de
        // download a cada abertura.
        EditorApplication.delayCall += AutoGenerateIfSceneMissing;
    }

    [MenuItem("Battle Clubs/Generate Mobile Scene")]
    public static void GenerateFromMenu()
    {
        GenerateForCI();
    }

    // Chamado pelo workflow (buildMethod) e pelo menu acima.
    public static void GenerateForCI()
    {
        try
        {
            DownloadMissingTextures();
            ConfigureTextureImports();
        }
        catch (Exception e)
        {
            // Textura real e melhoria visual, nao requisito: sem ela o jogo
            // usa o fallback procedural. Nunca derrubar o build por isso.
            Debug.LogWarning("[BattleClubs] Texturas reais indisponiveis (" +
                e.Message + "); o jogo usara o fallback procedural.");
        }

        EnsureStandardShaderInBuild();
        EnsureGrassWindShaderInBuild();
        EnsureWaterShaderInBuild();
        CreateScene();
        Debug.Log("[BattleClubs] Cena pronta em " + ScenePath);
    }

    // Chamado pelo workflow completo (Unity CLI): gera a cena e compila o
    // APK Android em Unity/Build/Android/BATTLE-CLUBS.apk.
    public static void BuildAndroidForCI()
    {
        GenerateForCI();

        PlayerSettings.companyName = "BattleClubs";
        PlayerSettings.productName = "Ilha Final";
        PlayerSettings.SetApplicationIdentifier(
            BuildTargetGroup.Android, "com.battleclubs.ilhafinal");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(
            BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        string outputDir = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../Build/Android"));
        Directory.CreateDirectory(outputDir);
        string apkPath = Path.Combine(outputDir, "BATTLE-CLUBS.apk");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = apkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        UnityEditor.Build.Reporting.BuildReport report =
            BuildPipeline.BuildPlayer(options);
        UnityEditor.Build.Reporting.BuildSummary summary = report.summary;
        Debug.Log("[BattleClubs] Build Android: " + summary.result +
            " | APK: " + apkPath + " | tamanho: " + summary.totalSize);

        if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("[BattleClubs] Build Android falhou: " + summary.result);
            EditorApplication.Exit(1);
        }
    }

    // O jogo cria todos os materiais em runtime com Shader.Find("Standard").
    // Sem nenhum material asset referenciando esse shader, o Unity o remove
    // do build (shader stripping), Shader.Find retorna null no celular e o
    // Start quebra antes de criar camera/mundo: tela preta com HUD.
    // Registrar em Always Included Shaders forca a inclusao no APK.
    static void EnsureShadersIncluded()
    {
        string[] shaderNames =
        {
            "Standard",
            "Standard (Specular setup)",
            "Mobile/Diffuse",
            "Unlit/Texture",
            "Unlit/Color",
            "Sprites/Default",
            "UI/Default"
        };
        var graphicsSettings = AssetDatabase.LoadAllAssetsAtPath(
            "ProjectSettings/GraphicsSettings.asset");
        if (graphicsSettings == null || graphicsSettings.Length == 0)
        {
            Debug.LogWarning("[BattleClubs] GraphicsSettings nao encontrado; " +
                "shaders nao registrados.");
            return;
        }
        var serialized = new SerializedObject(graphicsSettings[0]);
        SerializedProperty included =
            serialized.FindProperty("m_AlwaysIncludedShaders");
        if (included == null)
        {
            Debug.LogWarning("[BattleClubs] m_AlwaysIncludedShaders nao " +
                "encontrado no GraphicsSettings.");
            return;
        }
        foreach (string name in shaderNames)
        {
            Shader shader = Shader.Find(name);
            if (shader == null) continue;
            bool already = false;
            for (int i = 0; i < included.arraySize; i++)
            {
                if (included.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                {
                    already = true;
                    break;
                }
            }
            if (already) continue;
            int index = included.arraySize;
            included.InsertArrayElementAtIndex(index);
            included.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            Debug.Log("[BattleClubs] Shader incluido no build: " + name);
        }
        serialized.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    // Material de referencia em Resources usando o Standard com as keywords
    // que o jogo liga em runtime: garante shader + variantes no APK.
    static void EnsureStandardShaderInBuild()
    {
        const string dir = "Assets/Resources";
        const string path = dir + "/StandardRef.mat";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        Shader shader = Shader.Find("Standard");
        if (shader == null) return;
        var mat = new Material(shader);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_EMISSION");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.EnableKeyword("_OCCLUSIONMAP");
        AssetDatabase.CreateAsset(mat, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleClubs] Material de referencia Standard criado.");
    }

    // Mesmo truque do StandardRef para o shader do gramado que balanca:
    // material em Resources referenciando BattleClubs/GrassWind garante o
    // shader no APK (sem isso o stripping remove e a grama nao balanca).
    static void EnsureGrassWindShaderInBuild()
    {
        const string dir = "Assets/Resources";
        const string path = dir + "/GrassWindRef.mat";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        Shader shader = Shader.Find("BattleClubs/GrassWind");
        if (shader == null)
        {
            Debug.LogWarning("[BattleClubs] Shader BattleClubs/GrassWind " +
                "nao encontrado (Resources/GrassWind.shader).");
            return;
        }
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && existing.shader == shader) return;
        if (existing != null) AssetDatabase.DeleteAsset(path);
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleClubs] Material de referencia GrassWind criado.");
    }

    // Mesmo truque do GrassWindRef para o shader da agua do mar.
    static void EnsureWaterShaderInBuild()
    {
        const string dir = "Assets/Resources";
        const string path = dir + "/WaterRef.mat";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        Shader shader = Shader.Find("BattleClubs/Water");
        if (shader == null)
        {
            Debug.LogWarning("[BattleClubs] Shader BattleClubs/Water " +
                "nao encontrado (Resources/Water.shader).");
            return;
        }
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && existing.shader == shader) return;
        if (existing != null) AssetDatabase.DeleteAsset(path);
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleClubs] Material de referencia Water criado.");
    }

    static void AutoGenerateIfSceneMissing()
    {
        if (Application.isBatchMode) return;
        if (autoGenerateAttempted) return;
        autoGenerateAttempted = true;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling) return;
        if (EditorSceneManager.GetActiveScene().isDirty) return;
        string fullScenePath = Path.Combine(Application.dataPath, "Scenes/BattleClubs.unity");
        if (File.Exists(fullScenePath)) return;
        Debug.Log("[BattleClubs] Cena nao encontrada; gerando a cena do jogo.");
        GenerateForCI();
    }

    static void CreateScene()
    {
        string scenesDir = Path.Combine(Application.dataPath, "Scenes");
        if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = new GameObject("BATTLE CLUBS GAME");
        root.AddComponent<BattleClubs.BattleClubsGame>();

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Nao foi possivel salvar " + ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void DownloadMissingTextures()
    {
        string dir = Path.Combine(Application.dataPath, "Resources/Textures");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        // Marcador de versao das texturas: sem ele, arquivos antigos (1K)
        // seriam mantidos pelo "so baixa o que falta" e a troca para 2K
        // nunca aconteceria num projeto ja gerado uma vez.
        string marker = Path.Combine(dir, "textures_2k.version");
        if (!File.Exists(marker))
        {
            foreach (string old in Directory.GetFiles(dir, "*.jpg"))
                File.Delete(old);
            File.WriteAllText(marker, "2k");
        }

        // Parede de bloco/tijolo pintada: plaster_* agora e o reboco limpo
        // painted_plaster_wall (base neutra para pintura colorida). Sem o
        // marcador, um projeto ja gerado manteria o white_plaster_02 antigo.
        string paintedMarker = Path.Combine(dir, "textures_painted.version");
        if (!File.Exists(paintedMarker))
        {
            foreach (string old in Directory.GetFiles(dir, "plaster_*.jpg"))
                File.Delete(old);
            File.WriteAllText(paintedMarker, "painted");
        }

        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }
        catch (Exception)
        {
            // Alguns runtimes ja negociam TLS moderno sozinhos; seguir mesmo assim.
        }

        // Grama do chao: Grass001 (ambientCG, CC0, 2K) no lugar do
        // leafy_grass bege. Se falhar, o loop abaixo baixa o leafy_grass
        // como fallback (entradas grass_* da tabela).
        DownloadGrass001(dir);

        // Areia da praia: Ground080 (ambientCG, CC0, 2K, escolhida pelo
        // usuario) no lugar do sand_01. Se falhar, o loop abaixo baixa o
        // sand_01 como fallback (entradas sand_* da tabela).
        DownloadGround080(dir);

        int downloaded = 0;
        int failed = 0;
        foreach (string[] entry in TextureFiles)
        {
            string fileName = entry[0];
            string url = entry[1];
            string dest = Path.Combine(dir, fileName);
            if (File.Exists(dest) && new FileInfo(dest).Length > 0) continue;

            string tmp = dest + ".tmp";
            try
            {
                using (TimeoutWebClient client = new TimeoutWebClient(DownloadTimeoutMs))
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "BattleClubs-UnitySetup/1.0";
                    client.DownloadFile(url, tmp);
                }
                if (!File.Exists(tmp) || new FileInfo(tmp).Length == 0)
                    throw new IOException("Download vazio: " + url);
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(tmp, dest);
                downloaded++;
            }
            catch (Exception e)
            {
                failed++;
                Debug.LogWarning("[BattleClubs] Falha ao baixar " + fileName +
                    " (" + e.Message + "); fallback procedural sera usado.");
                try { if (File.Exists(tmp)) File.Delete(tmp); }
                catch (Exception) { /* tmp orfao nao quebra nada */ }
            }
        }

        if (downloaded > 0 || failed > 0)
            Debug.Log("[BattleClubs] Texturas reais: " + downloaded +
                " baixadas, " + failed + " falhas (fallback procedural cobre).");
        AssetDatabase.Refresh();
    }

    static void DownloadGrass001(string dir)
    {
        DownloadAmbientCG(dir, "Grass001", "grass", "textures_grass001.version",
            "leafy_grass");
    }

    static void DownloadGround080(string dir)
    {
        DownloadAmbientCG(dir, "Ground080", "sand", "textures_ground080.version",
            "sand_01");
    }

    // Baixa o zip 2K de um material ambientCG (CC0) e extrai os 4 mapas
    // com os nomes locais <prefix>_*. Marcador proprio: sem ele, apaga os
    // <prefix>_* antigos e tenta de novo; o marcador so e gravado em caso
    // de sucesso, entao uma falha nao trava a troca para sempre e o loop
    // da tabela baixa o fallback.
    static void DownloadAmbientCG(string dir, string assetId, string prefix,
        string markerName, string fallbackName)
    {
        string marker = Path.Combine(dir, markerName);
        if (File.Exists(marker)) return;
        foreach (string old in Directory.GetFiles(dir, prefix + "_*.jpg"))
            File.Delete(old);

        string url = "https://ambientcg.com/get?file=" + assetId + "_2K-JPG.zip";
        var wanted = new Dictionary<string, string>
        {
            { assetId + "_2K-JPG_Color.jpg", prefix + "_diff.jpg" },
            { assetId + "_2K-JPG_NormalGL.jpg", prefix + "_nor.jpg" },
            { assetId + "_2K-JPG_AmbientOcclusion.jpg", prefix + "_ao.jpg" },
            { assetId + "_2K-JPG_Roughness.jpg", prefix + "_rough.jpg" },
        };
        string zipPath = Path.Combine(dir, assetId.ToLowerInvariant() + ".zip.tmp");
        try
        {
            using (TimeoutWebClient client = new TimeoutWebClient(180000))
            {
                client.Headers[HttpRequestHeader.UserAgent] = "BattleClubs-UnitySetup/1.0";
                client.DownloadFile(url, zipPath);
            }
            int extracted = ExtractZipEntries(zipPath, dir, wanted);
            if (extracted < wanted.Count)
                throw new IOException(assetId + " incompleto: " + extracted +
                    "/" + wanted.Count + " mapas.");
            File.WriteAllText(marker, assetId.ToLowerInvariant() + "-2k");
            Debug.Log("[BattleClubs] " + assetId + " 2K (ambientCG) instalada como " +
                prefix + "_*.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[BattleClubs] " + assetId + " indisponivel (" +
                e.Message + "); usando " + fallbackName + " de fallback.");
            foreach (string partial in Directory.GetFiles(dir, prefix + "_*.jpg"))
                File.Delete(partial);
        }
        finally
        {
            try { if (File.Exists(zipPath)) File.Delete(zipPath); }
            catch (Exception) { /* tmp orfao nao quebra nada */ }
        }
    }

    // Leitor de zip minimo (cabecalhos locais + DeflateStream): evita
    // depender de System.IO.Compression.FileSystem/ZipFile no Unity.
    static int ExtractZipEntries(string zipPath, string destDir,
        Dictionary<string, string> wanted)
    {
        int extracted = 0;
        using (FileStream fs = File.OpenRead(zipPath))
        using (var reader = new BinaryReader(fs))
        {
            while (fs.Position + 30 <= fs.Length)
            {
                uint signature = reader.ReadUInt32();
                if (signature != 0x04034b50) break; // fim dos arquivos locais
                reader.ReadUInt16(); // versao
                ushort flags = reader.ReadUInt16();
                ushort method = reader.ReadUInt16();
                reader.ReadUInt16(); // hora
                reader.ReadUInt16(); // data
                reader.ReadUInt32(); // crc
                uint compressedSize = reader.ReadUInt32();
                reader.ReadUInt32(); // tamanho original
                ushort nameLen = reader.ReadUInt16();
                ushort extraLen = reader.ReadUInt16();
                string name = System.Text.Encoding.UTF8.GetString(
                    reader.ReadBytes(nameLen));
                fs.Seek(extraLen, SeekOrigin.Current);
                long dataStart = fs.Position;
                string baseName = Path.GetFileName(name);
                string destName;
                if ((flags & 0x08) == 0 && compressedSize > 0 &&
                    wanted.TryGetValue(baseName, out destName))
                {
                    byte[] compressed = reader.ReadBytes((int)compressedSize);
                    string dest = Path.Combine(destDir, destName);
                    if (method == 0)
                    {
                        File.WriteAllBytes(dest, compressed);
                    }
                    else if (method == 8)
                    {
                        using (var input = new MemoryStream(compressed))
                        using (var deflate = new DeflateStream(input,
                                   CompressionMode.Decompress))
                        using (FileStream output = File.Create(dest))
                        {
                            deflate.CopyTo(output);
                        }
                    }
                    else
                    {
                        throw new IOException("Metodo zip nao suportado: " + method);
                    }
                    extracted++;
                }
                fs.Seek(dataStart + compressedSize, SeekOrigin.Begin);
            }
        }
        return extracted;
    }

    static void ConfigureTextureImports()
    {
        foreach (string[] entry in TextureFiles)
        {
            string fileName = entry[0];
            string assetPath = TexturesAssetDir + "/" + fileName;
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue; // nao baixada: fallback procedural

            bool isNormal = fileName.EndsWith("_nor.jpg", StringComparison.Ordinal);
            bool isDiffuse = fileName.EndsWith("_diff.jpg", StringComparison.Ordinal);
            TextureImporterType type = isNormal
                ? TextureImporterType.NormalMap
                : TextureImporterType.Default;

            bool changed = false;
            if (importer.textureType != type) { importer.textureType = type; changed = true; }
            // Diffuse em sRGB; normal/roughness/AO sao dados lineares.
            if (importer.sRGBTexture != isDiffuse) { importer.sRGBTexture = isDiffuse; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; changed = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; changed = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; changed = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; changed = true; }
            // So grama/areia ficam legiveis na CPU: o jogo amostra os pixels
            // delas para pintar o terreno (blend grama/areia por altura).
            bool wantReadable = fileName == "grass_diff.jpg" || fileName == "sand_diff.jpg";
            if (importer.isReadable != wantReadable) { importer.isReadable = wantReadable; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Compressed)
            {
                importer.textureCompression = TextureImporterCompression.Compressed;
                changed = true;
            }

            // Android: teto de 2048 para aproveitar as texturas 2K e
            // formato automatico da plataforma (compressao padrao mobile).
            TextureImporterPlatformSettings android =
                importer.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.maxTextureSize != 2048 ||
                android.format != TextureImporterFormat.Automatic)
            {
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.Automatic;
                importer.SetPlatformTextureSettings(android);
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    // WebClient com timeout (a classe base nao expoe Timeout).
    sealed class TimeoutWebClient : WebClient
    {
        readonly int timeoutMs;

        public TimeoutWebClient(int timeoutMs)
        {
            this.timeoutMs = timeoutMs;
        }

        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest request = base.GetWebRequest(address);
            if (request != null)
            {
                request.Timeout = timeoutMs;
                HttpWebRequest http = request as HttpWebRequest;
                if (http != null) http.ReadWriteTimeout = timeoutMs;
            }
            return request;
        }
    }
}
#endif
