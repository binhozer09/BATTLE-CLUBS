// MedievalGameBuilder.cs
// Gera o cenário de exploração medieval usando somente modelos e texturas existentes no MedievalVillage.
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

public static class MedievalGameBuilder
{
    private const string ROOT = "Assets/MedievalVillage";
    private static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
    private static int missing;

    [MenuItem("Vilarejo/Jogo Completo/Gerar Mundo Medieval")]
    public static void BuildWorld()
    {
        Models.Clear(); Mats.Clear(); missing = 0;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.55f,.68f,.78f);
        RenderSettings.ambientEquatorColor = new Color(.48f,.48f,.40f);
        RenderSettings.ambientGroundColor = new Color(.22f,.25f,.19f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(.62f,.69f,.67f); RenderSettings.fogDensity = .0035f;

        GameObject world = new GameObject("MEDIEVAL_WORLD");
        SetupLighting(world);
        BuildGround(world);
        BuildRoads(world);
        BuildVillage(world);
        BuildTower(world, new Vector3(0, 0, 91f));
        BuildPreviewCamera(world);

        EditorSceneManager.MarkSceneDirty(scene);
        const string scenePath = "Assets/Scenes/BATTLE_CLUBS_Medieval_Exploration.unity";
        if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new Exception("Falha ao salvar " + scenePath);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        Debug.Log("[MEDIEVAL WORLD] Cena salva: " + scenePath + " | modelos ausentes: " + missing + " | casas: cottage GLB + 5 modulares | origem: GLB/FBX/OBJ");
        Selection.activeGameObject = world;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    public static void ExportScenePackage()
    {
        const string scenePath = "Assets/Scenes/BATTLE_CLUBS_Medieval_Exploration.unity";
        if (!File.Exists(scenePath)) throw new Exception("Cena ainda não existe: " + scenePath);
        string output = Path.GetFullPath("Build/MedievalVillage/BATTLE_CLUBS_Medieval_Exploration.unitypackage");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string[] assets =
        {
            scenePath,
            ROOT + "/OBJ",
            ROOT + "/Textures",
            ROOT + "/GeneratedMaterials",
            "Assets/Scripts/MedievalThirdPersonController.cs"
        };
        AssetDatabase.ExportPackage(assets, output,
            ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);
        if (!File.Exists(output) || new FileInfo(output).Length == 0)
            throw new Exception("Unity não gerou o pacote da cena.");
        Debug.Log("[MEDIEVAL WORLD] Pacote exportado: " + output);
    }

    private static void SetupLighting(GameObject root)
    {
        var sun = new GameObject("Sol_Medieval"); sun.transform.SetParent(root.transform);
        var light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.15f;
        light.color = new Color(1f,.88f,.72f); sun.transform.rotation = Quaternion.Euler(48f,-32f,0f);
    }

    private static void BuildGround(GameObject root)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Terreno_Grama"; ground.transform.SetParent(root.transform,false);
        ground.transform.position = new Vector3(0,-.12f,38f); ground.transform.localScale = new Vector3(12f,1f,15f);
        // Usa a textura de terreno que já existe no pacote, em vez da textura de parede.
        Apply(ground, "terrain");
        ground.GetComponent<Collider>().name = "Colisao_Terreno";
    }

