using System.Collections;
using System.Collections.Generic;
using SlotMachine.Audio;
using SlotMachine.Core;
using SlotMachine.Reels;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    /// <summary>
    /// Builds the entire slot-machine interface in code (Canvas, panels,
    /// buttons, labels) and wires it to a <see cref="GameManager"/>.
    /// The layout mirrors the single-file web version: gold title, stat cards,
    /// framed reels, message line, control row, and a pay-table strip.
    /// </summary>
    public sealed class SlotMachineUI : MonoBehaviour
    {
        // ---- Layout constants (reference resolution 1920x1080). ----
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float ReelCellSize = 140f;
        private const float ReelSpacing = 22f;

        // ---- Palette matching the web version ----
        private static readonly Color BackgroundColor = new Color(0.043f, 0.043f, 0.094f);   // #0b0b18
        private static readonly Color CardColor = new Color(0.09f, 0.09f, 0.18f);          // #17172e
        private static readonly Color FrameColor = new Color(0.063f, 0.063f, 0.14f);        // #101024
        private static readonly Color BorderColor = new Color(0.23f, 0.23f, 0.43f);         // #3a3a6e
        private static readonly Color SpinGreen = new Color(0.15f, 0.68f, 0.38f);           // #27ae60
        private static readonly Color BetBlue = new Color(0.23f, 0.23f, 0.43f);             // #3a3a6e
        private static readonly Color ResetGray = new Color(0.27f, 0.27f, 0.37f);           // #44445e
        private static readonly Color TitleGold = new Color(1f, 0.84f, 0.29f);              // #ffd54a
        private static readonly Color CaptionGray = new Color(0.56f, 0.56f, 0.82f);         // #8f8fd0
        private static readonly Color PaytableText = new Color(0.81f, 0.81f, 0.91f);        // #cfcfe8

        private GameManager _gameManager;
        private readonly List<Reel> _reels = new List<Reel>();
        private Font _font;
        private SoundManager _sfx;

        private Text _balanceLabel;
        private Text _betLabel;
        private Text _freeSpinsLabel;
        private GameObject _freeSpinsCard;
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

            // Sound effects are synthesized at runtime — no audio assets needed.
            var sfxGo = new GameObject("SoundManager");
            _sfx = sfxGo.AddComponent<SoundManager>();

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
            var title = CreateText(canvasGo.transform, "Title", "★  SLOT MACHINE  ★", 64, FontStyle.Bold, TitleGold);
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -55f);
            titleRect.sizeDelta = new Vector2(ReferenceWidth * 0.9f, 90f);
            // Soft glow under the gold title, like the web version's text-shadow.
            var titleShadow = title.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(1f, 0.84f, 0.29f, 0.35f);
            titleShadow.effectDistance = new Vector2(0f, -3f);

            // --- Stat cards: credits / bet / free spins ---
            BuildStatCards(canvasGo.transform);

            // --- Reel row (no backing panel — each reel has its own frame,
            //     exactly like the web version). ---
            float reelRowWidth = GameManager.ReelCount * ReelCellSize + (GameManager.ReelCount - 1) * ReelSpacing;
            var reelRow = CreateRect(canvasGo.transform, "ReelRow", new Vector2(reelRowWidth, ReelCellSize + 30f));
            reelRow.anchorMin = new Vector2(0.5f, 1f);
            reelRow.anchorMax = new Vector2(0.5f, 1f);
            reelRow.pivot = new Vector2(0.5f, 1f);
            reelRow.anchoredPosition = new Vector2(0f, -335f);

            // --- Result message (sits in the gap below the machine). ---
            _messageLabel = CreateText(canvasGo.transform, "Message", "PLACE YOUR BET AND SPIN!", 34, FontStyle.Bold, Color.white);
            var messageRect = _messageLabel.rectTransform;
            messageRect.anchorMin = new Vector2(0.5f, 0.5f);
            messageRect.anchorMax = new Vector2(0.5f, 0.5f);
            messageRect.pivot = new Vector2(0.5f, 0.5f);
            messageRect.anchoredPosition = new Vector2(0f, -35f);
            messageRect.sizeDelta = new Vector2(ReferenceWidth * 0.9f, 44f);

            // --- Controls row: reset, bet down, spin, bet up. ---
            float controlY = -165f;
            CreateButton(canvasGo.transform, "ResetButton", "RESET", new Vector2(-700f, controlY), new Vector2(200f, 104f), () => _gameManager.ResetBalance(), ResetGray);
            CreateBetButton(canvasGo.transform, "BetDown", "BET −", new Vector2(-380f, controlY), () => _gameManager.CycleBet(-1));
            // Dark "3D" slab behind the SPIN button, like the web box-shadow.
            var spinShadow = CreateImage(canvasGo.transform, "SpinShadow", new Color(0.08f, 0.32f, 0.18f));
            var spinShadowRect = spinShadow.rectTransform;
            spinShadowRect.anchorMin = new Vector2(0.5f, 0.5f);
            spinShadowRect.anchorMax = new Vector2(0.5f, 0.5f);
            spinShadowRect.pivot = new Vector2(0.5f, 0.5f);
            spinShadowRect.anchoredPosition = new Vector2(0f, controlY - 10f);
            spinShadowRect.sizeDelta = new Vector2(396f, 124f);

            _spinButton = CreateButton(canvasGo.transform, "SpinButton", "SPIN", new Vector2(0f, controlY), new Vector2(380f, 116f), OnSpinClicked, SpinGreen);
            _spinButtonLabel = _spinButton.GetComponentInChildren<Text>();
            _spinButtonLabel.fontSize = 30;
            CreateBetButton(canvasGo.transform, "BetUp", "BET +", new Vector2(380f, controlY), () => _gameManager.CycleBet(1));

            // --- Pay-table strip along the bottom. ---
            BuildPaytable(canvasGo.transform);

            BuildReels(reelRow);
            RefreshFundsLabels();
        }

        /// <summary>
        /// Three stat cards under the title — each shows a small caption and a
        /// large value, matching the web version's stats row.
        /// </summary>
        private void BuildStatCards(Transform parent)
        {
            const float cardWidth = 300f;
            const float gap = 24f;
            float startX = -cardWidth - gap * 0.5f;

            _balanceLabel = StatValue(CreateStatCard(parent, "CreditsCard", "CREDITS", startX));
            _betLabel = StatValue(CreateStatCard(parent, "BetCard", "BET", startX + cardWidth + gap));
            _freeSpinsCard = CreateStatCard(parent, "FreeSpinsCard", "FREE SPINS", startX + (cardWidth + gap) * 2f);
            _freeSpinsLabel = StatValue(_freeSpinsCard);
        }

        /// <summary>Fetches the "Value" text inside a stat card.</summary>
        private static Text StatValue(GameObject card)
        {
            return card.transform.Find("Value").GetComponent<Text>();
        }

        /// <summary>
        /// Creates one stat card: a dim caption at the top and a large value
        /// at the bottom. Returns the card GameObject.
        /// </summary>
        private GameObject CreateStatCard(Transform parent, string name, string caption, float x)
        {
            var card = CreatePanel(parent, name, new Vector2(0.5f, 1f), new Vector2(x, -225f), new Vector2(300f, 80f));
            card.GetComponent<Image>().color = CardColor;

            // Caption (small, dim).
            var captionText = CreateText(card, "Caption", caption, 16, FontStyle.Bold, CaptionGray);
            var captionRect = captionText.rectTransform;
            captionRect.anchorMin = new Vector2(0.5f, 1f);
            captionRect.anchorMax = new Vector2(0.5f, 1f);
            captionRect.pivot = new Vector2(0.5f, 1f);
            captionRect.anchoredPosition = new Vector2(0f, -6f);
            captionRect.sizeDelta = new Vector2(280f, 22f);

            // Value (large, white) — named "Value" so StatValue() can find it.
            var valueText = CreateText(card, "Value", "0", 30, FontStyle.Bold, Color.white);
            var valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(0.5f, 0f);
            valueRect.anchorMax = new Vector2(0.5f, 0f);
            valueRect.pivot = new Vector2(0.5f, 0f);
            valueRect.anchoredPosition = new Vector2(0f, 6f);
            valueRect.sizeDelta = new Vector2(280f, 40f);

            return card.gameObject;
        }

        /// <summary>Bottom strip listing every payout, mirroring the web pay-table.</summary>
        private void BuildPaytable(Transform parent)
        {
            var panel = CreatePanel(parent, "Paytable", new Vector2(0.5f, 0.5f), new Vector2(0f, -345f), new Vector2(1500f, 104f));
            panel.GetComponent<Image>().color = CardColor;

            var text = CreateText(panel, "PaytableText",
                "7 ×3 = 100×     BAR ×3 = 50×     ◆ ×3 = 25×     ● ×3 = 10×     ★ ×3 = 500× JACKPOT\n" +
                "B ×3 = 10 FREE SPINS (pay ×2)      ★ WILD substitutes any symbol",
                26, FontStyle.Bold, PaytableText);
            var rect = text.rectTransform;
            Stretch(rect);
            rect.offsetMin = new Vector2(20f, 10f);
            rect.offsetMax = new Vector2(-20f, -10f);
            text.alignment = TextAnchor.MiddleCenter;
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
                var frame = CreateImage(reelGo.transform, "Frame", FrameColor);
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
                SetMessage("NOT ENOUGH CREDITS — PRESS RESET", new Color(1f, 0.32f, 0.32f));
                _sfx.PlayLose();
                return;
            }

            _sfx.PlayClick();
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
                        _sfx.PlayTick();
                        StartCoroutine(Punch((RectTransform)_reels[reelIndex].transform, 0.16f));
                        if (stoppedCount == _reels.Count)
                        {
                            _gameManager.CompleteSpin();
                            SetMessage(outcome.ToString(), GetMessageColor(outcome));
                            PlayOutcomeSound(outcome);
                            if (outcome.Payout > 0 || outcome.TriggeredBonus)
                            {
                                StartCoroutine(Punch(_messageLabel.rectTransform, 0.28f));
                            }
                        }
                    });
            }
        }

        /// <summary>Plays the fanfare matching the settled outcome.</summary>
        private void PlayOutcomeSound(SpinOutcome outcome)
        {
            if (outcome.TriggeredBonus)
            {
                _sfx.PlayBonus();
            }
            else if (outcome.Payout > 0)
            {
                _sfx.PlayWin();
            }
            else
            {
                _sfx.PlayLose();
            }
        }

        /// <summary>
        /// Quick scale "punch" (pop) on a UI element — used when a reel lands
        /// and when a winning message appears.
        /// </summary>
        private IEnumerator Punch(RectTransform rect, float strength)
        {
            Vector3 original = rect.localScale;
            float elapsed = 0f;
            const float duration = 0.22f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Sine hump: grows then returns to normal.
                float scale = 1f + strength * Mathf.Sin(t * Mathf.PI);
                rect.localScale = original * scale;
                yield return null;
            }
            rect.localScale = original;
        }

        private void SubscribeToGameEvents()
        {
            _gameManager.FundsChanged += OnFundsChanged;
            _gameManager.FreeSpinsChanged += OnFreeSpinsChanged;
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
            _freeSpinsLabel.text = remaining.ToString();
            _freeSpinsCard.SetActive(remaining > 0);
            UpdateSpinButton();
        }

        private void RefreshFundsLabels()
        {
            _balanceLabel.text = _gameManager.Balance.ToString();
            _betLabel.text = _gameManager.Bet.ToString();
            _freeSpinsLabel.text = _gameManager.FreeSpinsRemaining.ToString();
            _freeSpinsCard.SetActive(_gameManager.FreeSpinsRemaining > 0);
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
                return new Color(1f, 0.7f, 0.1f); // Gold for bonus.
            }
            return outcome.Payout > 0 ? new Color(0.18f, 0.89f, 0.45f) : new Color(0.69f, 0.69f, 0.78f);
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
            var image = CreateImage(parent, name, CardColor);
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
            CreateButton(parent, name, label, position, new Vector2(160f, 104f), onClick, BetBlue);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Center(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
