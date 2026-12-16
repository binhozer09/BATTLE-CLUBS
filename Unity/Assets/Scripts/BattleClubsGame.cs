using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace BattleClubs {
public class BattleClubsGame : MonoBehaviour {
    public static BattleClubsGame I;
    public int blueScore, redScore, playerHP=200, ammo=30, reserve=120, weapon;
    public float matchSeconds=299f;
    public Transform player, view;
    public readonly List<EnemyAI> enemies=new List<EnemyAI>();
    CharacterController controller;
    float yaw, pitch, shotCooldown, reloadTime, vertical, lookX, lookY;
    bool aiming, firing;
    GUIStyle hud, small, button;
    Texture2D white;
    Vector2 joy;
    int joyFinger=-1, lookFinger=-1;
    Vector2 joyStart, lookStart;
    float lastTouchTime;
    readonly string[] weaponNames={"MP5 • Submetralhadora","DESERT • Pistola Pesada","PUNHO • Corpo a Corpo"};
    readonly int[] damage={35,55,70}, rates={110,260,380};
    float nextShot;
    void Awake(){ I=this; Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.Never; }
    void Start(){ BuildWorld(); BuildPlayer(); for(int i=0;i<6;i++) SpawnEnemy(); }
    void BuildWorld(){
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.62f,.77f,.91f); RenderSettings.fogMode=FogMode.Exponential; RenderSettings.fogDensity=.0055f;
        RenderSettings.ambientLight=new Color(.68f,.76f,.86f);
        var sun=new GameObject("Sun").AddComponent<Light>(); sun.type=LightType.Directional; sun.intensity=1.6f; sun.color=new Color(1f,.94f,.82f); sun.transform.rotation=Quaternion.Euler(48,-35,0); sun.shadows=LightShadows.Soft;
        var ground=Cube("Asphalt",Vector3.zero,new Vector3(260,.2f,260),new Color(.19f,.20f,.22f)); ground.GetComponent<Renderer>().material.SetFloat("_Glossiness",.12f);
        Random.InitState(44);
        Color[] palette={new Color(.55f,.57f,.59f),new Color(.12f,.42f,.72f),new Color(.91f,.63f,.12f),new Color(.72f,.23f,.12f),new Color(.78f,.80f,.82f)};
        for(int i=0;i<42;i++){float w=Random.Range(5f,10f),h=Random.Range(3.8f,11.3f),d=Random.Range(5f,10f),x=Random.Range(-72f,72f),z=Random.Range(-72f,72f); if(Mathf.Abs(x)<11)x+=x<0?-15:15;
            Cube("Casa/Favela",new Vector3(x,h/2,z),new Vector3(w,h,d),palette[Random.Range(0,palette.Length)]);
            Cube("Laje",new Vector3(x,h+.15f,z),new Vector3(w+.4f,.3f,d+.4f),new Color(.38f,.40f,.42f));
        }
        var wall=Cube("Muro BATTLE CLUBS",new Vector3(-9.5f,2.1f,-8),new Vector3(.6f,4.2f,12),new Color(.38f,.40f,.43f));
        var text= new GameObject("Grafite"); text.transform.position=new Vector3(-9.16f,2.2f,-8); text.transform.rotation=Quaternion.Euler(0,90,0);
        var tm=text.AddComponent<TextMesh>(); tm.text="♛ BATTLE CLUBS\nFAVELA VENCE"; tm.fontSize=64; tm.characterSize=.12f; tm.color=new Color(1f,.78f,.1f); tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
        Cube("Caçamba",new Vector3(-7.8f,.75f,-4),new Vector3(2.4f,1.5f,1.6f),new Color(.12f,.34f,.20f));
        for(int z=-60;z<=60;z+=30){var p=GameObject.CreatePrimitive(PrimitiveType.Cylinder);p.name="Poste";p.transform.position=new Vector3(-7.5f,4.25f,z);p.transform.localScale=new Vector3(.22f,4.25f,.22f);p.GetComponent<Renderer>().material.color=Color.gray;}
        var sky=Camera.main; if(sky!=null) sky.backgroundColor=new Color(.30f,.57f,.82f);
    }
    GameObject Cube(string n,Vector3 p,Vector3 s,Color c){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().material=new Material(Shader.Find("Standard"));g.GetComponent<Renderer>().material.color=c;return g;}
    void BuildPlayer(){
        var g=new GameObject("PLAYER"); g.transform.position=new Vector3(0,1,0); player=g.transform; controller=g.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.38f; controller.center=Vector3.zero;
        var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="PlayerVisual";body.transform.SetParent(player);body.transform.localPosition=Vector3.zero;body.transform.localScale=new Vector3(.76f,.9f,.76f);body.GetComponent<Renderer>().material.color=new Color(.12f,.35f,.75f);Destroy(body.GetComponent<Collider>());
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.fieldOfView=65;cam.transform.SetParent(player);cam.transform.localPosition=new Vector3(0,.62f,0);view=cam.transform;
        var audio=cam.gameObject.AddComponent<AudioListener>();
    }
    void SpawnEnemy(){var g=GameObject.CreatePrimitive(PrimitiveType.Capsule);g.name="Inimigo";g.transform.position=new Vector3(Random.Range(-48,48),1,Random.Range(-65,-25));g.GetComponent<Renderer>().material.color=new Color(.75f,.12f,.14f);var ai=g.AddComponent<EnemyAI>();enemies.Add(ai);}
    void Update(){
        if(playerHP<=0)return;
        matchSeconds=Mathf.Max(0,matchSeconds-Time.deltaTime);
        ReadTouch(); MovePlayer(); AimCamera(); HandleCombat();
        for(int i=enemies.Count-1;i>=0;i--) if(enemies[i]==null) enemies.RemoveAt(i);
    }
    void ReadTouch(){
        joy=Vector2.zero;
        foreach(Touch t in Input.touches){
            Vector2 pos=t.position;
            if(t.phase==TouchPhase.Began){if(pos.x<Screen.width*.42f && joyFinger==-1){joyFinger=t.fingerId;joyStart=pos;}else if(pos.x>=Screen.width*.42f && lookFinger==-1){lookFinger=t.fingerId;lookStart=pos;}}
            if(t.fingerId==joyFinger){if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)joyFinger=-1;else joy=Vector2.ClampMagnitude((pos-joyStart)/85f,1);}
            if(t.fingerId==lookFinger){if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)lookFinger=-1;else{Vector2 d=pos-lookStart;lookX=d.x*.12f;lookY=d.y*.10f;lookStart=pos;}}
        }
    }
    void MovePlayer(){
        float x=Input.GetAxisRaw("Horizontal"),z=Input.GetAxisRaw("Vertical");
        if(joy.sqrMagnitude>.001f){x=joy.x;z=joy.y;}
        Vector3 move=player.right*x+player.forward*z;
        if(controller.isGrounded)vertical=-1f;else vertical-=20f*Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.Space))vertical=7f;
        controller.Move((move*5.5f+Vector3.up*vertical)*Time.deltaTime);
    }
    void AimCamera(){
        float mx=Input.GetAxis("Mouse X")*2.2f+lookX, my=Input.GetAxis("Mouse Y")*2.2f+lookY;
        if(Input.GetMouseButton(1))aiming=true; else if(!Input.touchSupported)aiming=false;
        yaw+=mx;pitch=Mathf.Clamp(pitch-my,-65,65);player.rotation=Quaternion.Euler(0,yaw,0);view.localRotation=Quaternion.Euler(pitch,0,0);lookX=lookY=0;
    }
    void HandleCombat(){
        if(Input.GetKeyDown(KeyCode.Alpha1))weapon=0;if(Input.GetKeyDown(KeyCode.Alpha2))weapon=1;if(Input.GetKeyDown(KeyCode.Alpha3))weapon=2;
        if(Input.GetKeyDown(KeyCode.R))Reload();
        bool shoot=Input.GetMouseButton(0)||Input.GetKey(KeyCode.F)||firing;
        if(shoot&&Time.time>=nextShot){Fire();nextShot=Time.time+(rates[weapon]/1000f);}
        if(reloadTime>0){reloadTime-=Time.deltaTime;if(reloadTime<=0){int n=Mathf.Min(30-ammo,reserve);ammo+=n;reserve-=n;}}
    }
    public void Fire(){
        if(weapon!=2&&ammo<=0){Reload();return;} if(weapon!=2)ammo--;
        var ray=new Ray(view.position,view.forward); if(Physics.Raycast(ray,out RaycastHit hit,100f)){
            var enemy=hit.collider.GetComponent<EnemyAI>();if(enemy==null)enemy=hit.collider.GetComponentInParent<EnemyAI>();
            if(enemy!=null){enemy.TakeDamage(damage[weapon]);if(enemy.Dead){blueScore++;SpawnEnemy();}}
        }
    }
    public void Reload(){if(weapon!=2&&ammo<30&&reserve>0&&reloadTime<=0)reloadTime=1.4f;}
    public void Jump(){if(controller!=null&&controller.isGrounded)vertical=7f;}
    public void SetWeapon(int n){weapon=Mathf.Clamp(n,0,2);}
    void OnGUI(){
        if(hud==null){hud=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,normal={textColor=Color.white},alignment=TextAnchor.MiddleCenter};small=new GUIStyle(hud){fontSize=12};button=new GUIStyle(GUI.skin.button){fontSize=13,fontStyle=FontStyle.Bold};}
        GUI.Box(new Rect(Screen.width/2-100,8,200,48),"");GUI.Label(new Rect(Screen.width/2-95,8,58,40),blueScore.ToString(),hud);GUI.Label(new Rect(Screen.width/2-38,8,76,40),TimeText(),small);GUI.Label(new Rect(Screen.width/2+35,8,58,40),redScore.ToString(),hud);
        GUI.Label(new Rect(12,12,125,24),"MINIMAPA",small);GUI.Box(new Rect(10,35,115,115),"");GUI.Label(new Rect(15,43,105,95),"       •\n  •       •\n     ▲\n •       •",small);
        GUI.Label(new Rect(Screen.width-220,12,210,28),weapon==0?"30/120":weapon==1?"12/60":"∞",hud);GUI.Label(new Rect(Screen.width-220,40,210,24),weaponNames[weapon],small);
        GUI.Label(new Rect(Screen.width/2-100,Screen.height-48,200,25),"HP "+playerHP+"/200",small);GUI.Box(new Rect(Screen.width/2-100,Screen.height-22,200,9),"");GUI.Box(new Rect(Screen.width/2-99,Screen.height-21,198f*playerHP/200f,7),"");
        if(GUI.Button(new Rect(Screen.width-105,Screen.height-115,88,88),"ATIRAR",button))Fire();
        if(GUI.Button(new Rect(Screen.width-170,Screen.height-185,55,55),"PULAR",button))Jump();
        if(GUI.Button(new Rect(Screen.width-235,Screen.height-115,55,55),"RECAR.",button))Reload();
        if(GUI.Button(new Rect(Screen.width-170,Screen.height-120,55,55),"MIRA",button))aiming=!aiming;
        if(GUI.Button(new Rect(Screen.width-250,70,70,34),"MP5",button))SetWeapon(0);
        if(GUI.Button(new Rect(Screen.width-175,70,70,34),"DESERT",button))SetWeapon(1);
        if(GUI.Button(new Rect(Screen.width-100,70,85,34),"PUNHO",button))SetWeapon(2);
        GUI.Label(new Rect(Screen.width/2-13,Screen.height*.46f-18,26,36),"+",hud);
        if(matchSeconds<=0||blueScore>=40||redScore>=40)GUI.Box(new Rect(Screen.width/2-140,Screen.height/2-45,280,90),"FIM DE PARTIDA\nAZUL "+blueScore+"  •  VERMELHO "+redScore);
    }
    string TimeText(){int s=Mathf.CeilToInt(matchSeconds);return (s/60).ToString("00")+":"+(s%60).ToString("00")+"\nMETA 40";}
    public void DamagePlayer(int amount){playerHP=Mathf.Max(0,playerHP-amount);}
}
public class EnemyAI : MonoBehaviour {
    int hp=100; float attack=0; Transform target;
    public bool Dead=>hp<=0;
    void Start(){if(BattleClubsGame.I!=null)target=BattleClubsGame.I.player;}
    void Update(){if(target==null||Dead)return;float d=Vector3.Distance(transform.position,target.position);if(d>2.4f){Vector3 dir=(target.position-transform.position).normalized;dir.y=0;transform.rotation=Quaternion.LookRotation(dir);transform.position+=dir*2.1f*Time.deltaTime;}else{attack-=Time.deltaTime;if(attack<=0){BattleClubsGame.I.DamagePlayer(8);attack=1.1f;}}}
    public void TakeDamage(int amount){hp-=amount;if(hp<=0)Destroy(gameObject);}
}
}
