using UnityEngine;
using UnityEngine.UI;
using static SOTR.ArenaUILayout;

namespace SOTR
{
    public sealed class GameHUDController : MonoBehaviour
    {
        [SerializeField, HideInInspector] private bool iconLayoutBuilt;
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel, inGameHUDPanel, pauseMenuPanel, matchResultPanel;
        [Header("Main menu")]
        [SerializeField] private Button startButton;
        [Header("Player")]
        [SerializeField] private Image healthFill, staminaFill, medicineFill;
        [SerializeField] private Text healthText, staminaText, survivors;
        [SerializeField] private RectTransform controlHintsGroup;
        [Header("Inventory slots")]
        [SerializeField] private InventoryIconSlot firstSlot, secondSlot, medkitBadge, arrowBadge;
        [Header("Item icons")]
        [SerializeField] private Sprite fistSprite, daggerSprite, tridentSprite, axeSprite, bowSprite, arrowSprite, medkitSprite;
        [Header("Aiming and interaction")]
        [SerializeField] private Text pickupPrompt, hitmarker;
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private Image[] reticle;
        [SerializeField] private Color lockedColor = Color.red;
        [SerializeField] private Color selectedColor = new Color(1f, .81f, .43f);
        [Header("Pause")]
        [SerializeField] private Button resumeButton, muteButton, pauseRestartButton, pauseHomeButton;
        [SerializeField] private Image medicineTrack;
        private static readonly Color HealingGreen = new Color(.22f, .85f, .38f, 1f);
        [SerializeField] private Text muteLabel;
        [Header("Results")]
        [SerializeField] private Text resultHeader, rankText, killsText, damageText;
        [SerializeField] private Button resultRestartButton, resultHomeButton;

        private static Font displayFont;
        private MatchManager match;
        private SpatialAudioManager sound;
        private MatchState? displayedState;
        private Color[] reticleColors;
        private PickupItemBase promptedItem;
        private Vector3 reticleScale;
        private string hitCaption;

