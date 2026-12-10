using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SOTR
{
    [DefaultExecutionOrder(-200)]
    public sealed class MatchManager : MonoBehaviour
    {
        public SOTRAssetAndBalanceConfigSO config;
        public TributeCharacter[] tributes;
        public PlayerTribute player;

        [Header("Match")]
        [SerializeField, Min(0f)] private float countdownDuration = 5f;

        [Header("Arena boundary")]
        [SerializeField] private Vector3 arenaCenter = Vector3.zero;
        [SerializeField, Min(0f)] private float arenaEdgeMargin = 6f;
        [SerializeField, Min(1f)] private float initialSafeRadius = 82f;
        [SerializeField, Min(1f)] private float finalSafeRadius = 16f;
        [SerializeField, Min(0f)] private float zoneShrinkStartDelay = 30f;
        [SerializeField, Min(.1f)] private float zoneShrinkDuration = 55f;
        [SerializeField, Min(0f)] private float zonePullSpeed = 0f;
        [SerializeField, Min(0f)] private float zoneDamagePerSecond = 8f;

        private float currentSafeRadius, shrinkElapsed, drawnRadius;
        private float[] zoneDamageBuffer;
        private LineRenderer zoneLine;
        private Material zoneMaterial;

        public float CurrentSafeRadius => currentSafeRadius > 0 ? currentSafeRadius : initialSafeRadius;
        public float PlaySeconds { get; private set; }
        public static MatchManager Instance { get; private set; }
        public static SOTRAssetAndBalanceConfigSO Config => Instance ? Instance.config : null;
        public Vector3 ArenaCenter => arenaCenter;
        public MatchState State { get; private set; } = MatchState.MainMenu;
        public bool IsPlaying => State == MatchState.Playing;
        public bool CountingDown => State == MatchState.Countdown;
        public bool Finished => State == MatchState.Finished;
        public bool Victory => Finished && player.IsAlive;
        public int Alive { get; private set; }
        public int Kills { get; private set; }
        public int TotalDamageDealt { get; private set; }
        public int Rank { get; private set; }
        public float TimeUntilStart { get; private set; }
        public int CountdownSeconds => Mathf.CeilToInt(TimeUntilStart);
        public bool AcceptsInput => IsPlaying && Time.frameCount != transitionFrame;

        private int transitionFrame;
        private MatchState resumeState;
        private Pose[] starts;
        private ArenaLootSpawner loot;
        private ThirdPersonCameraRig rig;
        private Bounds terrainBounds;
        private bool hasTerrain;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            hasTerrain = TryTerrainBounds(Terrain.activeTerrain, out terrainBounds);
            loot = GetComponent<ArenaLootSpawner>();
            rig = ArenaInterface.Ensure(this);
            starts = new Pose[tributes.Length];
            zoneDamageBuffer = new float[tributes.Length];
            for (int i = 0; i < tributes.Length; i++)
            {
                var actor = tributes[i];
                starts[i] = new Pose(actor.transform.position, actor.transform.rotation);
                actor.GetComponent<TributeStats>().Died += () => Eliminate(actor);
            }
            MainMenu();
        }

        private void Update()
        {
            if (CountingDown || IsPlaying)
            {
                hasTerrain = TryTerrainBounds(Terrain.activeTerrain, out terrainBounds);
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
            {
                if (State == MatchState.Paused) Resume();
                else if (IsPlaying || CountingDown)
                {
                    resumeState = State;
                    Enter(MatchState.Paused);
                }
                return;
            }

            if (IsPlaying)
            {
                AdvanceZone();
                TickZoneDamage(Time.deltaTime);
            }

            if (!CountingDown) return;
            int previous = CountdownSeconds;
            TimeUntilStart = Mathf.Max(0f, TimeUntilStart - Time.deltaTime);
            if (TimeUntilStart <= 0f) StartPlay();
            else if (CountdownSeconds != previous) SpatialAudioManager.Play(SoundCue.CountdownTick, arenaCenter);
        }

        private void Enter(MatchState state)
        {
            // Consume menu clicks and resume keys, but allow input on the exact countdown tick.
            transitionFrame = CountingDown && state == MatchState.Playing ? -1 : Time.frameCount;
            State = state;
            Time.timeScale = state == MatchState.Paused ? 0f : 1f;
            bool locked = CountingDown || IsPlaying;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (zoneLine) zoneLine.enabled = IsPlaying;
            if (rig) rig.SetScenicView(state == MatchState.MainMenu);
        }

        public void Resume()
        {
            if (State == MatchState.Paused) Enter(resumeState);
        }

        public void MainMenu()
        {
            ClearProjectiles();
            loot.HidePickups();
            foreach (var actor in tributes) actor.gameObject.SetActive(false);
            TimeUntilStart = 0f;
            Enter(MatchState.MainMenu);
        }

        public void Restart()
        {
            ClearProjectiles();
            Enter(MatchState.Countdown);
            PlaySeconds = shrinkElapsed = drawnRadius = 0f;
            currentSafeRadius = initialSafeRadius;
            if (zoneDamageBuffer == null || zoneDamageBuffer.Length != tributes.Length)
                zoneDamageBuffer = new float[tributes.Length];
            else
                Array.Clear(zoneDamageBuffer, 0, zoneDamageBuffer.Length);

            EnsureBoundaryWalls();
            Kills = TotalDamageDealt = Rank = 0;
            Alive = tributes.Length;
            TimeUntilStart = countdownDuration;
            for (int i = 0; i < tributes.Length; i++)
            {
                var actor = tributes[i];
                actor.gameObject.SetActive(true);
                actor.enabled = true;
                actor.ResetRound(starts[i], actor == player ? config.playerHP : config.botHP, config.stamina);
            }
            Physics.SyncTransforms();
            loot.ResetPickups(config);
            if (TimeUntilStart > 0f) SpatialAudioManager.Play(SoundCue.CountdownTick, arenaCenter);
            else StartPlay();
        }

        private void StartPlay()
        {
            Enter(MatchState.Playing);
            DrawZone();
            SpatialAudioManager.Play(SoundCue.MatchStartHorn, arenaCenter);
        }

        internal void RecordHit(TributeCharacter attacker, TributeCharacter victim, int damage)
        {
            if (!IsPlaying || attacker != player || victim == player || damage <= 0) return;
            TotalDamageDealt += Mathf.Min(damage, victim.Stats.Health);
            if (damage >= victim.Stats.Health) Kills++;
        }

        private void Eliminate(TributeCharacter actor)
        {
            if (!IsPlaying) return;
            Alive--;
            SpatialAudioManager.Play(SoundCue.CapitolCannon, actor.transform.position);
            if (actor != player)
            {
                var inv = actor.Inventory;
                for (int i = 0; i < 2; i++) { inv.Select(i); inv.Drop(); }
                ArenaLootSpawner.Supply(actor.transform.position + Vector3.left * 0.6f, true, inv.Arrows);
                ArenaLootSpawner.Supply(actor.transform.position + Vector3.right * 0.6f, false, inv.Medkits);
                actor.enabled = false;
            }
            if (actor != player && Alive > 1) return;
            Rank = actor == player ? Alive + 1 : 1;
            foreach (var tribute in tributes) tribute.enabled = false;
            ClearProjectiles();
            Enter(MatchState.Finished);
            if (Victory) SpatialAudioManager.Play(SoundCue.VictoryFanfare, player.transform.position);
        }

        private void ClearProjectiles()
        {
            foreach (var shot in new List<BallisticProjectile>(BallisticProjectile.Flying))
            {
                if (shot.gameObject.scene != gameObject.scene) continue;
                shot.gameObject.SetActive(false);
                Destroy(shot.gameObject);
            }
        }

        private bool TryTerrainBounds(Terrain active, out Bounds bounds)
        {
            bounds = default;
            if (!active || !active.terrainData) return false;
            Vector3 size = active.terrainData.size;
            Vector3 center = active.transform.position + size * .5f;
            size.x = Mathf.Max(0f, size.x - 2f * arenaEdgeMargin);
            size.z = Mathf.Max(0f, size.z - 2f * arenaEdgeMargin);
            bounds = new Bounds(center, size);
            return true;
        }

        public Transform EnsureBoundaryWalls()
        {
            const int segments = 16;
            var ring = transform.Find("ArenaBoundaryWalls");
            if (!ring)
            {
                ring = new GameObject("ArenaBoundaryWalls").transform;
                ring.SetParent(transform, false);
            }
            ring.SetPositionAndRotation(arenaCenter, Quaternion.identity);
            var terrain = Terrain.activeTerrain;
            float floor = terrain ? terrain.transform.position.y : arenaCenter.y;
            float height = terrain && terrain.terrainData ? terrain.terrainData.size.y : 0f;
            float width = 2f * initialSafeRadius * Mathf.Tan(Mathf.PI / segments) + 1f;
            for (int i = 0; i < segments; i++)
            {
                string segmentName = $"Wall {i + 1:00}";
                var wall = ring.Find(segmentName);
                if (!wall)
                {
                    wall = new GameObject(segmentName).transform;
                    wall.SetParent(ring, false);
                }
                Quaternion rotation = Quaternion.Euler(0, i * 360f / segments, 0);
                Vector3 position = arenaCenter + rotation * Vector3.forward * (initialSafeRadius + .5f);
                position.y = floor + height * .5f;
                wall.SetPositionAndRotation(position, rotation);
                var box = wall.GetComponent<BoxCollider>();
                if (!box) box = wall.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(width, height + 80f, 1f);
                box.enabled = true;
                box.isTrigger = false;
                wall.gameObject.SetActive(true);
            }
            ring.gameObject.SetActive(true);
            return ring;
        }

        private void AdvanceZone()
        {
            float before = PlaySeconds;
            PlaySeconds += Time.deltaTime;
            float elapsed = PlaySeconds - Mathf.Max(before, zoneShrinkStartDelay);
            if (elapsed <= 0f) return;
            shrinkElapsed += elapsed * (Alive <= 5 ? 2f : 1f);
            currentSafeRadius = Mathf.Lerp(initialSafeRadius, Mathf.Min(initialSafeRadius, finalSafeRadius),
                shrinkElapsed / Mathf.Max(.1f, zoneShrinkDuration));
            if (Mathf.Abs(currentSafeRadius - drawnRadius) >= .05f ||
                (shrinkElapsed >= zoneShrinkDuration && currentSafeRadius != drawnRadius)) DrawZone();
        }

        private void TickZoneDamage(float dt)
        {
            if (zoneDamagePerSecond <= 0f || dt <= 0f || tributes == null) return;
            if (zoneDamageBuffer == null || zoneDamageBuffer.Length != tributes.Length)
                zoneDamageBuffer = new float[tributes.Length];

            float safeRadius = CurrentSafeRadius;
            for (int i = 0; i < tributes.Length; i++)
            {
                if (!IsPlaying) break;
                var actor = tributes[i];
                if (!actor || !actor.gameObject.activeInHierarchy)
                {
                    zoneDamageBuffer[i] = 0f;
                    continue;
                }

                var stats = actor.Stats;
                if (!stats || !stats.IsAlive)
                {
                    zoneDamageBuffer[i] = 0f;
                    continue;
                }

                float outside = Inward(actor.transform.position).magnitude - safeRadius;
                if (outside <= 0.05f)
                {
                    zoneDamageBuffer[i] = 0f;
                    continue;
                }

                zoneDamageBuffer[i] += zoneDamagePerSecond * dt;
                int dmg = Mathf.FloorToInt(zoneDamageBuffer[i]);
                if (dmg > 0)
                {
                    zoneDamageBuffer[i] -= dmg;
                    stats.Damage(dmg);
                }
            }
        }

        private void DrawZone()
        {
            if (!zoneLine)
            {
                zoneLine = new GameObject("Safe Zone").AddComponent<LineRenderer>();
                zoneLine.transform.SetParent(transform, false);
                zoneLine.useWorldSpace = true;
                zoneLine.loop = true;
                zoneLine.widthMultiplier = .14f;
                zoneLine.positionCount = 256;
                zoneMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                zoneMaterial.color = new Color(.38f, .87f, .95f);
                zoneLine.sharedMaterial = zoneMaterial;
                zoneLine.generateLightingData = true;
                zoneLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var terrain = Terrain.activeTerrain;
            drawnRadius = CurrentSafeRadius;
            for (int i = 0; i < zoneLine.positionCount; i++)
            {
                Vector3 point = arenaCenter + Quaternion.Euler(0, i * 360f / zoneLine.positionCount, 0)
                    * Vector3.forward * drawnRadius;
                if (terrain && terrain.terrainData) point.y = terrain.transform.position.y + terrain.SampleHeight(point);
                zoneLine.SetPosition(i, point + Vector3.up * .25f);
            }
        }

        public Vector3 Inward(Vector3 point)
        {
            return new Vector3(arenaCenter.x - point.x, 0f, arenaCenter.z - point.z);
        }

        public Vector3 ZonePull(Vector3 position, float dt)
        {
            if (zonePullSpeed <= 0f) return Vector3.zero;
            var inward = Inward(position);
            float excess = inward.magnitude - CurrentSafeRadius;
            return excess > 0f ? inward.normalized * Mathf.Min(excess, zonePullSpeed * dt) : Vector3.zero;
        }

        public Vector3 ClampPosition(Vector3 point, float radiusFraction = 1f)
        {
            float radius = radiusFraction < 1f ? CurrentSafeRadius * radiusFraction : initialSafeRadius;
            Vector3 center = new Vector3(arenaCenter.x, point.y, arenaCenter.z);
            point = center + Vector3.ClampMagnitude(point - center, radius);
            if (hasTerrain)
            {
                point.x = Mathf.Clamp(point.x, terrainBounds.min.x, terrainBounds.max.x);
                point.z = Mathf.Clamp(point.z, terrainBounds.min.z, terrainBounds.max.z);
            }
            return point;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, .76f, .18f);
            DrawRing(initialSafeRadius);
            Gizmos.color = Color.cyan;
            DrawRing(CurrentSafeRadius);
        }

        private void DrawRing(float distance)
        {
            Vector3 radius = Vector3.forward * distance;
            Vector3 last = arenaCenter + radius;
            for (int i = 1; i <= 96; i++)
            {
                Vector3 next = arenaCenter + Quaternion.Euler(0, i * 360f / 96, 0) * radius;
                Gizmos.DrawLine(last, next);
                last = next;
            }
        }

        private void OnDestroy()
        {
            if (zoneMaterial) Destroy(zoneMaterial);
            if (Instance != this) return;
            Time.timeScale = 1f;
            if (rig) rig.SetScenicView(false);
            Instance = null;
        }
    }
}
