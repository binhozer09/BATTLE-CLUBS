using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ILHA FINAL - combate, jogador, bots e HUD (classe parcial de BattleClubsGame;
// ver BattleClubsGame.cs para a declaracao principal e os tipos).
namespace BattleClubs
{
    public partial class BattleClubsGame
    {
        // Distancia ate o primeiro obstaculo no segmento, ou -1 se livre.
        float ObstacleHitDistance(Vector3 origin, Vector3 dir, float maxDist)
        {
            float best = -1f;
            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle o = obstacles[i];
                float tmin = 0f, tmax = maxDist;
                bool ok = true;
                // Slab test nos 3 eixos
                if (Mathf.Abs(dir.x) < 0.0001f)
                {
                    if (origin.x < o.Min.x || origin.x > o.Max.x) ok = false;
                }
                else
                {
                    float t1 = (o.Min.x - origin.x) / dir.x;
                    float t2 = (o.Max.x - origin.x) / dir.x;
                    if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                    tmin = Mathf.Max(tmin, t1);
                    tmax = Mathf.Min(tmax, t2);
                    if (tmin > tmax) ok = false;
                }
                if (ok)
                {
                    if (Mathf.Abs(dir.y) < 0.0001f)
                    {
                        if (origin.y < o.Min.y || origin.y > o.Max.y) ok = false;
                    }
                    else
                    {
                        float t1 = (o.Min.y - origin.y) / dir.y;
                        float t2 = (o.Max.y - origin.y) / dir.y;
                        if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                        tmin = Mathf.Max(tmin, t1);
                        tmax = Mathf.Min(tmax, t2);
                        if (tmin > tmax) ok = false;
                    }
                }
                if (ok)
                {
                    if (Mathf.Abs(dir.z) < 0.0001f)
                    {
                        if (origin.z < o.Min.z || origin.z > o.Max.z) ok = false;
                    }
                    else
                    {
                        float t1 = (o.Min.z - origin.z) / dir.z;
                        float t2 = (o.Max.z - origin.z) / dir.z;
                        if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
                        tmin = Mathf.Max(tmin, t1);
                        tmax = Mathf.Min(tmax, t2);
                        if (tmin > tmax) ok = false;
                    }
                }
                if (ok && tmin > 0.4f && (best < 0f || tmin < best))
                    best = tmin;
            }
            return best;
        }

        bool HasLineOfSight(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 0.01f) return true;
            return ObstacleHitDistance(a, delta / dist, dist - 0.6f) < 0f;
        }

        // =====================================================================
        // COMBATE
        // =====================================================================
        void SpawnTracer(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float len = delta.magnitude;
            if (len < 0.2f) return;
            GameObject go = Part(fxRoot, "cylinder", materials["tracer"],
                (from + to) * 0.5f, new Vector3(0.035f, len, 0.035f),
                Vector3.zero, false);
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta / len);
            tracers.Add(new Tracer { Root = go, Life = 0.07f });
            GameObject flash = Part(fxRoot, "sphereLow", materials["muzzle"], from,
                new Vector3(0.30f, 0.30f, 0.30f), Vector3.zero, false);
            tracers.Add(new Tracer { Root = flash, Life = 0.05f });
        }

        void SpawnImpact(Vector3 pos, bool flesh)
        {
            GameObject go = Part(fxRoot, "sphereLow",
                flesh ? materials["redCross"] : materials["white"], pos,
                new Vector3(0.22f, 0.22f, 0.22f), Vector3.zero, false);
            tracers.Add(new Tracer { Root = go, Life = 0.16f });
        }

        void UpdateTracers(float dt)
        {
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                tracers[i].Life -= dt;
                if (tracers[i].Life <= 0f)
                {
                    Destroy(tracers[i].Root);
                    tracers.RemoveAt(i);
                }
            }
        }

        // Um disparo (com pellets). shooterBot == null significa jogador.
        void FireWeapon(Vector3 muzzle, Vector3 aimPoint, WeaponDef weapon, Bot shooterBot)
        {
            Vector3 baseDir = (aimPoint - muzzle);
            float aimDist = baseDir.magnitude;
            if (aimDist < 0.01f) return;
            baseDir /= aimDist;

            for (int p = 0; p < weapon.Pellets; p++)
            {
                Vector3 dir = baseDir + new Vector3(
                    Rand(-weapon.Spread, weapon.Spread),
                    Rand(-weapon.Spread, weapon.Spread) * 0.7f,
                    Rand(-weapon.Spread, weapon.Spread));
                dir.Normalize();
                float range = weapon.Range;
                float obstacleDist = ObstacleHitDistance(muzzle, dir, range);
                float limit = obstacleDist > 0f ? obstacleDist : range;

                Bot hitBot = null;
                bool hitPlayer = false;
                float bestT = limit;
                bool headshot = false;

                // Testa bots
                for (int i = 0; i < bots.Count; i++)
                {
                    Bot b = bots[i];
                    if (!b.Alive || b == shooterBot) continue;
                    float t;
                    bool head;
                    if (RayHitsCharacter(muzzle, dir, b.Position, bestT, out t, out head))
                    {
                        bestT = t;
                        hitBot = b;
                        hitPlayer = false;
                        headshot = head;
                    }
                }
                // Testa jogador (so bots atiram nele)
                if (shooterBot != null && state == GameState.Playing)
                {
                    float t;
                    bool head;
                    if (RayHitsCharacter(muzzle, dir, playerPos, bestT, out t, out head))
                    {
                        bestT = t;
                        hitBot = null;
                        hitPlayer = true;
                        headshot = head;
                    }
                }

                Vector3 end = muzzle + dir * bestT;
                SpawnTracer(muzzle, end);
                float falloff = Mathf.Clamp01(1.15f - bestT / (weapon.Range * 1.6f));
                float dmg = weapon.Damage * falloff * (headshot ? 1.7f : 1f);
                if (hitBot != null)
                {
                    SpawnImpact(end, true);
                    if (shooterBot == null) hitmarkerTimer = 0.18f;
                    DamageBot(hitBot, dmg, shooterBot == null, shooterBot);
                }
                else if (hitPlayer)
                {
                    SpawnImpact(end, true);
                    DamagePlayer(dmg * 0.62f, shooterBot.Name); // bots um pouco mais fracos
                }
                else if (obstacleDist > 0f)
                {
                    SpawnImpact(end, false);
                }
            }
        }

        bool RayHitsCharacter(Vector3 origin, Vector3 dir, Vector3 feetPos,
            float maxDist, out float hitT, out bool headshot)
        {
            hitT = 0f;
            headshot = false;
            Vector3 center = feetPos + new Vector3(0f, 1.05f, 0f);
            Vector3 toCenter = center - origin;
            float t = Vector3.Dot(toCenter, dir);
            if (t < 0.5f || t > maxDist) return false;
            Vector3 closest = origin + dir * t;
            float distSq = (closest - center).sqrMagnitude;
            // Capsula aproximada: raio 0.48, altura de 0.25 a 1.95
            float dy = Mathf.Clamp(closest.y, feetPos.y + 0.25f, feetPos.y + 1.80f);
            Vector3 capsulePoint = new Vector3(feetPos.x, dy, feetPos.z);
            float capsuleDistSq = (closest - capsulePoint).sqrMagnitude;
            if (capsuleDistSq > 0.48f * 0.48f && distSq > 0.55f * 0.55f) return false;
            hitT = t;
            headshot = closest.y > feetPos.y + 1.55f;
            return true;
        }

        void DamagePlayer(float amount, string attacker)
        {
            if (state != GameState.Playing) return;
            if (spawnProtection > 0f && attacker != "a zona segura") return;
            float absorbed = Mathf.Min(playerArmor, amount * 0.55f);
            playerArmor -= absorbed;
            playerHealth -= (amount - absorbed);
            damageFlash = Mathf.Min(0.65f, damageFlash + 0.35f);
            if (playerHealth <= 0f)
            {
                playerHealth = 0f;
                placement = AliveCount();
                SetState(GameState.Defeat);
                killFeed = attacker + " abateu voce";
                killFeedTimer = 5f;
            }
        }

        void DamageBot(Bot bot, float amount, bool byPlayer, Bot attackerBot)
        {
            if (!bot.Alive) return;
            float absorbed = Mathf.Min(bot.Armor, amount * 0.55f);
            bot.Armor -= absorbed;
            bot.Health -= (amount - absorbed);
            if (bot.Health > 0f) return;
            bot.Health = 0f;
            bot.Alive = false;
            bot.Rig.DeathT = 0f;
            string killer = byPlayer ? "Voce" : (attackerBot != null ? attackerBot.Name : "a zona");
            killFeed = killer + " abateu " + bot.Name;
            killFeedTimer = 4f;
            if (byPlayer)
            {
                kills++;
                ShowMessage("Voce abateu " + bot.Name + "!", 2.2f);
            }
            // Dropa kit/municao as vezes
            float roll = Rand(0f, 1f);
            if (byPlayer && roll < 0.18f && coverWalls < 5)
            {
                coverWalls++;
                ShowMessage("+1 parede de cobertura", 1.8f);
            }
            if (roll < 0.35f) SpawnLootAt(LootKind.Medkit, bot.Position);
            else if (roll < 0.65f) SpawnLootAt(LootKind.Ammo, bot.Position);
            CheckVictory();
        }

        int AliveCount()
        {
            int count = state == GameState.Defeat ? 0 : 1;
            for (int i = 0; i < bots.Count; i++)
                if (bots[i].Alive) count++;
            return count;
        }

        void CheckVictory()
        {
            if (state != GameState.Playing) return;
            for (int i = 0; i < bots.Count; i++)
                if (bots[i].Alive) return;
            placement = 1;
            SetState(GameState.Victory);
        }

        void ShowMessage(string text, float duration)
        {
            message = text;
            messageTimer = duration;
        }

        // =====================================================================
        // LOOP PRINCIPAL
        // =====================================================================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (messageTimer > 0f) messageTimer -= dt;
            if (killFeedTimer > 0f) killFeedTimer -= dt;
            if (damageFlash > 0f) damageFlash = Mathf.Max(0f, damageFlash - dt * 1.4f);
            if (hitmarkerTimer > 0f) hitmarkerTimer -= dt;
            if (spawnProtection > 0f && state == GameState.Playing) spawnProtection -= dt;

            // Agua se movendo
            if (waterMaterial != null)
            {
                Vector2 offset = new Vector2(Time.time * 0.008f, Time.time * 0.005f);
                waterMaterial.SetTextureOffset("_MainTex", offset);
                waterMaterial.SetTextureOffset("_BumpMap", -offset * 1.4f);
            }

            UpdateLootVisuals(dt);
            UpdateTracers(dt);
            UpdateFootprints(dt);
            UpdateDrop(dt);

            if (state == GameState.Menu)
            {
                menuOrbit += dt * 4.5f;
                playerRig.Animate(0f, dt, false);
                for (int i = 0; i < bots.Count; i++)
                    if (bots[i].Alive) bots[i].Rig.Animate(0f, dt, false);
                UpdateMenuCamera();
                return;
            }

            if (state == GameState.Victory || state == GameState.Defeat)
            {
                if (state == GameState.Defeat) playerRig.AnimateDeath(dt);
                else playerRig.Animate(0f, dt, false);
                for (int i = 0; i < bots.Count; i++)
                {
                    if (bots[i].Alive) bots[i].Rig.Animate(0f, dt, false);
                    else bots[i].Rig.AnimateDeath(dt);
                }
                menuOrbit += dt * 7f;
                UpdateEndCamera();
                return;
            }

            // Jogando
            UpdateInput(dt);
            UpdatePlayer(dt);
            UpdateBots(dt);
            UpdateZone(dt);
            UpdateLootPickup();
            UpdateCamera(dt);
        }

        void UpdateMenuCamera()
        {
            float ang = (playerYaw + 180f + Mathf.Sin(menuOrbit * Mathf.Deg2Rad) * 16f) * Mathf.Deg2Rad;
            Vector3 center = playerPos + new Vector3(0f, 1.5f, 0f);
            Vector3 camPos = center + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 8.5f
                             + new Vector3(0f, 2.4f, 0f);
            camPos.y = Mathf.Max(camPos.y, TerrainHeight(camPos.x, camPos.z) + 1.2f);
            camTransform.position = camPos;
            camTransform.LookAt(center + ForwardFromYaw(playerYaw) * 6f);
        }

        void UpdateEndCamera()
        {
            float ang = menuOrbit * Mathf.Deg2Rad;
            Vector3 center = playerPos + new Vector3(0f, 1.2f, 0f);
            Vector3 camPos = center + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * 7f
                             + new Vector3(0f, 2.6f, 0f);
            camPos.y = Mathf.Max(camPos.y, TerrainHeight(camPos.x, camPos.z) + 1f);
            camTransform.position = camPos;
            camTransform.LookAt(center);
        }

        // =====================================================================
        // ENTRADA: joystick, camera por arrasto, botoes, teclado/mouse
        // =====================================================================
        float UiScale { get { return Screen.height / 720f; } }
        float UiWidth { get { return Screen.width / UiScale; } }

        Rect FireRect { get { return new Rect(UiWidth - 218f, 720f - 318f, 158f, 158f); } }
        Rect JumpRect { get { return new Rect(UiWidth - 356f, 720f - 216f, 96f, 96f); } }
        Rect RunRect { get { return new Rect(UiWidth - 222f, 720f - 486f, 96f, 96f); } }
        Rect ReloadRect { get { return new Rect(UiWidth - 356f, 720f - 356f, 88f, 88f); } }
        Rect HealRect { get { return new Rect(UiWidth - 118f, 720f - 486f, 88f, 88f); } }
        Rect CrouchRect { get { return new Rect(UiWidth - 356f, 720f - 486f, 88f, 88f); } }
        Rect WallRect { get { return new Rect(UiWidth - 462f, 720f - 356f, 88f, 88f); } }
        Rect BackpackRect { get { return new Rect(UiWidth - 104f, 232f, 80f, 80f); } }
        Rect Slot1Rect { get { return new Rect(UiWidth - 338f, 140f, 158f, 70f); } }
        Rect Slot2Rect { get { return new Rect(UiWidth - 168f, 140f, 158f, 70f); } }

        Vector2 TouchToUi(Vector2 screenPos)
        {
            return new Vector2(screenPos.x / UiScale, 720f - screenPos.y / UiScale);
        }

        bool InAnyButton(Vector2 ui)
        {
            return FireRect.Contains(ui) || JumpRect.Contains(ui) || RunRect.Contains(ui) ||
                   ReloadRect.Contains(ui) || HealRect.Contains(ui) || CrouchRect.Contains(ui) ||
                   WallRect.Contains(ui) || BackpackRect.Contains(ui) ||
                   Slot1Rect.Contains(ui) || Slot2Rect.Contains(ui);
        }

        void UpdateInput(float dt)
        {
            fireHeld = false;
            runHeld = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 ui = TouchToUi(touch.position);

                if (FireRect.Contains(ui)) fireHeld = true;
                if (RunRect.Contains(ui)) runHeld = true;

                if (touch.phase == TouchPhase.Began)
                {
                    if (JumpRect.Contains(ui)) TryJump();
                    else if (ReloadRect.Contains(ui)) TryReload();
                    else if (HealRect.Contains(ui)) TryHeal();
                    else if (CrouchRect.Contains(ui)) ToggleCrouch();
                    else if (WallRect.Contains(ui)) PlaceCoverWall();
                    else if (BackpackRect.Contains(ui)) backpackOpen = !backpackOpen;
                    else if (Slot1Rect.Contains(ui)) SwapWeapon(0);
                    else if (Slot2Rect.Contains(ui)) SwapWeapon(1);
                    else if (ui.x < UiWidth * 0.45f && ui.y > 720f * 0.38f && joyTouchId < 0)
                    {
                        joyTouchId = touch.fingerId;
                        joyOrigin = ui;
                        joyValue = Vector2.zero;
                    }
                    else if (camTouchId < 0)
                    {
                        camTouchId = touch.fingerId;
                        lastCamTouch = ui;
                    }
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    if (touch.fingerId == joyTouchId)
                    {
                        Vector2 delta = ui - joyOrigin;
                        float maxR = 72f;
                        if (delta.magnitude > maxR) delta = delta.normalized * maxR;
                        joyValue = new Vector2(delta.x / maxR, -delta.y / maxR);
                    }
                    else if (touch.fingerId == camTouchId)
                    {
                        Vector2 delta = ui - lastCamTouch;
                        lastCamTouch = ui;
                        camYaw += delta.x * 0.22f;
                        camPitch = Mathf.Clamp(camPitch + delta.y * 0.16f, -8f, 42f);
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == joyTouchId)
                    {
                        joyTouchId = -1;
                        joyValue = Vector2.zero;
                    }
                    if (touch.fingerId == camTouchId) camTouchId = -1;
                }
            }

            // Teclado/mouse (teste no Editor)
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) runHeld = true;
            if (Input.GetMouseButton(0) && Input.touchCount == 0) fireHeld = true;
            if (Input.GetKey(KeyCode.F)) fireHeld = true;
            if (Input.GetKeyDown(KeyCode.Space)) TryJump();
            if (Input.GetKeyDown(KeyCode.R)) TryReload();
            if (Input.GetKeyDown(KeyCode.H)) TryHeal();
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl)) ToggleCrouch();
            if (Input.GetKeyDown(KeyCode.G)) PlaceCoverWall();
            if (Input.GetKeyDown(KeyCode.B)) backpackOpen = !backpackOpen;
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwapWeapon(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SwapWeapon(1);
            if (Input.GetKeyDown(KeyCode.Tab)) SwapWeapon(activeSlot == 0 ? 1 : 0);
            if (Input.GetMouseButton(1))
            {
                camYaw += Input.GetAxis("Mouse X") * 3.2f;
                camPitch = Mathf.Clamp(camPitch - Input.GetAxis("Mouse Y") * 2.4f, -8f, 42f);
            }
            if (Input.GetKey(KeyCode.Q)) camYaw -= 95f * dt;
            if (Input.GetKey(KeyCode.E)) camYaw += 95f * dt;
        }

        Vector2 MoveInput()
        {
            Vector2 input = joyValue;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            if (input.magnitude > 1f) input.Normalize();
            return input;
        }

        void TryJump()
        {
            if (state != GameState.Playing || !grounded) return;
            grounded = false;
            crouching = false;
            verticalVelocity = 6.4f;
        }

        void TryReload()
        {
            if (state != GameState.Playing) return;
            if (reloadTimer > 0f) return;
            if (ammoInMag >= playerWeapon.Magazine) return;
            if (ammoReserve <= 0)
            {
                ShowMessage("Sem municao reserva!", 1.6f);
                return;
            }
            reloadTimer = playerWeapon.ReloadTime;
            ShowMessage("Recarregando...", playerWeapon.ReloadTime);
        }

        void TryHeal()
        {
            if (state != GameState.Playing) return;
            if (healTimer > 0f) return;
            if (medkits <= 0)
            {
                ShowMessage("Sem kit medico!", 1.6f);
                return;
            }
            if (playerHealth >= 99.5f)
            {
                ShowMessage("Vida cheia", 1.2f);
                return;
            }
            medkits--;
            healTimer = 2.2f;
            ShowMessage("Usando kit medico...", 2.2f);
        }

        void ToggleCrouch()
        {
            if (state != GameState.Playing) return;
            crouching = !crouching;
            if (crouching) ShowMessage("Agachado", 0.9f);
        }

        void SwapWeapon(int slot)
        {
            if (state != GameState.Playing) return;
            if (slot == activeSlot || weaponSlots[slot] == null) return;
            if (swapCooldown > 0f) return;
            slotAmmo[activeSlot] = ammoInMag;
            activeSlot = slot;
            playerWeapon = weaponSlots[slot];
            ammoInMag = slotAmmo[slot];
            reloadTimer = 0f;
            swapCooldown = 0.35f;
            fireCooldown = Mathf.Max(fireCooldown, 0.30f);
            BuildGunModel(playerRig, playerWeapon.Kind);
            ShowMessage(playerWeapon.Name, 1.1f);
        }

        void PlaceCoverWall()
        {
            if (state != GameState.Playing) return;
            if (coverWalls <= 0)
            {
                ShowMessage("Sem paredes de cobertura!", 1.6f);
                return;
            }
            coverWalls--;
            Vector3 forward = ForwardFromYaw(camYaw);
            Vector3 center = playerPos + forward * 2.7f;
            center.y = TerrainHeight(center.x, center.z);
            Transform root = new GameObject("ParedeCobertura").transform;
            root.SetParent(worldRoot, false);
            root.position = center;
            root.rotation = Quaternion.Euler(0f, camYaw, 0f);
            Material panel = FabricMaterial("coverPanel", new Color(0.30f, 0.55f, 0.62f));
            Part(root, "box", panel, new Vector3(0f, 1.05f, 0f),
                new Vector3(3.3f, 2.1f, 0.20f), Vector3.zero, true);
            Part(root, "box", materials["gunMetal"], new Vector3(0f, 2.14f, 0f),
                new Vector3(3.45f, 0.14f, 0.30f), Vector3.zero, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Part(root, "box", materials["gunMetal"], new Vector3(sx * 1.55f, 1.05f, 0f),
                    new Vector3(0.18f, 2.2f, 0.30f), Vector3.zero, false);
                Part(root, "box", materials["gunMetal"], new Vector3(sx * 1.35f, 0.10f, -0.45f),
                    new Vector3(0.5f, 0.16f, 1.1f), Vector3.zero, false);
            }
            Part(root, "box", materials["white"], new Vector3(0f, 1.55f, 0.13f),
                new Vector3(1.5f, 0.30f, 0.05f), Vector3.zero, false);
            float yawRad = camYaw * Mathf.Deg2Rad;
            float extentX = Mathf.Abs(Mathf.Cos(yawRad)) * 3.3f + Mathf.Abs(Mathf.Sin(yawRad)) * 0.35f;
            float extentZ = Mathf.Abs(Mathf.Sin(yawRad)) * 3.3f + Mathf.Abs(Mathf.Cos(yawRad)) * 0.35f;
            AddObstacle(center + new Vector3(0f, 1.05f, 0f),
                new Vector3(extentX, 2.1f, extentZ));
            ShowMessage("Parede colocada (restam " + coverWalls + ")", 1.6f);
        }

        // =====================================================================
        // JOGADOR
        // =====================================================================
        void UpdatePlayer(float dt)
        {
            fireCooldown -= dt;
            if (swapCooldown > 0f) swapCooldown -= dt;
            if (reloadTimer > 0f)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f)
                {
                    int need = playerWeapon.Magazine - ammoInMag;
                    int take = Mathf.Min(need, ammoReserve);
                    ammoInMag += take;
                    ammoReserve -= take;
                }
            }
            if (healTimer > 0f)
            {
                healTimer -= dt;
                if (healTimer <= 0f)
                {
                    playerHealth = Mathf.Min(100f, playerHealth + 55f);
                    ShowMessage("+55 de vida", 1.6f);
                }
            }

            Vector2 input = MoveInput();
            Vector3 forward = ForwardFromYaw(camYaw);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            // right acima = tela-direita para a convencao de yaw usada aqui
            Vector3 moveDir = forward * input.y + right * input.x;
            float inputMag = Mathf.Clamp01(moveDir.magnitude);
            if (moveDir.sqrMagnitude > 0.001f) moveDir.Normalize();

            bool aiming = fireHeld;
            if (runHeld && inputMag > 0.1f) crouching = false;
            float speed = runHeld && inputMag > 0.1f ? 8.2f : 5.4f;
            if (crouching) speed *= 0.52f;
            if (aiming) speed *= 0.62f;
            if (healTimer > 0f) speed *= 0.55f;

            playerPos += moveDir * speed * inputMag * dt;

            // Pulo / gravidade sobre o terreno
            float groundY = TerrainHeight(playerPos.x, playerPos.z);
            if (!grounded)
            {
                verticalVelocity -= 17f * dt;
                jumpOffset += verticalVelocity * dt;
                if (jumpOffset <= 0f)
                {
                    jumpOffset = 0f;
                    verticalVelocity = 0f;
                    grounded = true;
                }
            }
            playerPos.y = groundY + jumpOffset;
            ResolveCollisions(ref playerPos, 0.45f);
            playerPos.y = TerrainHeight(playerPos.x, playerPos.z) + jumpOffset;

            // Direcao do personagem: mira quando atira, movimento caso contrario
            float targetYaw = playerYaw;
            if (aiming) targetYaw = camYaw;
            else if (inputMag > 0.12f) targetYaw = YawFromDirection(moveDir);
            float yawDiff = AngleDifference(targetYaw, playerYaw);
            playerYaw += Mathf.Clamp(yawDiff, -540f * dt, 540f * dt);

            playerSpeed01 = Mathf.Lerp(playerSpeed01,
                inputMag * (runHeld ? 1f : 0.62f), dt * 8f);
            playerRig.Root.transform.position = playerPos;
            playerRig.Root.transform.rotation = Quaternion.Euler(0f, playerYaw, 0f);
            playerRig.Animate(playerSpeed01, dt, aiming || inputMag < 0.1f);

            // Pegadas na areia: uma a cada ~0,7 m andando no chao.
            if (grounded && inputMag > 0.15f)
            {
                playerStepAccum += speed * inputMag * dt;
                if (playerStepAccum >= 0.7f)
                {
                    playerStepAccum = 0f;
                    SpawnFootprint(playerPos, moveDir, playerLeftFoot);
                    playerLeftFoot = !playerLeftFoot;
                }
            }
            playerRig.Body.localScale = new Vector3(1f, crouching ? 0.74f : 1f, 1f);

            // Atirar
            if (fireHeld && fireCooldown <= 0f && reloadTimer <= 0f)
            {
                if (ammoInMag <= 0)
                {
                    fireCooldown = 0.3f;
                    ShowMessage("Sem municao! Recarregue (R)", 1.4f);
                    TryReload();
                }
                else
                {
                    ammoInMag--;
                    fireCooldown = playerWeapon.FireInterval;
                    Vector3 muzzle = playerRig.Muzzle.position;
                    Vector3 aimPoint = PlayerAimPoint(muzzle);
                    FireWeapon(muzzle, aimPoint, playerWeapon, null);
                }
            }
        }

        Vector3 PlayerAimPoint(Vector3 muzzle)
        {
            // Mira automatica: bot vivo mais proximo dentro do cone da camera
            Vector3 camForward = ForwardFromYaw(camYaw);
            Bot best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < bots.Count; i++)
            {
                Bot b = bots[i];
                if (!b.Alive) continue;
                Vector3 toBot = b.Position + new Vector3(0f, 1.25f, 0f) - muzzle;
                float dist = toBot.magnitude;
                if (dist > playerWeapon.Range + 12f) continue;
                float angle = Vector3.Angle(camForward, new Vector3(toBot.x, 0f, toBot.z));
                if (angle > 38f) continue;
                if (!HasLineOfSight(muzzle, b.Position + new Vector3(0f, 1.25f, 0f))) continue;
                float score = dist + angle * 1.4f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = b;
                }
            }
            if (best != null)
            {
                // Pequena imprecisao que cresce com a distancia
                float dist = Vector3.Distance(muzzle, best.Position);
                float err = Mathf.Clamp(dist * 0.006f, 0.02f, 0.34f);
                return best.Position + new Vector3(
                    Rand(-err, err), 1.28f + Rand(-err, err) * 0.7f, Rand(-err, err));
            }
            // Sem alvo: atira na direcao da camera
            float pitchRad = camPitch * Mathf.Deg2Rad;
            Vector3 dir = camForward * Mathf.Cos(pitchRad) +
                          new Vector3(0f, -Mathf.Sin(pitchRad) * 0.55f, 0f);
            return muzzle + dir.normalized * 60f;
        }

        void UpdateCamera(float dt)
        {
            Vector3 forward = ForwardFromYaw(camYaw);
            float pitchRad = camPitch * Mathf.Deg2Rad;
            float distance = 5.4f; // camera mais perto: personagem maior na tela
            Vector3 head = playerPos + new Vector3(0f, crouching ? 1.28f : 1.72f, 0f);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 desired = head - forward * (Mathf.Cos(pitchRad) * distance)
                              + right * 1.05f
                              + new Vector3(0f, Mathf.Sin(pitchRad) * distance + 0.55f, 0f);
            float minY = TerrainHeight(desired.x, desired.z) + 0.55f;
            if (desired.y < minY) desired.y = minY;
            camTransform.position = Vector3.Lerp(camTransform.position, desired,
                1f - Mathf.Exp(-dt * 14f));
            Vector3 look = head + forward * 7f + right * 0.55f +
                           new Vector3(0f, -Mathf.Sin(pitchRad) * 3.2f, 0f);
            camTransform.LookAt(look);
        }

        // =====================================================================
        // BOTS
        // =====================================================================
        void UpdateBots(float dt)
        {
            for (int i = 0; i < bots.Count; i++)
            {
                Bot bot = bots[i];
                if (!bot.Alive)
                {
                    bot.Rig.AnimateDeath(dt);
                    continue;
                }
                bot.ShootCooldown -= dt;
                bot.ThinkTimer -= dt;

                // Alvo: inimigo mais proximo com visada (jogador ou outro bot)
                Vector3 myChest = bot.Position + new Vector3(0f, 1.35f, 0f);
                Vector3 targetPos = Vector3.zero;
                float targetDist = float.MaxValue;
                bool targetIsPlayer = false;
                Bot targetBot = null;

                float distPlayer = Vector3.Distance(bot.Position, playerPos);
                if (distPlayer < 62f && HasLineOfSight(myChest, playerPos + new Vector3(0f, 1.3f, 0f)))
                {
                    targetDist = distPlayer;
                    targetPos = playerPos;
                    targetIsPlayer = true;
                }
                for (int j = 0; j < bots.Count; j++)
                {
                    if (j == i || !bots[j].Alive) continue;
                    float d = Vector3.Distance(bot.Position, bots[j].Position);
                    if (d < targetDist && d < 58f &&
                        HasLineOfSight(myChest, bots[j].Position + new Vector3(0f, 1.3f, 0f)))
                    {
                        targetDist = d;
                        targetPos = bots[j].Position;
                        targetBot = bots[j];
                        targetIsPlayer = false;
                    }
                }
                bool hasTarget = targetIsPlayer || targetBot != null;

                // Decisao de movimento
                if (bot.ThinkTimer <= 0f)
                {
                    bot.ThinkTimer = Rand(0.7f, 1.6f);
                    bot.StrafeDir = Rand(0f, 1f) < 0.5f ? -1f : 1f;
                    if (!InsideZone(bot.Position) ||
                        Vector2.Distance(new Vector2(bot.Position.x, bot.Position.z),
                            new Vector2(zoneCenter.x, zoneCenter.z)) > zoneRadius * 0.82f)
                    {
                        // Corre para dentro da zona
                        float ang = Rand(0f, Mathf.PI * 2f);
                        float rad = Rand(0f, zoneRadius * 0.55f);
                        bot.MoveTarget = zoneCenter + new Vector3(
                            Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    }
                    else if (hasTarget)
                    {
                        bot.MoveTarget = bot.Position; // luta daqui, com strafe
                    }
                    else
                    {
                        float ang = Rand(0f, Mathf.PI * 2f);
                        float rad = Rand(14f, 42f);
                        Vector3 dest = bot.Position + new Vector3(
                            Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                        // Nao se afasta demais do centro da zona
                        Vector2 dest2 = new Vector2(dest.x, dest.z);
                        Vector2 center2 = new Vector2(zoneCenter.x, zoneCenter.z);
                        if (Vector2.Distance(dest2, center2) > zoneRadius * 0.9f)
                            dest = zoneCenter + (dest - zoneCenter).normalized * zoneRadius * 0.6f;
                        bot.MoveTarget = dest;
                    }
                }

                Vector3 moveDir = Vector3.zero;
                float speed01 = 0f;
                if (hasTarget)
                {
                    Vector3 toTarget = targetPos - bot.Position;
                    toTarget.y = 0f;
                    float desiredRange = bot.Weapon.Kind == LootKind.Shotgun ? 11f : 24f;
                    Vector3 forwardT = toTarget.normalized;
                    Vector3 sideT = new Vector3(forwardT.z, 0f, -forwardT.x) * bot.StrafeDir;
                    if (targetDist > desiredRange + 6f) moveDir = forwardT;
                    else if (targetDist < desiredRange - 7f) moveDir = -forwardT * 0.7f + sideT * 0.7f;
                    else moveDir = sideT;
                    if (!InsideZone(bot.Position))
                    {
                        Vector3 toZone = zoneCenter - bot.Position;
                        toZone.y = 0f;
                        moveDir = (moveDir + toZone.normalized * 1.6f).normalized;
                    }
                    speed01 = 0.75f;
                    float targetYaw = YawFromDirection(toTarget);
                    bot.Yaw += Mathf.Clamp(AngleDifference(targetYaw, bot.Yaw),
                        -360f * dt, 360f * dt);

                    // Atirar com precisao moderada
                    if (bot.ShootCooldown <= 0f && targetDist <= bot.Weapon.Range)
                    {
                        if (bot.AmmoInMag <= 0)
                        {
                            bot.AmmoInMag = bot.Weapon.Magazine;
                            bot.ShootCooldown = bot.Weapon.ReloadTime + Rand(0.2f, 0.7f);
                        }
                        else
                        {
                            bot.AmmoInMag--;
                            bot.ShootCooldown = bot.Weapon.FireInterval * Rand(1.5f, 2.6f);
                            float err = Mathf.Clamp(targetDist * 0.020f, 0.15f, 1.15f);
                            Vector3 aim = targetPos + new Vector3(
                                Rand(-err, err), 1.30f + Rand(-err, err) * 0.6f, Rand(-err, err));
                            FireWeapon(bot.Rig.Muzzle.position, aim, bot.Weapon, bot);
                        }
                    }
                }
                else
                {
                    Vector3 toDest = bot.MoveTarget - bot.Position;
                    toDest.y = 0f;
                    if (toDest.magnitude > 2.5f)
                    {
                        moveDir = toDest.normalized;
                        speed01 = InsideZone(bot.Position) ? 0.62f : 1f;
                        float targetYaw = YawFromDirection(moveDir);
                        bot.Yaw += Mathf.Clamp(AngleDifference(targetYaw, bot.Yaw),
                            -300f * dt, 300f * dt);
                    }
                }

                // Separacao entre bots
                for (int j = 0; j < bots.Count; j++)
                {
                    if (j == i || !bots[j].Alive) continue;
                    Vector3 diff = bot.Position - bots[j].Position;
                    diff.y = 0f;
                    float d = diff.magnitude;
                    if (d > 0.01f && d < 2.2f)
                        moveDir += diff.normalized * (2.2f - d) * 0.8f;
                }
                if (moveDir.sqrMagnitude > 0.001f)
                {
                    moveDir.Normalize();
                    float speed = bot.Speed * (speed01 > 0.9f ? 1.35f : 1f);
                    bot.Position += moveDir * speed * dt;
                    // Pegadas dos bots so perto do jogador (pool e limitado).
                    bot.StepAccum += speed * dt;
                    if (bot.StepAccum >= 0.75f)
                    {
                        bot.StepAccum = 0f;
                        if (Vector3.Distance(bot.Position, playerPos) < 70f)
                            SpawnFootprint(bot.Position, moveDir, bot.LeftFoot);
                        bot.LeftFoot = !bot.LeftFoot;
                    }
                }
                bot.Position.y = TerrainHeight(bot.Position.x, bot.Position.z);
                ResolveCollisions(ref bot.Position, 0.45f);
                bot.Position.y = TerrainHeight(bot.Position.x, bot.Position.z);
                bot.Rig.Root.transform.position = bot.Position;
                bot.Rig.Root.transform.rotation = Quaternion.Euler(0f, bot.Yaw, 0f);
                bot.Rig.Animate(speed01, dt, hasTarget);
            }
        }

        // =====================================================================
        // LOOT: animacao e coleta
        // =====================================================================
        void UpdateLootVisuals(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < loots.Count; i++)
            {
                LootItem loot = loots[i];
                if (loot.Taken || loot.Root == null) continue;
                float distSq = (loot.Position - playerPos).sqrMagnitude;
                bool near = distSq < 90f * 90f;
                if (loot.Root.activeSelf != near) loot.Root.SetActive(near);
                if (!near) continue;
                Transform item = loot.Root.transform.GetChild(1);
                item.localPosition = new Vector3(0f, 0.55f + Mathf.Sin(t * 2.4f + i) * 0.09f, 0f);
                item.localRotation = Quaternion.Euler(0f, t * 55f + i * 37f, 0f);
            }
        }

        void UpdateLootPickup()
        {
            for (int i = 0; i < loots.Count; i++)
            {
                LootItem loot = loots[i];
                if (loot.Taken) continue;
                float dx = loot.Position.x - playerPos.x;
                float dz = loot.Position.z - playerPos.z;
                if (dx * dx + dz * dz > 1.9f * 1.9f) continue;
                if (Mathf.Abs(loot.Position.y - playerPos.y) > 2.6f) continue;
                CollectLoot(loot);
            }
        }

        void CollectLoot(LootItem loot)
        {
            bool consumed = true;
            switch (loot.Kind)
            {
                case LootKind.Medkit:
                    medkits++;
                    ShowMessage("Kit medico pego (x" + medkits + ")", 2f);
                    break;
                case LootKind.Ammo:
                    ammoReserve += 36;
                    ShowMessage("Municao +36", 2f);
                    break;
                case LootKind.Armor:
                    if (playerArmor >= 49f) { consumed = false; break; }
                    playerArmor = 50f;
                    ShowMessage("Colete equipado!", 2.2f);
                    break;
                default:
                    WeaponDef found = WeaponFor(loot.Kind);
                    bool alreadyHave = (weaponSlots[0] != null && weaponSlots[0].Kind == found.Kind) ||
                                       (weaponSlots[1] != null && weaponSlots[1].Kind == found.Kind);
                    int emptySlot = weaponSlots[0] == null ? 0 : (weaponSlots[1] == null ? 1 : -1);
                    if (alreadyHave)
                    {
                        ammoReserve += 30;
                        ShowMessage("Municao da " + found.Name + " +30", 2f);
                    }
                    else if (emptySlot >= 0)
                    {
                        slotAmmo[activeSlot] = ammoInMag;
                        weaponSlots[emptySlot] = found;
                        slotAmmo[emptySlot] = found.Magazine;
                        ammoReserve += found.Magazine;
                        activeSlot = emptySlot;
                        playerWeapon = found;
                        ammoInMag = found.Magazine;
                        reloadTimer = 0f;
                        BuildGunModel(playerRig, found.Kind);
                        ShowMessage(found.Name + " equipada no slot " + (emptySlot + 1) + "!", 2.4f);
                    }
                    else if (found.Rank >= playerWeapon.Rank)
                    {
                        weaponSlots[activeSlot] = found;
                        slotAmmo[activeSlot] = found.Magazine;
                        playerWeapon = found;
                        ammoInMag = found.Magazine;
                        ammoReserve += found.Magazine;
                        reloadTimer = 0f;
                        BuildGunModel(playerRig, found.Kind);
                        ShowMessage(found.Name + " equipada!", 2.4f);
                    }
                    else
                    {
                        ammoReserve += 24;
                        ShowMessage("Municao da " + found.Name + " +24", 2f);
                    }
                    break;
            }
            if (consumed)
            {
                loot.Taken = true;
                Destroy(loot.Root);
                loot.Root = null;
            }
        }

        // =====================================================================
        // DROP DE PARAQUEDAS
        // =====================================================================
        void UpdateDrop(float dt)
        {
            if (dropRoot == null) return;
            if (state != GameState.Playing)
            {
                dropRoot.gameObject.SetActive(false);
                return;
            }
            if (dropLanded)
            {
                dropTimer -= dt;
                if (dropTimer <= 0f)
                {
                    float ang = Rand(0f, Mathf.PI * 2f);
                    float rad = Rand(0f, Mathf.Max(8f, zoneRadius * 0.6f));
                    dropTarget = zoneCenter + new Vector3(
                        Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);
                    dropRoot.position = dropTarget + new Vector3(0f, 70f, 0f);
                    dropRoot.gameObject.SetActive(true);
                    dropLanded = false;
                    ShowMessage("Um drop esta caindo! Olhe o minimapa", 3.5f);
                }
                return;
            }
            Vector3 p = dropRoot.position;
            p.y -= dt * 3.2f;
            p.x += Mathf.Sin(Time.time * 0.9f) * dt * 1.6f;
            float groundY = TerrainHeight(p.x, p.z) + 0.8f;
            if (p.y <= groundY)
            {
                p.y = groundY;
                dropLanded = true;
                dropTimer = Rand(35f, 55f);
                SpawnLootAt(LootKind.Rifle, p + new Vector3(1.6f, 0f, 0f));
                SpawnLootAt(LootKind.Medkit, p + new Vector3(-1.6f, 0f, 0.6f));
                SpawnLootAt(LootKind.Armor, p + new Vector3(0f, 0f, 1.8f));
                ShowMessage("O drop pousou!", 2.5f);
                // Some depois de pousar (o loot fica)
                dropRoot.gameObject.SetActive(false);
            }
            dropRoot.position = p;
            dropRoot.rotation = Quaternion.Euler(
                Mathf.Sin(Time.time * 1.3f) * 5f, Time.time * 12f, Mathf.Cos(Time.time) * 5f);
        }

        // =====================================================================
        // HUD (OnGUI, sem depender de prefabs)
        // =====================================================================
        void BuildHudTextures()
        {
            whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();

            int cs = 128;
            circleTex = new Texture2D(cs, cs, TextureFormat.RGBA32, false);
            Color[] cp = new Color[cs * cs];
            for (int y = 0; y < cs; y++)
            for (int x = 0; x < cs; x++)
            {
                float dx = (x - cs * 0.5f) / (cs * 0.5f);
                float dy = (y - cs * 0.5f) / (cs * 0.5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - d) * 24f);
                cp[y * cs + x] = new Color(1f, 1f, 1f, a);
            }
            circleTex.SetPixels(cp);
            circleTex.Apply();

            // Minimapa circular pintado a partir do terreno real
            int ms = 192;
            minimapTex = new Texture2D(ms, ms, TextureFormat.RGBA32, false);
            Color[] mp = new Color[ms * ms];
            for (int y = 0; y < ms; y++)
            for (int x = 0; x < ms; x++)
            {
                float u = x / (float)ms;
                float v = y / (float)ms;
                float wx = (u - 0.5f) * (IslandRadius * 2f + 30f);
                float wz = (0.5f - v) * (IslandRadius * 2f + 30f);
                float dx = u - 0.5f, dy = v - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                if (d > 1f)
                {
                    mp[y * ms + x] = new Color(0f, 0f, 0f, 0f);
                    continue;
                }
                float h = TerrainHeight(wx, wz);
                Color c;
                if (h < 0.3f) c = new Color(0.10f, 0.42f, 0.58f);          // mar
                else if (h < 1.4f) c = new Color(0.85f, 0.74f, 0.52f);     // praia
                else
                {
                    float n = Fbm(wx * 0.04f + 8f, wz * 0.04f, 3);
                    c = Color.Lerp(new Color(0.20f, 0.42f, 0.18f),
                        new Color(0.42f, 0.58f, 0.26f), n);
                    if (h > 9f) c = Color.Lerp(c, new Color(0.52f, 0.50f, 0.46f),
                        Mathf.Clamp01((h - 9f) / 8f));
                }
                // Caminho principal
                float pathX = Mathf.Sin(wz * 0.018f) * 14f + 2f;
                if (wz > -46f && wz < 185f && Mathf.Abs(wx - pathX) < 3.2f && h >= 0.3f)
                    c = new Color(0.78f, 0.68f, 0.50f);
                // Vila
                if (Vector2.Distance(new Vector2(wx, wz), new Vector2(0f, -8f)) < 26f && h >= 0.3f)
                    c = Color.Lerp(c, new Color(0.72f, 0.62f, 0.48f), 0.55f);
                float edge = Mathf.Clamp01((1f - d) * 40f);
                mp[y * ms + x] = new Color(c.r, c.g, c.b, edge);
            }
            minimapTex.SetPixels(mp);
            minimapTex.Apply();
        }

        void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            styleTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 84,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            styleBig = new GUIStyle(GUI.skin.label)
            {
                fontSize = 40,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            styleNormal = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };
            styleSmall = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            styleCenter = new GUIStyle(styleNormal) { alignment = TextAnchor.MiddleCenter };
            styleButton = new GUIStyle(GUI.skin.button)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
                hover = { textColor = Color.white },
                active = { textColor = Color.white }
            };
            styleButton.normal.background = null;
            styleButton.hover.background = null;
            styleButton.active.background = null;
            styleButton.focused.background = null;
        }

        void DrawRect(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTex);
            GUI.color = old;
        }

        void DrawCircle(Vector2 center, float radius, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius,
                radius * 2f, radius * 2f), circleTex);
            GUI.color = old;
        }

        void DrawShadowText(Rect rect, string text, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.65f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            style.normal.textColor = old;
            GUI.Label(rect, text, style);
        }

        Vector2 MapToMinimap(Vector3 world, Rect mapRect)
        {
            float range = IslandRadius * 2f + 30f;
            float u = world.x / range + 0.5f;
            float v = world.z / range + 0.5f;
            return new Vector2(mapRect.x + u * mapRect.width,
                               mapRect.y + v * mapRect.height);
        }

        void OnGUI()
        {
            EnsureStyles();
            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = UiWidth;
            float h = 720f;

            if (damageFlash > 0.01f && state == GameState.Playing)
                DrawRect(new Rect(0f, 0f, w, h), new Color(0.85f, 0.08f, 0.05f, damageFlash * 0.38f));

            if (state == GameState.Menu) DrawMenu(w, h);
            else if (state == GameState.Playing) DrawHud(w, h);
            else DrawEndScreen(w, h);

            GUI.matrix = oldMatrix;
        }

        void DrawMenu(float w, float h)
        {
            DrawRect(new Rect(0f, 0f, w, 210f), new Color(0f, 0f, 0f, 0.28f));
            DrawRect(new Rect(0f, h - 250f, w, 250f), new Color(0f, 0f, 0f, 0.38f));
            DrawShadowText(new Rect(0f, 34f, w, 110f), "ILHA FINAL", styleTitle);
            DrawShadowText(new Rect(0f, 138f, w, 44f),
                "Battle Royale - 20 jogadores, 1 sobrevivente", styleCenter);

            Rect playRect = new Rect(w * 0.5f - 190f, h - 205f, 380f, 92f);
            DrawRect(playRect, new Color(0.92f, 0.42f, 0.08f, 0.96f));
            DrawRect(new Rect(playRect.x, playRect.y, playRect.width, 6f),
                new Color(1f, 0.75f, 0.35f, 1f));
            if (GUI.Button(playRect, "JOGAR", styleButton))
                SetState(GameState.Playing);

            DrawShadowText(new Rect(0f, h - 96f, w, 34f),
                "Joystick para andar - arraste para mirar - botao vermelho atira",
                styleSmall);
            DrawShadowText(new Rect(0f, h - 62f, w, 34f),
                "Pegue armas e kits, fuja da zona e seja o ultimo vivo!",
                styleSmall);
        }

        void DrawEndScreen(float w, float h)
        {
            DrawRect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.45f));
            bool victory = state == GameState.Victory;
            DrawShadowText(new Rect(0f, 120f, w, 110f),
                victory ? "VITORIA!" : "VOCE CAIU", styleTitle);
            DrawShadowText(new Rect(0f, 238f, w, 52f),
                victory ? "Voce foi o ultimo sobrevivente da ilha!"
                        : "Posicao #" + placement + " de 20", styleBig);
            DrawShadowText(new Rect(0f, 306f, w, 44f),
                "Eliminacoes: " + kills, styleCenter);
            if (killFeedTimer > 0f && !victory)
                DrawShadowText(new Rect(0f, 356f, w, 40f), killFeed, styleCenter);

            Rect againRect = new Rect(w * 0.5f - 210f, h - 190f, 420f, 92f);
            DrawRect(againRect, new Color(0.92f, 0.42f, 0.08f, 0.96f));
            if (GUI.Button(againRect, "JOGAR DE NOVO", styleButton))
                RestartGame();
        }

        void RestartGame()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
                SceneManager.LoadScene(scene.buildIndex);
            else
                SceneManager.LoadScene(scene.name);
        }

        void DrawHud(float w, float h)
        {
            // ---- Minimapa circular ----
            Rect mapRect = new Rect(58f, 18f, 196f, 196f); // margem p/ safe area (recorte da tela)
            DrawCircle(mapRect.center, 102f, new Color(0f, 0f, 0f, 0.45f));
            GUI.DrawTexture(mapRect, minimapTex);
            // Circulo da zona
            for (int i = 0; i < 56; i++)
            {
                float ang = i / 56f * Mathf.PI * 2f;
                Vector3 zp = zoneCenter + new Vector3(
                    Mathf.Cos(ang) * zoneRadius, 0f, Mathf.Sin(ang) * zoneRadius);
                Vector2 mp = MapToMinimap(zp, mapRect);
                if (Vector2.Distance(mp, mapRect.center) < 96f)
                    DrawCircle(mp, 2.6f, new Color(0.35f, 0.75f, 1f, 0.95f));
            }
            // Bots (vermelho), drop (amarelo), jogador (branco com direcao)
            for (int i = 0; i < bots.Count; i++)
            {
                if (!bots[i].Alive) continue;
                Vector2 mp = MapToMinimap(bots[i].Position, mapRect);
                if (Vector2.Distance(mp, mapRect.center) < 94f)
                    DrawCircle(mp, 4f, new Color(0.95f, 0.25f, 0.20f, 0.95f));
            }
            if (!dropLanded && dropRoot != null && dropRoot.gameObject.activeSelf)
            {
                Vector2 mp = MapToMinimap(dropRoot.position, mapRect);
                if (Vector2.Distance(mp, mapRect.center) < 94f)
                    DrawCircle(mp, 6f, new Color(1f, 0.85f, 0.2f, 1f));
            }
            Vector2 playerMap = MapToMinimap(playerPos, mapRect);
            Vector3 fwd = ForwardFromYaw(camYaw);
            DrawCircle(playerMap + new Vector2(fwd.x, fwd.z) * 13f, 4.5f,
                new Color(1f, 0.85f, 0.25f, 1f));
            DrawCircle(playerMap, 6f, Color.white);
            DrawShadowText(new Rect(mapRect.x, mapRect.y - 6f, mapRect.width, 30f),
                "N", styleCenter);

            // Vivos e eliminacoes sob o minimapa
            DrawRect(new Rect(70f, 222f, 300f, 42f), new Color(0f, 0f, 0f, 0.65f));
            DrawShadowText(new Rect(84f, 230f, 280f, 30f),
                "Vivos: " + AliveCount() + "   Abates: " + kills, styleSmall);

            // ---- Bussola e zona (topo centro) ----
            DrawRect(new Rect(w * 0.5f - 170f, 14f, 340f, 40f), new Color(0f, 0f, 0f, 0.38f));
            string[] dirs = { "S", "SE", "L", "NE", "N", "NO", "O", "SO" };
            int dirIndex = Mathf.RoundToInt(((camYaw % 360f) + 360f) % 360f / 45f) % 8;
            DrawShadowText(new Rect(w * 0.5f - 170f, 17f, 340f, 34f),
                dirs[(dirIndex + 7) % 8] + "    " + dirs[dirIndex] + "    " + dirs[(dirIndex + 1) % 8],
                styleCenter);
            string zoneText;
            if (zonePhase >= ZoneRadii.Length - 1)
                zoneText = "ZONA FINAL";
            else if (zoneShrinking)
                zoneText = "Zona encolhendo...";
            else
                zoneText = "Zona fecha em " + Mathf.CeilToInt(Mathf.Max(0f, zoneTimer)) + "s";
            bool outside = !InsideZone(playerPos);
            GUIStyle zoneStyle = new GUIStyle(styleCenter);
            if (outside) zoneStyle.normal.textColor = new Color(1f, 0.45f, 0.35f);
            DrawShadowText(new Rect(w * 0.5f - 220f, 58f, 440f, 38f), zoneText, zoneStyle);

            // ---- Municao e arma (topo direita, como na referencia) ----
            DrawRect(new Rect(w - 318f, 16f, 296f, 104f), new Color(0f, 0f, 0f, 0.42f));
            GUIStyle ammoStyle = new GUIStyle(styleBig) { alignment = TextAnchor.MiddleRight };
            DrawShadowText(new Rect(w - 308f, 20f, 276f, 56f),
                ammoInMag + " / " + ammoReserve, ammoStyle);
            GUIStyle weaponStyle = new GUIStyle(styleNormal)
            {
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(1f, 0.62f, 0.25f) }
            };
            DrawShadowText(new Rect(w - 308f, 78f, 276f, 34f),
                playerWeapon.Name.ToUpper() + (reloadTimer > 0f ? "  RECARREGANDO" : "  AUTO"),
                weaponStyle);
            if (killFeedTimer > 0f)
            {
                GUIStyle feedStyle = new GUIStyle(styleSmall)
                {
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = new Color(1f, 0.80f, 0.65f) }
                };
                DrawShadowText(new Rect(w - 520f, 222f, 498f, 32f), killFeed, feedStyle);
            }

            // ---- Slots de arma (2) ----
            DrawWeaponSlot(Slot1Rect, 0);
            DrawWeaponSlot(Slot2Rect, 1);
            DrawActionButton(BackpackRect, "MOCHILA",
                backpackOpen ? new Color(0.95f, 0.55f, 0.15f, 0.9f)
                             : new Color(0f, 0f, 0f, 0.42f), 15);
            if (backpackOpen) DrawBackpackPanel(w, h);

            // ---- Mira central ----
            Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
            Color cross = new Color(1f, 1f, 1f, 0.9f);
            DrawRect(new Rect(center.x - 1.5f, center.y - 17f, 3f, 11f), cross);
            DrawRect(new Rect(center.x - 1.5f, center.y + 6f, 3f, 11f), cross);
            DrawRect(new Rect(center.x - 17f, center.y - 1.5f, 11f, 3f), cross);
            DrawRect(new Rect(center.x + 6f, center.y - 1.5f, 11f, 3f), cross);
            if (hitmarkerTimer > 0f)
            {
                Color hit = new Color(1f, 0.30f, 0.20f, 1f);
                DrawCircle(center + new Vector2(-13f, -13f), 3.5f, hit);
                DrawCircle(center + new Vector2(13f, -13f), 3.5f, hit);
                DrawCircle(center + new Vector2(-13f, 13f), 3.5f, hit);
                DrawCircle(center + new Vector2(13f, 13f), 3.5f, hit);
            }

            // ---- Mensagem central ----
            if (messageTimer > 0f)
                DrawShadowText(new Rect(w * 0.5f - 420f, h * 0.30f, 840f, 48f),
                    message, styleBig);

            // ---- Vida e colete (baixo centro) ----
            float barW = 380f;
            float barX = w * 0.5f - barW * 0.5f;
            DrawRect(new Rect(barX - 4f, h - 58f, barW + 8f, 30f), new Color(0f, 0f, 0f, 0.55f));
            Color hpColor = playerHealth > 45f
                ? new Color(0.35f, 0.85f, 0.35f)
                : new Color(0.92f, 0.30f, 0.22f);
            DrawRect(new Rect(barX, h - 54f, barW * Mathf.Clamp01(playerHealth / 100f), 22f), hpColor);
            if (playerArmor > 0.5f)
            {
                DrawRect(new Rect(barX, h - 84f, barW * Mathf.Clamp01(playerArmor / 50f), 12f),
                    new Color(0.40f, 0.70f, 1f, 0.95f));
            }
            DrawShadowText(new Rect(barX, h - 58f, barW, 30f),
                Mathf.CeilToInt(playerHealth).ToString(), styleCenter);
            GUIStyle nameStyle = new GUIStyle(styleNormal) { fontSize = 20 };
            DrawShadowText(new Rect(barX, h - 92f, 200f, 28f), "VOCE", nameStyle);
            if (healTimer > 0f)
                DrawShadowText(new Rect(barX, h - 122f, barW, 34f),
                    "Curando...", styleCenter);

            // ---- Joystick ----
            Vector2 joyCenter = joyTouchId >= 0 ? joyOrigin : new Vector2(158f, h - 158f);
            DrawCircle(joyCenter, 86f, new Color(1f, 1f, 1f, 0.14f));
            DrawCircle(joyCenter, 84f, new Color(0f, 0f, 0f, 0.18f));
            Vector2 knob = joyCenter + new Vector2(joyValue.x, -joyValue.y) * 52f;
            DrawCircle(knob, 40f, new Color(1f, 1f, 1f, 0.42f));

            // ---- Botoes de acao ----
            DrawActionButton(FireRect, "ATIRAR",
                fireHeld ? new Color(1f, 0.30f, 0.16f, 0.95f)
                         : new Color(0.88f, 0.16f, 0.10f, 0.88f), 30);
            DrawActionButton(JumpRect, "PULAR", new Color(0f, 0f, 0f, 0.42f), 21);
            DrawActionButton(RunRect, "CORRER",
                runHeld ? new Color(0.25f, 0.65f, 0.95f, 0.85f)
                        : new Color(0f, 0f, 0f, 0.42f), 20);
            DrawActionButton(ReloadRect, "RECARREGAR", new Color(0f, 0f, 0f, 0.42f), 16);
            DrawActionButton(HealRect, "CURAR\nx" + medkits, new Color(0.12f, 0.55f, 0.28f, 0.75f), 20);
            DrawActionButton(CrouchRect, "AGACHAR",
                crouching ? new Color(0.25f, 0.65f, 0.95f, 0.85f)
                          : new Color(0f, 0f, 0f, 0.42f), 17);
            DrawActionButton(WallRect, "PAREDE\nx" + coverWalls,
                new Color(0.16f, 0.45f, 0.55f, 0.78f), 18);
        }

        void DrawWeaponSlot(Rect rect, int slot)
        {
            bool active = slot == activeSlot;
            DrawRect(rect, active
                ? new Color(0.95f, 0.50f, 0.12f, 0.88f)
                : new Color(0f, 0f, 0f, 0.48f));
            DrawRect(new Rect(rect.x, rect.y, rect.width, 4f),
                active ? new Color(1f, 0.85f, 0.4f, 1f) : new Color(1f, 1f, 1f, 0.35f));
            WeaponDef def = weaponSlots[slot];
            GUIStyle slotStyle = new GUIStyle(styleCenter) { fontSize = 19 };
            if (def == null)
            {
                DrawShadowText(rect, "SLOT " + (slot + 1) + "\n(vazio)", slotStyle);
            }
            else
            {
                int mag = active ? ammoInMag : slotAmmo[slot];
                DrawShadowText(rect,
                    def.Name.ToUpper() + "\n" + mag + " / " + ammoReserve, slotStyle);
            }
        }

        void DrawBackpackPanel(float w, float h)
        {
            Rect panel = new Rect(w - 430f, 330f, 400f, 270f);
            DrawRect(panel, new Color(0.05f, 0.07f, 0.09f, 0.88f));
            DrawRect(new Rect(panel.x, panel.y, panel.width, 5f),
                new Color(0.95f, 0.55f, 0.15f, 1f));
            GUIStyle title = new GUIStyle(styleCenter) { fontSize = 27 };
            DrawShadowText(new Rect(panel.x, panel.y + 12f, panel.width, 40f),
                "MOCHILA", title);
            GUIStyle line = new GUIStyle(styleNormal) { fontSize = 23 };
            string slot1 = weaponSlots[0] != null ? weaponSlots[0].Name : "(vazio)";
            string slot2 = weaponSlots[1] != null ? weaponSlots[1].Name : "(vazio)";
            string[] lines =
            {
                "Arma 1: " + slot1,
                "Arma 2: " + slot2,
                "Municao reserva: " + ammoReserve,
                "Kits medicos: " + medkits + "  (botao CURAR)",
                "Colete: " + Mathf.CeilToInt(playerArmor) + " / 50",
                "Paredes: " + coverWalls + "  (botao PAREDE)",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                DrawShadowText(new Rect(panel.x + 28f, panel.y + 62f + i * 34f,
                    panel.width - 56f, 32f), lines[i], line);
            }
        }

        void DrawActionButton(Rect rect, string label, Color color, int fontSize)
        {
            DrawCircle(rect.center, rect.width * 0.5f + 5f, new Color(1f, 1f, 1f, 0.28f));
            DrawCircle(rect.center, rect.width * 0.5f, color);
            GUIStyle labelStyle = new GUIStyle(styleCenter) { fontSize = fontSize };
            DrawShadowText(rect, label, labelStyle);
        }
    }
}