    private static void BuildRoads(GameObject root)
    {
        // Caminho feito com módulos reais de piso do pacote, não com planos coloridos.
        var path = new GameObject("Rua_Central_Pedra_Irregular");
        path.transform.SetParent(root.transform, false);
        for (int i = 0; i < 37; i++)
        {
            float z = 12f + i * 2f;
            float x = Mathf.Sin(i * .22f) * 2.6f;
            Place("Floor_UnevenBrick", path, new Vector3(x - 1f, -.025f, z), Quaternion.identity, "stone", true);
            Place("Floor_UnevenBrick", path, new Vector3(x + 1f, -.025f, z), Quaternion.identity, "stone", true);
        }
        var square = new GameObject("Praca_Central_Pavimentada");
        square.transform.SetParent(root.transform, false);
        for (int x = -2; x <= 2; x++)
            for (int z = -2; z <= 2; z++)
                Place("Floor_UnevenBrick", square, new Vector3(x * 2f, -.02f, 27f + z * 2f),
                    Quaternion.identity, "stone", true);
        // Pequenos acessos laterais também usam módulos de piso originais.
        for (int i = 0; i < 10; i++)
        {
            Place("Floor_Brick", root, new Vector3(-13f, -.02f, 32f + i * 2f),
                Quaternion.identity, "brick", true);
            Place("Floor_Brick", root, new Vector3(13f, -.02f, 35f + i * 2f),
                Quaternion.identity, "brick", true);
        }
    }

    private static void Plane(GameObject parent,string name,Vector3 pos,Vector3 scale,string mat)
    {
        var p=GameObject.CreatePrimitive(PrimitiveType.Plane); p.name=name; p.transform.SetParent(parent.transform,false);
        p.transform.localPosition=pos; p.transform.localScale=scale; Apply(p,mat);
    }

    private static void BuildVillage(GameObject world)
    {
        // Casa principal de três andares; demais casas usam a mesma linguagem arquitetônica.
        // Composição baseada na referência: fachadas grandes enquadram a rua,
        // construções menores conduzem o olhar até a torre ao fundo.
        BuildImportedCottage(world, new Vector3(-13,0,34));
        BuildHouse(world,"Casa_02_Mercador_Esquerda_Fundo",new Vector3(-14,0,58),2,true,false);
        BuildHouse(world,"Casa_03_Artesao_Direita",new Vector3(13,0,37),3,true,true);
        BuildHouse(world,"Casa_04_Pedra_Centro_Fundo",new Vector3(-2,0,72),2,false,true);
        BuildHouse(world,"Casa_05_Madeira_Direita_Fundo",new Vector3(14,0,61),2,true,false);
        BuildHouse(world,"Casa_06_Pequena_Centro",new Vector3(2,0,82),2,false,false);
        BuildProps(world);
        BuildFences(world);
    }


    private static void BuildImportedCottage(GameObject world, Vector3 origin)
    {
        const string assetPath = ROOT + "/Imported/Casa-Medieval/thatched-storybook-cottage.glb";
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
            throw new Exception("A casa GLB não foi importada pelo glTFast: " + assetPath);

        var house = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (house == null) house = UnityEngine.Object.Instantiate(prefab);
        house.name = "Casa_01_Cottage_Palha_Modelo_Original";
        house.transform.SetParent(world.transform, false);

        Bounds bounds;
        if (!GetBounds(house, out bounds) || bounds.size.x <= 0.001f || bounds.size.z <= 0.001f)
            throw new Exception("O modelo GLB foi importado, mas não possui malhas visíveis.");

        float footprint = Mathf.Max(bounds.size.x, bounds.size.z);
        float scale = 8.5f / footprint;
        house.transform.localScale = Vector3.one * scale;
        if (!GetBounds(house, out bounds))
            throw new Exception("Não foi possível calcular as dimensões da casa importada.");

        house.transform.position += new Vector3(origin.x - bounds.center.x,
            origin.y - bounds.min.y, origin.z - bounds.center.z);
        AddModelColliders(house);
        Debug.Log("[MedievalWorld] Casa GLB original colocada: " + assetPath +
            " | escala aplicada: " + scale.ToString("F3"));
    }

