using System.Collections.Generic;
using SlotMachine.Core;
using SlotMachine.Reels;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    /// <summary>
    /// Builds the entire slot-machine interface in code (Canvas, panels,
    /// buttons, labels) and wires it to a <see cref="GameManager"/>.
    /// Building the UI at runtime keeps the scene file trivial — a single
    /// bootstrap object — while still giving a clean, maintainable layout.
    /// </summary>
    public sealed class SlotMachineUI : MonoBehaviour
    {
        // ---- Layout constants (reference resolution 1920x1080). ----
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float ReelCellSize = 150f;
        private const float ReelSpacing = 24f;

        private static readonly Color BackgroundColor = new Color(0.07f, 0.07f, 0.14f);
        private static readonly Color PanelColor = new Color(0.13f, 0.13f, 0.24f);
        private static readonly Color AccentColor = new Color(0.15f, 0.75f, 0.45f);

        private GameManager _gameManager;
        private readonly List<Reel> _reels = new List<Reel>();
        private Font _font;

        private Text _balanceLabel;
        private Text _betLabel;
        private Text _freeSpinsLabel;
        private Text _messageLabel;
        private Button _spinButton;
        private Text _spinButtonLabel;

        private void Awake()
        {
            _font = LoadFont();
        }

        /// <summary>
        /// Entry point called by <see cref="Bootstrap"/>: wires the manager and
        /// constructs the interface.
        /// </summary>
        public void Setup(GameManager gameManager)
        {
            _gameManager = gameManager;
            BuildCanvas();
            SubscribeToGameEvents();
            UpdateSpinButton();
        }

        // ==================================================================
        //  UI construction
        // ==================================================================

        private void BuildCanvas()
        {
            // --- Canvas ---
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // --- Background ---
            var background = CreateImage(canvasGo.transform, "Background", BackgroundColor);
            Stretch(background.rectTransform);

            // --- Title ---
            var title = CreateText(canvasGo.transform, "Title", "★  SLOT MACHINE  ★", 72, FontStyle.Bold, Color.white);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -40f);
            titleRect.sizeDelta = new Vector2(ReferenceWidth * 0.9f, 100f);

            // --- Funds panel (balance / bet / free spins). ---
            var fundsPanel = CreatePanel(canvasGo.transform, "FundsPanel", new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1400f, 110f));
            _balanceLabel = CreateChildText(fundsPanel.transform, "Balance", "", 40);
            _betLabel = CreateChildText(fundsPanel.transform, "Bet", "", 40);
            _freeSpinsLabel = CreateChildText(fundsPanel.transform, "FreeSpins", "", 40);
            LayoutFundsPanel(fundsPanel.transform);

            // --- Reel machine panel. ---
            float reelRowWidth = GameManager.ReelCount * ReelCellSize + (GameManager.ReelCount - 1) * ReelSpacing;
            var machinePanel = CreatePanel(canvasGo.transform, "MachinePanel", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(reelRowWidth + 220f, ReelCellSize + 130f));
            var reelRow = CreateRect(machinePanel.transform, "ReelRow", new Vector2(reelRowWidth, ReelCellSize));
            Center(reelRow, machinePanel.transform);
            reelRow.anchoredPosition = new Vector2(0f, 10f);

            // --- Result message (sits in the gap below the machine). ---
            _messageLabel = CreateText(canvasGo.transform, "Message", "PLACE YOUR BET AND SPIN!", 44, FontStyle.Bold, Color.white);
            var messageRect = _messageLabel.rectTransform;
            messageRect.anchorMin = new Vector2(0.5f, 0.5f);
            messageRect.anchorMax = new Vector2(0.5f, 0.5f);
            messageRect.pivot = new Vector2(0.5f, 0.5f);
            messageRect.anchoredPosition = new Vector2(0f, -90f);
            messageRect.sizeDelta = new Vector2(ReferenceWidth * 0.9f, 40f);

            // --- Controls row: reset, bet down, spin, bet up. ---
            float controlY = -420f;
            CreateButton(canvasGo.transform, "ResetButton", "RESET", new Vector2(-700f, controlY), new Vector2(200f, 110f), () => _gameManager.ResetBalance(), PanelColor);
            CreateBetButton(canvasGo.transform, "BetDown", "BET -", new Vector2(-380f, controlY), () => _gameManager.CycleBet(-1));
            _spinButton = CreateButton(canvasGo.transform, "SpinButton", "SPIN", new Vector2(0f, controlY), new Vector2(380f, 120f), OnSpinClicked, AccentColor);
            _spinButtonLabel = _spinButton.GetComponentInChildren<Text>();
            CreateBetButton(canvasGo.transform, "BetUp", "BET +", new Vector2(380f, controlY), () => _gameManager.CycleBet(1));

            BuildReels(reelRow);
            RefreshFundsLabels();
        }

        /// <summary>Creates the three reels inside the reel row.</summary>
        private void BuildReels(RectTransform reelRow)
        {
            var rng = new GameRng(); // Visual filler symbols; outcomes come from GameManager.
            float startX = -(GameManager.ReelCount * ReelCellSize + (GameManager.ReelCount - 1) * ReelSpacing) * 0.5f + ReelCellSize * 0.5f;

            for (int i = 0; i < GameManager.ReelCount; i++)
            {
                var reelGo = new GameObject($"Reel_{i}", typeof(RectTransform), typeof(Reel));
                var reelRect = (RectTransform)reelGo.transform;
                reelRect.SetParent(reelRow, false);
                reelRect.anchorMin = new Vector2(0.5f, 0.5f);
                reelRect.anchorMax = new Vector2(0.5f, 0.5f);
                reelRect.pivot = new Vector2(0.5f, 0.5f);
                reelRect.sizeDelta = new Vector2(ReelCellSize, ReelCellSize);
                reelRect.anchoredPosition = new Vector2(startX + i * (ReelCellSize + ReelSpacing), 0f);

                // Decorative frame behind each reel viewport.
                var frame = CreateImage(reelGo.transform, "Frame", PanelColor);
                var frameRect = frame.rectTransform;
                frameRect.anchorMin = new Vector2(0.5f, 0.5f);
                frameRect.anchorMax = new Vector2(0.5f, 0.5f);
                frameRect.pivot = new Vector2(0.5f, 0.5f);
                frameRect.sizeDelta = new Vector2(ReelCellSize + 16f, ReelCellSize + 16f);
                frame.transform.SetAsFirstSibling();

                var reel = reelGo.GetComponent<Reel>();
                reel.Initialize(rng, _font, ReelCellSize);
                _reels.Add(reel);
            }
        }

        // ==================================================================
        //  Game flow
        // ==================================================================

        private void OnSpinClicked()
        {
            if (!_gameManager.TryStartSpin(out SpinOutcome outcome))
            {
                SetMessage("NOT ENOUGH CREDITS — PRESS RESET", Color.red);
                return;
            }

            UpdateSpinButton();
            SetMessage("GOOD LUCK!", Color.white);

            int stoppedCount = 0;
            for (int i = 0; i < _reels.Count; i++)
            {
                int reelIndex = i; // Capture for the lambda.
                _reels[i].Spin(
                    outcome.Symbols[i],
                    startDelay: reelIndex * 0.18f,   // Staggered reel starts.
                    duration: 1.4f + reelIndex * 0.15f, // Later reels spin slightly longer.
                    onComplete: () =>
                    {
                        stoppedCount++;
                        if (stoppedCount == _reels.Count)
                        {
                            _gameManager.CompleteSpin();
                            SetMessage(outcome.ToString(), GetMessageColor(outcome));
                        }
                    });
            }
        }

        private void SubscribeToGameEvents()
        {
            _gameManager.FundsChanged += OnFundsChanged;
            _gameManager.FreeSpinsChanged += OnFreeSpinsChanged;
            // SpinSettled is informational; the message is set in OnSpinClicked.
        }

        /// <summary>
        /// Keeps the spin button's enabled state and label in sync with the
        /// game state: disabled while spinning or when the player can afford
        /// neither the bet nor a free spin.
        /// </summary>
        private void UpdateSpinButton()
        {
            bool canAfford = _gameManager.Balance >= _gameManager.Bet
                          || _gameManager.FreeSpinsRemaining > 0;
            _spinButton.interactable = !_gameManager.IsBusy && canAfford;
            _spinButtonLabel.text = _gameManager.IsBusy ? "SPINNING..." : "SPIN";
        }

        private void OnFundsChanged(int balance, int bet)
        {
            RefreshFundsLabels();
            UpdateSpinButton();
        }

        private void OnFreeSpinsChanged(int remaining)
        {
            _freeSpinsLabel.text = remaining > 0 ? $"FREE SPINS: {remaining}" : "";
            UpdateSpinButton();
        }

        private void RefreshFundsLabels()
        {
            _balanceLabel.text = $"CREDITS: {_gameManager.Balance}";
            _betLabel.text = $"BET: {_gameManager.Bet}";
            _freeSpinsLabel.text = _gameManager.FreeSpinsRemaining > 0
                ? $"FREE SPINS: {_gameManager.FreeSpinsRemaining}"
                : "";
        }

        // ==================================================================
        //  UI helpers
        // ==================================================================

        private void SetMessage(string text, Color color)
        {
            _messageLabel.text = text;
            _messageLabel.color = color;
        }

        private static Color GetMessageColor(SpinOutcome outcome)
        {
            if (outcome.TriggeredBonus)
            {
                return new Color(1f, 0.6f, 0.1f); // Gold for bonus.
            }
            return outcome.Payout > 0 ? AccentColor : new Color(0.75f, 0.75f, 0.80f);
        }

        private void LayoutFundsPanel(Transform panel)
        {
            // Three evenly spaced labels centred inside the panel.
            Text[] labels = { _balanceLabel, _betLabel, _freeSpinsLabel };
            for (int i = 0; i < labels.Length; i++)
            {
                var rect = labels[i].rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(-400f + i * 400f, 0f);
                rect.sizeDelta = new Vector2(380f, 90f);
            }
        }

        private Font LoadFont()
        {
            // Prefer the modern built-in font; fall back for older Unity versions.
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        // ---- Primitive UI factory methods ----

        private static RectTransform CreateRect(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = CreateImage(parent, name, PanelColor);
            var rect = image.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private Text CreateChildText(Transform parent, string name, string content, int fontSize)
        {
            return CreateText(parent, name, content, fontSize, FontStyle.Bold, Color.white);
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick, Color color)
        {
            var image = CreateImage(parent, name, color);
            var rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            var text = CreateText(image.transform, "Label", label, 44, FontStyle.Bold, Color.white);
            Stretch(text.rectTransform);
            return button;
        }

        private void CreateBetButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            CreateButton(parent, name, label, position, new Vector2(120f, 120f), onClick, PanelColor);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Center(RectTransform rect, Transform parent)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