        public static Font DisplayFont
        {
            get
            {
                if (!displayFont)
                    displayFont = Font.CreateDynamicFontFromOSFont(new[]{"Leelawadee UI","Tahoma","Noto Sans Thai","Arial"},18);
                return displayFont ? displayFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        internal static void ApplyFont(Text label)
        {
            if (label && (!label.font || label.font == Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")) && DisplayFont)
                label.font = DisplayFont;
        }

        internal void EnsureHierarchy()
        {
            if (iconLayoutBuilt && Application.isPlaying)
            {
                if (pauseMenuPanel && pauseMenuPanel.transform.Find("Pause Card/Mouse Sensitivity"))
                    UpdatePauseLayout(pauseMenuPanel.transform.Find("Pause Card"));
                if (!medicineTrack && medicineFill) BuildMedicineBar(medicineFill.transform.parent);
                return;
            }
            mainMenuPanel = Panel(transform, "MainMenuPanel", true);
            inGameHUDPanel = Panel(transform, "InGameHUDPanel", false);
            pauseMenuPanel = Panel(transform, "PauseMenuPanel", false);
            matchResultPanel = Panel(transform, "MatchResultPanel", false);
            if (!mainMenuPanel || !inGameHUDPanel || !pauseMenuPanel || !matchResultPanel) return;
            var title = Box(mainMenuPanel.transform, "Title Card", 365, 0, 610, 420, Ink, new Vector2(0, .5f)).transform;
            Box(title, "Gold Rule", 0, 165, 420, 3, Gold);
            var heading = Label(title, "Title", "ARENA OF DAWN", 0, 76, 580, 140, 58, Gold);
            if (heading && heading.fontSize == 104) heading.fontSize = 58;
            Label(title, "Subtitle", "Sunrise on the Reaping", 0, -13, 540, 64, 36, Paper);
            startButton = Action(title, "Start", "Start Game", -116, true);
            BuildHUD(inGameHUDPanel.transform);

            var pause = Box(pauseMenuPanel.transform, "Pause Card", 0, 0, 560, 690, Ink).transform;
            Label(pause, "Title", "Paused", 0, 265, 500, 82, 54, Gold);
            resumeButton = Action(pause, "Resume", "Resume", 164, true);
            muteButton = Action(pause, "Mute", "Mute Audio", -62);
            muteLabel = muteButton ? muteButton.GetComponentInChildren<Text>(true) : null;
            pauseRestartButton = Action(pause, "Restart", "Restart", -152);
            pauseHomeButton = Action(pause, "Home", "Main Menu", -242);
            UpdatePauseLayout(pause);

            var result = Box(matchResultPanel.transform, "Result Card", 0, 0, 580, 650, Ink).transform;
            resultHeader = Label(result, "Result Header", "Victory", 0, 232, 550, 108, 62, Gold);
            Box(result, "Gold Rule", 0, 162, 420, 2, Gold);
            rankText = Label(result, "Placement", "Rank: #1 / 11", 0, 100, 510, 66, 38, Paper);
            killsText = Label(result, "Kills", "Kills: 0", 0, 26, 510, 66, 32, Paper);
            damageText = Label(result, "Damage", "Damage: 0", 0, -42, 510, 66, 32, Paper);
            resultRestartButton = Action(result, "Restart", "Play Again", -144, true);
            resultHomeButton = Action(result, "Home", "Main Menu", -234);
            iconLayoutBuilt = true;
            PreviewInventory();
        }

        private void UpdatePauseLayout(Transform card)
        {
            if (!card) return;
            foreach (string childName in new[] { "Sensitivity Label", "Mouse Sensitivity" })
            {
                var old = card.Find(childName);
                if (!old) continue;
                old.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            var buttons = new[] { resumeButton, muteButton, pauseRestartButton, pauseHomeButton };
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i] && buttons[i].transform is RectTransform rect)
                    rect.anchoredPosition = new Vector2(0f, 140f - i * 120f);
        }

        private void BuildMedicineBar(Transform panel)
        {
            medicineTrack = Box(panel, "Medicine Track", 0, -148, 288, 14, Ink);
            if (!medicineTrack) return;
            if (!medicineFill) medicineFill = Box(medicineTrack.transform, "Medicine Progress", 0, 0, 0, 0, HealingGreen);
            if (!medicineFill) return;
            var fill = medicineFill.rectTransform;
            fill.SetParent(medicineTrack.transform, false);
            fill.localScale = Vector3.one;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.up;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            medicineFill.color = HealingGreen;
            medicineTrack.gameObject.SetActive(false);
        }

        private void BuildHUD(Transform panel)
        {
            healthFill = Bar(panel, "HP", -56, new Color(.63f, .15f, .16f), out healthText);
            staminaFill = Bar(panel, "Stamina", -104, new Color(.13f, .48f, .33f), out staminaText);
            if (!controlHintsGroup) controlHintsGroup = ControlHints(panel);
            firstSlot = InventoryIconSlot.Build(panel, "Weapon Slot 1", -94, "1", true);
            secondSlot = InventoryIconSlot.Build(panel, "Weapon Slot 2", 94, "2", true);
            medkitBadge = InventoryIconSlot.Build(panel, "Medkits", -271, "[Q]", false);
            arrowBadge = InventoryIconSlot.Build(panel, "Arrows", 271, "", false);
            survivors = Counter(panel, "Survivors", 0, -56, new Vector2(.5f, 1));
            if (survivors) survivors.text = "Alive: 11 / 11";
            pickupPrompt = Label(panel, "Pickup Prompt", "[E] Pick up Dagger", 0, -98, 540, 60, 34, Gold);
            if (pickupPrompt) ArenaInterface.EnsureComponent<Outline>(pickupPrompt.gameObject);
            BuildMedicineBar(panel);
            crosshair = Box(panel, "Crosshair", 0, 0, 36, 36, Color.clear).rectTransform;
            if (!crosshair) return;
            reticle = new[]
            {
                Box(crosshair, "Left", -13, 0, 10, 3, Color.white),
                Box(crosshair, "Right", 13, 0, 10, 3, Color.white),
                Box(crosshair, "Top", 0, 13, 3, 10, Color.white),
                Box(crosshair, "Bottom", 0, -13, 3, 10, Color.white)
            };
            hitmarker = Label(panel, "Hitmarker", "×", 0, 0, 80, 80, 46, Gold);
        }

        private void Start()
        {
            match = MatchManager.Instance;
            if (!match) return;
            sound = match.GetComponent<SpatialAudioManager>();
            foreach (var label in GetComponentsInChildren<Text>(true)) ApplyFont(label);
            if (startButton) startButton.onClick.AddListener(match.Restart);
            if (resumeButton) resumeButton.onClick.AddListener(match.Resume);
            if (pauseRestartButton) pauseRestartButton.onClick.AddListener(match.Restart);
            if (resultRestartButton) resultRestartButton.onClick.AddListener(match.Restart);
            if (pauseHomeButton) pauseHomeButton.onClick.AddListener(match.MainMenu);
            if (resultHomeButton) resultHomeButton.onClick.AddListener(match.MainMenu);
            if (muteButton && sound) muteButton.onClick.AddListener(sound.ToggleMute);
            if (pickupPrompt) pickupPrompt.text = "";
            if (hitmarker) hitCaption = hitmarker.text;
            if (crosshair) reticleScale = crosshair.localScale;
            reticleColors = new Color[reticle?.Length ?? 0];
            for (int i = 0; i < reticleColors.Length; i++)
                if (reticle[i]) reticleColors[i] = reticle[i].color;
            RefreshPanels();
        }

        private void RefreshPanels()
        {
            displayedState = match.State;
            if (mainMenuPanel) mainMenuPanel.SetActive(match.State == MatchState.MainMenu);
            if (inGameHUDPanel) inGameHUDPanel.SetActive(match.IsPlaying || match.CountingDown);
            if (pauseMenuPanel) pauseMenuPanel.SetActive(match.State == MatchState.Paused);
            if (matchResultPanel) matchResultPanel.SetActive(match.Finished);
            if (!match.Finished) return;
            if (resultHeader) resultHeader.text = match.Victory ? "Victory" : "Dead";
            if (rankText) rankText.text = $"Rank: #{match.Rank} / {match.tributes.Length}";
            if (killsText) killsText.text = $"Kills: {match.Kills}";
            if (damageText) damageText.text = $"Damage: {match.TotalDamageDealt}";
        }

        public void BindItemIcons(Sprite fist, Sprite dagger, Sprite trident, Sprite axe, Sprite bow,
            Sprite arrow, Sprite medkit)
        {
            fistSprite = fist;
            daggerSprite = dagger;
            tridentSprite = trident;
            axeSprite = axe;
            bowSprite = bow;
            arrowSprite = arrow;
            medkitSprite = medkit;
            PreviewInventory();
        }

        private void PreviewInventory()
        {
            ShowWeapon(firstSlot, null, true);
            ShowWeapon(secondSlot, null, false);
            ShowSupplies(0, 0);
        }

        private void ShowWeapon(InventoryIconSlot slot, WeaponBase weapon, bool active)
        {
            if (!slot) return;
            var sprite = weapon switch
            {
                DaggerWeapon _ => daggerSprite,
                TridentWeapon _ => tridentSprite,
                AxeWeapon _ => axeSprite,
                BowWeapon _ => bowSprite,
                _ => fistSprite
            };
            bool fist = weapon == null || weapon is UnarmedFist;
            string label = fist ? "Fist" : !sprite && weapon.Config ? weapon.Config.Kind.ToString() : "";
            string amount = weapon is AxeWeapon ? $"x{weapon.StackCount}" : "";
            slot.Display(sprite, label, amount, fist, active ? selectedColor : (Color?)null);
        }

        private void ShowSupplies(int medkits, int arrows)
        {
            if (medkitBadge) medkitBadge.Display(medkitSprite, "Medkit", medkits.ToString(), false, null);
            if (arrowBadge) arrowBadge.Display(arrowSprite, "Arrows", arrows.ToString(), false, null);
        }

        private void UpdatePrompt(PlayerTribute player)
        {
            if (!pickupPrompt) return;
            PickupItemBase nearest = null;
            float best = float.PositiveInfinity;
            foreach (var item in PickupItemBase.Available)
            {
                if (!item || !item.CanInteract(player)) continue;
                float distance = (item.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = item;
                best = distance;
            }
            if (ReferenceEquals(nearest, promptedItem)) return;
            promptedItem = nearest;
            pickupPrompt.text = nearest ? PickupCaption.For(nearest) : "";
        }

        private void LateUpdate()
        {
            if (!match) return;
            if (displayedState != match.State) RefreshPanels();
            if (match.State == MatchState.Paused && muteLabel && sound)
                muteLabel.text = sound.Muted ? "Unmute Audio" : "Mute Audio";
            if (!match.IsPlaying && !match.CountingDown) return;
            var player = match.player;
            var stats = player.Stats;
            var inventory = player.Inventory;
            if (healthFill) healthFill.rectTransform.anchorMax = new Vector2((float)stats.Health / stats.HealthLimit, 1);
            if (staminaFill) staminaFill.rectTransform.anchorMax = new Vector2(stats.Stamina / stats.StaminaLimit, 1);
            if (healthText) healthText.text = $"HP   {stats.Health} / {stats.HealthLimit}";
            if (staminaText) staminaText.text = $"Stamina   {stats.Stamina:0} / {stats.StaminaLimit:0}";
            if (survivors) survivors.text = $"Alive: {match.Alive} / {match.tributes.Length}";
            ShowWeapon(firstSlot, inventory.InSlot(0), inventory.ActiveSlot == 0);
            ShowWeapon(secondSlot, inventory.InSlot(1), inventory.ActiveSlot == 1);
            ShowSupplies(inventory.Medkits, inventory.Arrows);
            if (medicineTrack) medicineTrack.gameObject.SetActive(player.IsUsingMedicine && medicineFill);
            if (medicineFill && player.IsUsingMedicine)
                medicineFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(player.MedicineProgress), 1f);
            if (crosshair) crosshair.localScale = reticleScale * (player.IsAiming ? .64f : 1f);
            for (int i = 0; i < reticleColors.Length && reticle != null && i < reticle.Length; i++)
                if (reticle[i]) reticle[i].color = player.HasMeleeLock ? lockedColor : reticleColors[i];
            if (hitmarker) hitmarker.text = Time.time - player.LastHitTime < .2f ? hitCaption : "";
            UpdatePrompt(player);
        }
    }
}