    private static void BuildTower(GameObject world, Vector3 origin)
    {
        var tower = new GameObject("Torre_Medieval_de_Pedra");
        tower.transform.SetParent(world.transform, false);
        tower.transform.position = origin;
        const int sides = 12;
        const float radius = 3.65f;
        const float floorHeight = 3.12f;
        for (int level = 0; level < 2; level++)
        {
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2f / sides;
                Vector3 p = new Vector3(Mathf.Sin(angle) * radius,
                    level * floorHeight + 1.56f, Mathf.Cos(angle) * radius);
                Quaternion rotation = Quaternion.Euler(0f, side * 30f, 0f);
                string wall = (level == 0 && side == 0)
                    ? "Wall_UnevenBrick_Door_Round"
                    : (level == 1 && side % 3 == 0
                        ? "Wall_UnevenBrick_Window_Wide_Round"
                        : "Wall_UnevenBrick_Straight");
                Place(wall, tower, p, rotation, "stone", true);
            }
        }
        Place("Roof_Tower_RoundTiles", tower, new Vector3(0f, floorHeight * 2f + 1.2f, 0f),
            Quaternion.identity, "roof", true);
        Place("Stairs_Exterior_Straight", tower, new Vector3(0f, .45f, radius + 1.4f),
            Quaternion.identity, "stone", true);
    }

    private static void BuildPreviewCamera(GameObject world)
    {
        var cameraObject = new GameObject("Camera_Visao_Geral_da_Vila");
        cameraObject.transform.SetParent(world.transform, false);
        // Enquadramento frontal pela rua, com as casas grandes nas duas laterais.
        cameraObject.transform.position = new Vector3(0f, 13f, -18f);
        cameraObject.transform.LookAt(new Vector3(0f, 7f, 53f));
        var camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.fieldOfView = 52f;
        camera.farClipPlane = 260f;
        cameraObject.AddComponent<AudioListener>();
    }

    private static void BuildHouse(GameObject world,string name,Vector3 origin,int floors,bool balcony,bool stairs)
    {
        var house=new GameObject(name); house.transform.SetParent(world.transform,false); house.transform.position=origin;
        const float step=3.12f;
        for(int f=0;f<floors;f++)
        {
            float y=f*step; bool ground=f==0;
            string wall=ground?"Wall_UnevenBrick":"Wall_Plaster";
            string material=ground?"brick":"plaster";
            // Frente e fundo: módulos originais de 2m do pacote.
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*2f;
                string front=ground?(i==1?"Wall_UnevenBrick_Door_Flat":"Wall_UnevenBrick_Straight"):
                    (i==1?"Wall_Plaster_Window_Wide_Flat":"Wall_Plaster_Window_Thin_Round");
                Place(front,house,new Vector3(x,y+1.56f,2f),Quaternion.identity,material,ground);
                Place(wall+"_Straight",house,new Vector3(x,y+1.56f,-2f),Quaternion.Euler(0,180,0),material,true);
            }
            // Laterais com peças de parede reais, sem paredes improvisadas.
            for(int side=-1;side<=1;side+=2)
                for(int j=0;j<2;j++)
                    Place(wall+"_Straight",house,new Vector3(side*3f,y+1.56f,(j==0?-1f:1f)),
                        Quaternion.Euler(0,side<0?90:-90,0),material,true);

            // Piso modular real do pacote: 3 x 2 peças de 2m, com materiais do kit.
            string floorModel = ground ? "Floor_UnevenBrick" : "Floor_WoodDark";
            for(int fx=-1;fx<=1;fx++)
                for(int fz=-1;fz<=0;fz++)
                    Place(floorModel,house,new Vector3(fx*2f,y+.015f,fz*2f),
                        Quaternion.identity,ground?"stone":"wood",false);
            if(balcony && f==floors-2)
            {
                Place("Balcony_Simple_Straight",house,new Vector3(0,y+.42f,2.45f),Quaternion.identity,"wood",true);
                Place("Balcony_Simple_Corner",house,new Vector3(-2,y+.42f,2.45f),Quaternion.identity,"wood",false);
            }
            if(f>0)
            {
                Place("Prop_Vine1",house,new Vector3(-2.8f,y-.2f,2.0f),Quaternion.identity,"wood",false);
                if(f==floors-1) Place("Prop_Vine2",house,new Vector3(2.8f,y-.2f,2.0f),Quaternion.identity,"wood",false);
            }
        }
        Place(floors==3?"Roof_RoundTiles_6x8":"Roof_RoundTiles_6x6",house,
            new Vector3(0,floors*step+1.7f,0),Quaternion.identity,"roof",false);
        Place("Prop_Chimney",house,new Vector3(2.05f,floors*step+2.0f,-1.1f),Quaternion.identity,"stone",false);
        if(stairs) Place("Stairs_Exterior_Straight",house,new Vector3(0,.48f,3.35f),Quaternion.identity,"stone",true);
    }

    private static void BuildProps(GameObject world)
    {
        var props=new GameObject("Decoracao_Vila"); props.transform.SetParent(world.transform,false);
        Place("Prop_Wagon",props,new Vector3(-4f,0,19f),Quaternion.Euler(0,24,0),"wood",true);
        Place("Prop_Crate",props,new Vector3(-2.7f,.35f,19f),Quaternion.identity,"wood",false);
        Place("Prop_Crate",props,new Vector3(-2.7f,.95f,19f),Quaternion.Euler(0,12,0),"wood",false);
        Place("Prop_Wagon",props,new Vector3(10f,0,48f),Quaternion.Euler(0,-18,0),"wood",false);
        Place("Prop_Vine4",props,new Vector3(-13f,1.6f,34f),Quaternion.identity,"wood",false);
        Place("Prop_Vine5",props,new Vector3(13f,1.6f,37f),Quaternion.identity,"wood",false);
    }

    private static void BuildFences(GameObject world)
    {
        var fence=new GameObject("Cercas_Madeira"); fence.transform.SetParent(world.transform,false);
        for(int i=0;i<8;i++)
        {
            float z=27+i*1.8f;
            Place("Prop_WoodenFence_Single",fence,new Vector3(-6.5f,0,z),Quaternion.identity,"wood",false);
            Place("Prop_WoodenFence_Single",fence,new Vector3(6.5f,0,z),Quaternion.Euler(0,180,0),"wood",false);
        }
    }

    private static void BuildPlayer(GameObject world)
    {
        var player=new GameObject("Jogador_Explorador"); player.transform.SetParent(world.transform,false);
        player.transform.position=new Vector3(0,1f,8f);
        var cc=player.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.34f; cc.center=new Vector3(0,.9f,0);
        var visual=GameObject.CreatePrimitive(PrimitiveType.Capsule); visual.name="Visual_Provisorio_Explorador";
        visual.transform.SetParent(player.transform,false); visual.transform.localPosition=new Vector3(0,0,0);
        UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
        var camRoot=new GameObject("CameraPivot"); camRoot.transform.SetParent(player.transform,false); camRoot.transform.localPosition=new Vector3(0,1.5f,0);
        var camObj=new GameObject("Main Camera"); camObj.tag="MainCamera"; camObj.transform.SetParent(camRoot.transform,false);
        camObj.transform.localPosition=new Vector3(0,.5f,-5.5f); camObj.transform.localRotation=Quaternion.identity;
        camObj.AddComponent<Camera>(); camObj.AddComponent<AudioListener>();
    }

    private static GameObject Place(string name,GameObject parent,Vector3 localPos,Quaternion localRot,string material,bool collider)
    {
        var prefab=FindModel(name);
        if(prefab==null){missing++;Debug.LogWarning("[MedievalWorld] Modelo não encontrado: "+name);return null;}
        var instance=PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if(instance==null) instance=UnityEngine.Object.Instantiate(prefab);
        instance.name=name; instance.transform.SetParent(parent.transform,false); instance.transform.localRotation=localRot;
        Vector3 target=parent.transform.TransformPoint(localPos);
        Bounds b; if(GetBounds(instance,out b)) instance.transform.position+=target-b.center;
        else instance.transform.localPosition=localPos;
        // Preserva os materiais importados nos FBX; não substitui a aparência original
        // por um único material aplicado sobre a casa inteira.
        if(collider) AddModelColliders(instance);
        return instance;
    }

    private static GameObject FindModel(string name)
    {
        if(Models.TryGetValue(name,out var cached)) return cached;
        // O repositório contém os modelos OBJ; a pasta FBX pode estar vazia.
        // Unity importa OBJ nativamente como Model, portanto pesquisamos ambos os diretórios.
        string[] modelFolders = { ROOT + "/FBX", ROOT + "/OBJ" };
        foreach(string folder in modelFolders)
        {
            if(!AssetDatabase.IsValidFolder(folder)) continue;
            string[] ids=AssetDatabase.FindAssets(name+" t:Model",new[]{folder});
            foreach(string id in ids)
            {
                string path=AssetDatabase.GUIDToAssetPath(id);
                if(Path.GetFileNameWithoutExtension(path).Equals(name,StringComparison.OrdinalIgnoreCase))
                {
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if(model!=null)
                    {
                        Models[name]=model;
                        Debug.Log("[MedievalWorld] Modelo carregado: "+path);
                        return model;
                    }
                }
            }
        }
        Models[name]=null;
        Debug.LogWarning("[MedievalWorld] Modelo não encontrado em FBX/OBJ: "+name);
        return null;
    }

    private static bool GetBounds(GameObject go,out Bounds b)
    {
        var rs=go.GetComponentsInChildren<Renderer>(true);
        if(rs.Length==0){b=new Bounds(go.transform.position,Vector3.zero);return false;}
        b=rs[0].bounds; for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds); return true;
    }

    private static void AddModelColliders(GameObject go)
    {
        foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if(mf.sharedMesh==null || mf.GetComponent<Collider>()!=null) continue;
            var mc=mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh=mf.sharedMesh;
        }
    }

    private static void Apply(GameObject go,string key)
    {
        Material m=GetMaterial(key); if(m==null)return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial=m;
    }

    private static Material GetMaterial(string key)
    {
        if(Mats.TryGetValue(key,out var cached))return cached;
        string baseName=key switch {
            "roof"=>"T_RoundTiles_BaseColor","wood"=>"T_WoodTrim_BaseColor",
            "plaster"=>"T_Plaster_BaseColor","stone"=>"T_RockTrim_BaseColor",
            "terrain"=>"T_Noise_Terrain",
            _=>"T_UnevenBrick_BaseColor"};
        string basePath=FindTexturePath(baseName), normalPath=FindTexturePath(baseName.Replace("BaseColor","Normal"));
        if(string.IsNullOrEmpty(basePath)){Debug.LogWarning("[MedievalWorld] Textura ausente: "+baseName);return null;}
        Texture2D tex=AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
        Texture2D normal=string.IsNullOrEmpty(normalPath)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        string folder=ROOT+"/GeneratedMaterials";
        if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder(ROOT,"GeneratedMaterials");
        string matPath=folder+"/MV_"+key+".mat";
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader shader=Shader.Find("Universal Render Pipeline/Lit"); if(shader==null)shader=Shader.Find("Standard");
        if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}
        mat.shader=shader;
        if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
        if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",tex);
        if(normal!=null && mat.HasProperty("_BumpMap")){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
        mat.mainTexture=tex; mat.SetFloat("_Glossiness",.12f);
        EditorUtility.SetDirty(mat); Mats[key]=mat; return mat;
    }

    private static string FindTexturePath(string name)
    {
        string[] ids=AssetDatabase.FindAssets(name+" t:Texture2D",new[]{ROOT});
        foreach(string id in ids){string p=AssetDatabase.GUIDToAssetPath(id);if(Path.GetFileNameWithoutExtension(p).Equals(name,StringComparison.OrdinalIgnoreCase))return p;}
        return null;
    }
}
#endif
