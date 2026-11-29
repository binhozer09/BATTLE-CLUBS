using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using GLTFast;

namespace BattleClubs.Exploration
{
    public class MapExplorer : MonoBehaviour
    {
        [Header("Source models")]
        [SerializeField] private string mapFile = "medieval_castle_with_village.glb";
        [SerializeField] private string characterResource = "Survival_Character";

        [Header("Character")]
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float turnSpeed = 180f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float cameraDistance = 5.5f;
        [SerializeField] private float cameraHeight = 2.2f;

        private GameObject mapRoot;
        private GameObject player;
        private CharacterController controller;
        private Camera playerCamera;
        private float verticalVelocity;
        private float yaw;
        private float pitch = 12f;
        private Vector2 moveTouch;
        private Vector2 moveStart;
        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 lastLook;

        private async void Start()
        {
            Application.targetFrameRate = 60;
            await LoadMap();
            SpawnCharacter();
            SetupCamera();
        }

        private async Task LoadMap()
        {
            string source = Path.Combine(Application.streamingAssetsPath, mapFile);
            string localPath = Path.Combine(Application.persistentDataPath, mapFile);

#if UNITY_ANDROID && !UNITY_EDITOR
            using (var request = UnityWebRequest.Get(source))
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();
                if (request.result != UnityWebRequest.Result.Success)
                    throw new Exception("Falha ao abrir o mapa GLB: " + request.error);
                File.WriteAllBytes(localPath, request.downloadHandler.data);
            }
#else
            if (!File.Exists(source)) throw new FileNotFoundException("Mapa GLB não encontrado", source);
            localPath = source;
#endif
            var importer = new GltfImport();
            bool loaded = await importer.Load("file://" + localPath.Replace("\\", "/"));
            if (!loaded) throw new Exception("O GLB não pôde ser importado.");
            mapRoot = new GameObject("MEDIEVAL_CASTLE_WITH_VILLAGE");
            bool instantiated = await importer.InstantiateMainSceneAsync(mapRoot.transform);
            if (!instantiated) throw new Exception("Não foi possível montar a cena do GLB.");

            foreach (var filter in mapRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || mesh.vertexCount == 0) continue;
                var collider = filter.gameObject.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
            }
        }

        private void SpawnCharacter()
        {
            var prefab = Resources.Load<GameObject>(characterResource);
            if (prefab == null) throw new Exception("Survival_Character.fbx não foi encontrado em Resources.");
            Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            bool hasBounds = false;
            foreach (var renderer in mapRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }

            Vector3 spawn = hasBounds
                ? new Vector3(bounds.center.x, bounds.min.y + 0.15f, bounds.center.z)
                : new Vector3(0f, 2f, 0f);

            player = Instantiate(prefab, spawn, Quaternion.identity);
            player.name = "Survival_Character_Player";
            var renderers = player.GetComponentsInChildren<Renderer>(true);
            Bounds characterBounds = new Bounds(player.transform.position, Vector3.one);
            foreach (var r in renderers) characterBounds.Encapsulate(r.bounds);
            float scaleFactor = 1.75f / Mathf.Max(0.1f, characterBounds.size.y);
            player.transform.localScale *= scaleFactor;

            foreach (var c in player.GetComponentsInChildren<Collider>(true)) Destroy(c);
            controller = player.GetComponent<CharacterController>();
            if (controller == null) controller = player.AddComponent<CharacterController>();
            float inverseScale = 1f / Mathf.Max(0.01f, player.transform.lossyScale.y);
            controller.height = 1.75f * inverseScale;
            controller.radius = 0.32f * inverseScale;
            controller.center = new Vector3(0f, 0.88f * inverseScale, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 48f;

            var animator = player.GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            yaw = player.transform.eulerAngles.y;
        }

        private void SetupCamera()
        {
            playerCamera = Camera.main;
            if (playerCamera == null)
            {
                var cameraObject = new GameObject("ExplorationCamera");
                playerCamera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
            }
            playerCamera.fieldOfView = 65f;
            playerCamera.nearClipPlane = 0.05f;
            playerCamera.farClipPlane = 1500f;
            playerCamera.transform.position = player.transform.position + new Vector3(0f, cameraHeight, -cameraDistance);
            playerCamera.transform.LookAt(player.transform.position + Vector3.up * 1.2f);
        }

        private void Update()
        {
            if (player == null || controller == null) return;
            Vector2 move = ReadMovement();
            ReadLook();
            yaw += move.x * 0f;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 direction = player.transform.forward * move.y + player.transform.right * move.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize();

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = direction * moveSpeed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
            FollowCamera();
        }

        private Vector2 JoystickCenter => new Vector2(112f, 112f);
        private const float JoystickRadius = 88f;

        private Vector2 ReadMovement()
        {
            Vector2 value = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (value.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(value, 1f);

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && moveFinger == -1 &&
                    Vector2.Distance(t.position, JoystickCenter) <= JoystickRadius + 30f)
                {
                    moveFinger = t.fingerId;
                    moveStart = JoystickCenter;
                    moveTouch = Vector2.ClampMagnitude((t.position - moveStart) / JoystickRadius, 1f);
                }

                if (t.fingerId == moveFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        moveFinger = -1;
                        moveTouch = Vector2.zero;
                    }
                    else
                    {
                        moveTouch = Vector2.ClampMagnitude((t.position - moveStart) / JoystickRadius, 1f);
                    }
                }
            }
            return moveTouch;
        }

        private void OnGUI()
        {
            if (player == null) return;
            float scale = Mathf.Clamp(Screen.width / 900f, 0.8f, 1.35f);
            float radius = JoystickRadius * scale;
            Vector2 center = new Vector2(112f * scale, 112f * scale);
            Rect outer = new Rect(center.x - radius, Screen.height - center.y - radius,
                                  radius * 2f, radius * 2f);
            GUI.Box(outer, "MOVER");

            Vector2 knobOffset = moveTouch * (radius * 0.58f);
            Rect knob = new Rect(center.x - 27f * scale + knobOffset.x,
                                 Screen.height - center.y - 27f * scale - knobOffset.y,
                                 54f * scale, 54f * scale);
            GUI.Box(knob, "●");

            GUIStyle hint = new GUIStyle(GUI.skin.label);
            hint.alignment = TextAnchor.MiddleCenter;
            hint.fontSize = Mathf.RoundToInt(15f * scale);
            hint.normal.textColor = Color.white;
            GUI.Label(new Rect(Screen.width - 260f, Screen.height - 66f, 245f, 34f),
                      "ARRASTE AQUI PARA OLHAR", hint);
        }

        private void ReadLook()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.position.x >= Screen.width * 0.48f)
                {
                    if (t.phase == TouchPhase.Began) { lookFinger = t.fingerId; lastLook = t.position; }
                    if (t.fingerId == lookFinger)
                    {
                        if (t.phase == TouchPhase.Moved)
                        {
                            Vector2 delta = t.position - lastLook;
                            yaw += delta.x * 0.18f;
                            pitch = Mathf.Clamp(pitch - delta.y * 0.10f, -5f, 55f);
                            lastLook = t.position;
                        }
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                    }
                }
            }
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * turnSpeed * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 90f * Time.deltaTime, -5f, 55f);
            }
        }

        private void FollowCamera()
        {
            Vector3 focus = player.transform.position + Vector3.up * 1.25f;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, 0f, -cameraDistance);
            playerCamera.transform.position = focus + offset + Vector3.up * (cameraHeight - 1.5f);
            playerCamera.transform.rotation = rotation;
        }
    }
}