using System.Collections;
using System.Collections.Generic;
using SlotMachine.Audio;
using SlotMachine.Core;
using SlotMachine.Reels;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    public sealed class SlotMachineUI : MonoBehaviour
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float ReelCellSize = 115f;
        private const float ReelSpacing = 22f;

        private static readonly Color BackgroundColor =
            new Color(0.043f, 0.043f, 0.094f);

        private static readonly Color CardColor =
            new Color(0.09f, 0.09f, 0.18f);

        private static readonly Color FrameColor =
            new Color(0.063f, 0.063f, 0.14f);

        private static readonly Color SpinGreen =
            new Color(0.15f, 0.68f, 0.38f);

        private static readonly Color BetBlue =
            new Color(0.23f, 0.23f, 0.43f);

        private static readonly Color ResetGray =
            new Color(0.27f, 0.27f, 0.37f);

        private static readonly Color TitleGold =
            new Color(1f, 0.84f, 0.29f);

        private static readonly Color CaptionGray =
            new Color(0.56f, 0.56f, 0.82f);

        private static readonly Color PaytableText =
            new Color(0.81f, 0.81f, 0.91f);

        private GameManager _gameManager;
        private SoundManager _sfx;
        private Font _font;

        private readonly List<Reel> _reels = new List<Reel>();

        private Text _balanceLabel;
        private Text _betLabel;
        private Text _freeSpinsLabel;
        private Text _messageLabel;
        private Text _spinButtonLabel;

        private GameObject _freeSpinsCard;
        private Button _spinButton;

        private bool _isSpinning;
        private bool _isSetup;

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>(
                    "Arial.ttf"
                );
            }
        }

        public void Setup(GameManager gameManager)
        {
            if (_isSetup)
            {
                Debug.LogWarning("SlotMachineUI already initialized.");
                return;
            }

            if (gameManager == null)
            {
                Debug.LogError("GameManager is missing!");
                return;
            }

            _gameManager = gameManager;

            GameObject soundObject = new GameObject("SoundManager");
            soundObject.transform.SetParent(transform, false);

            _sfx = soundObject.AddComponent<SoundManager>();

            BuildCanvas();

            SubscribeToGameEvents();

            RefreshFundsLabels();
            UpdateSpinButton();

            _isSetup = true;
        }

        private void BuildCanvas()
        {
            GameObject canvasGo = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );

            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();

            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution =
                new Vector2(ReferenceWidth, ReferenceHeight);

            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage(
                canvasGo.transform,
                "Background",
                BackgroundColor
            );

            Stretch(background.rectTransform);

            Text title = CreateText(
                canvasGo.transform,
                "Title",
                "SLOT MACHINE",
                64,
                FontStyle.Bold,
                TitleGold
            );

            RectTransform titleRect = title.rectTransform;

            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);

            titleRect.anchoredPosition = new Vector2(0, -55);
            titleRect.sizeDelta = new Vector2(1500, 90);

            Shadow shadow = title.gameObject.AddComponent<Shadow>();

            shadow.effectColor = new Color(
                1f, 0.84f, 0.29f, 0.35f
            );

            shadow.effectDistance = new Vector2(0, -3);

            // Decorative stars flanking the title (drawn sprites, since the
            // ★ glyph is missing from the built-in font).
            Sprite starSprite = Reel.CreateStarSprite();

            CreateTitleStar(canvasGo.transform, starSprite, -330f);
            CreateTitleStar(canvasGo.transform, starSprite, 330f);

            BuildStatCards(canvasGo.transform);

            float reelRowWidth =
                GameManager.ReelCount * ReelCellSize +
                (GameManager.ReelCount - 1) * ReelSpacing;

            RectTransform reelRow = CreateRect(
                canvasGo.transform,
                "ReelRow",
                new Vector2(reelRowWidth, ReelCellSize * 3 + 30)
            );

            reelRow.anchorMin = new Vector2(0.5f, 1f);
            reelRow.anchorMax = new Vector2(0.5f, 1f);
            reelRow.pivot = new Vector2(0.5f, 1f);

            reelRow.anchoredPosition = new Vector2(0, -295);

            _messageLabel = CreateText(
                canvasGo.transform,
                "Message",
                "PLACE YOUR BET AND SPIN!",
                34,
                FontStyle.Bold,
                Color.white
            );

            RectTransform messageRect = _messageLabel.rectTransform;

            messageRect.anchorMin = new Vector2(0.5f, 0.5f);
            messageRect.anchorMax = new Vector2(0.5f, 0.5f);

            messageRect.anchoredPosition = new Vector2(0, -175);

            messageRect.sizeDelta = new Vector2(1600, 60);

            BuildControls(canvasGo.transform);

            BuildPaytable(canvasGo.transform);

            BuildReels(reelRow);

            BuildPayline(reelRow);

            RefreshFundsLabels();
        }

        private void BuildStatCards(Transform parent)
        {
            const float width = 300f;
            const float gap = 24f;

            float startX = -width - gap * 0.5f;

            _balanceLabel = StatValue(
                CreateStatCard(
                    parent, "CreditsCard", "CREDITS", startX
                )
            );

            _betLabel = StatValue(
                CreateStatCard(
                    parent,
                    "BetCard",
                    "BET",
                    startX + width + gap
                )
            );

            _freeSpinsCard = CreateStatCard(
                parent,
                "FreeSpinsCard",
                "FREE SPINS",
                startX + (width + gap) * 2
            );

            _freeSpinsLabel = StatValue(_freeSpinsCard);
        }

        private GameObject CreateStatCard(
            Transform parent,
            string name,
            string caption,
            float x)
        {
            RectTransform card = CreatePanel(
                parent,
                name,
                new Vector2(0.5f, 1f),
                new Vector2(x, -225),
                new Vector2(300, 80)
            );

            card.GetComponent<Image>().color = CardColor;

            Text captionText = CreateText(
                card,
                "Caption",
                caption,
                16,
                FontStyle.Bold,
                CaptionGray
            );

            RectTransform captionRect = captionText.rectTransform;

            captionRect.anchorMin = new Vector2(0.5f, 1f);
            captionRect.anchorMax = new Vector2(0.5f, 1f);
            captionRect.pivot = new Vector2(0.5f, 1f);

            captionRect.anchoredPosition = new Vector2(0, -6);
            captionRect.sizeDelta = new Vector2(280, 22);

            Text valueText = CreateText(
                card,
                "Value",
                "0",
                30,
                FontStyle.Bold,
                Color.white
            );

            RectTransform valueRect = valueText.rectTransform;

            valueRect.anchorMin = new Vector2(0.5f, 0);
            valueRect.anchorMax = new Vector2(0.5f, 0);
            valueRect.pivot = new Vector2(0.5f, 0);

            valueRect.anchoredPosition = new Vector2(0, 6);
            valueRect.sizeDelta = new Vector2(280, 40);

            return card.gameObject;
        }

        private static Text StatValue(GameObject card)
        {
            return card.transform.Find("Value").GetComponent<Text>();
        }

        private void BuildControls(Transform parent)
        {
            float y = -270f;

            CreateButton(
                parent,
                "ResetButton",
                "RESET",
                new Vector2(-700, y),
                new Vector2(200, 104),
                () => _gameManager.ResetBalance(),
                ResetGray
            );

            CreateBetButton(
                parent,
                "BetDown",
                "BET −",
                new Vector2(-380, y),
                () => _gameManager.CycleBet(-1)
            );

            Image spinShadow = CreateImage(
                parent,
                "SpinShadow",
                new Color(0.08f, 0.32f, 0.18f)
            );

            RectTransform shadowRect = spinShadow.rectTransform;

            shadowRect.anchorMin = new Vector2(0.5f, 0.5f);
            shadowRect.anchorMax = new Vector2(0.5f, 0.5f);

            shadowRect.anchoredPosition = new Vector2(0, y - 10);
            shadowRect.sizeDelta = new Vector2(396, 124);

            _spinButton = CreateButton(
                parent,
                "SpinButton",
                "SPIN",
                new Vector2(0, y),
                new Vector2(380, 116),
                OnSpinClicked,
                SpinGreen
            );

            _spinButtonLabel =
                _spinButton.GetComponentInChildren<Text>();

            _spinButtonLabel.fontSize = 30;

            CreateBetButton(
                parent,
                "BetUp",
                "BET +",
                new Vector2(380, y),
                () => _gameManager.CycleBet(1)
            );
        }

        private void BuildPaytable(Transform parent)
        {
            RectTransform panel = CreatePanel(
                parent,
                "Paytable",
                new Vector2(0.5f, 0.5f),
                new Vector2(0, -410),
                new Vector2(1500, 104)
            );

            panel.GetComponent<Image>().color = CardColor;

            Text text = CreateText(
                panel,
                "PaytableText",
                "7 ×3 = 100×     BAR ×3 = 50×     DIA ×3 = 25×\n" +
                "ORB ×3 = 10×     WILD ×3 = 500× JACKPOT\n" +
                "B ×3 = 10 FREE SPINS (pay ×2)     WILD substitutes any symbol",
                21,
                FontStyle.Bold,
                PaytableText
            );

            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(15, 8);
            text.rectTransform.offsetMax = new Vector2(-15, -8);
        }

        private void BuildReels(RectTransform reelRow)
        {
            GameRng rng = new GameRng();

            float startX =
                -(GameManager.ReelCount * ReelCellSize +
                (GameManager.ReelCount - 1) * ReelSpacing) * 0.5f
                + ReelCellSize * 0.5f;

            for (int i = 0; i < GameManager.ReelCount; i++)
            {
                GameObject reelGo = new GameObject(
                    $"Reel_{i}",
                    typeof(RectTransform),
                    typeof(Reel)
                );

                RectTransform reelRect =
                    (RectTransform)reelGo.transform;

                reelRect.SetParent(reelRow, false);

                reelRect.anchorMin = new Vector2(0.5f, 0.5f);
                reelRect.anchorMax = new Vector2(0.5f, 0.5f);

                reelRect.pivot = new Vector2(0.5f, 0.5f);

                reelRect.sizeDelta =
                    new Vector2(ReelCellSize, ReelCellSize * 3);

                reelRect.anchoredPosition = new Vector2(
                    startX + i * (ReelCellSize + ReelSpacing),
                    0
                );

                Image frame = CreateImage(
                    reelGo.transform,
                    "Frame",
                    FrameColor
                );

                RectTransform frameRect = frame.rectTransform;

                frameRect.anchorMin = new Vector2(0.5f, 0.5f);
                frameRect.anchorMax = new Vector2(0.5f, 0.5f);

                frameRect.sizeDelta =
                    new Vector2(ReelCellSize + 16, ReelCellSize * 3 + 16);

                // Thin gold rim around each reel frame.
                var frameOutline = frame.gameObject.AddComponent<Outline>();
                frameOutline.effectColor = new Color(1f, 0.84f, 0.29f, 0.4f);
                frameOutline.effectDistance = new Vector2(2f, -2f);

                frame.transform.SetAsFirstSibling();

                Reel reel = reelGo.GetComponent<Reel>();

                reel.Initialize(rng, _font, ReelCellSize);

                _reels.Add(reel);
            }
        }

        private void BuildPayline(RectTransform reelRow)
        {
            // Soft gold glow band behind the sharp centre line.
            Image glow = CreateImage(
                reelRow,
                "PaylineGlow",
                new Color(1f, 0.84f, 0.29f, 0.18f)
            );

            RectTransform glowRect = glow.rectTransform;
            glowRect.anchorMin = new Vector2(0.5f, 0.5f);
            glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            glowRect.anchoredPosition = Vector2.zero;
            glowRect.sizeDelta = new Vector2(
                reelRow.sizeDelta.x + 60f,
                18f
            );

            // Sharp gold line marking the winning row.
            Image line = CreateImage(
                reelRow,
                "Payline",
                new Color(1f, 0.84f, 0.29f, 0.9f)
            );

            RectTransform lineRect = line.rectTransform;
            lineRect.anchorMin = new Vector2(0.5f, 0.5f);
            lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.anchoredPosition = Vector2.zero;
            lineRect.sizeDelta = new Vector2(
                reelRow.sizeDelta.x + 60f,
                4f
            );

            line.raycastTarget = false;
            glow.raycastTarget = false;
        }

        private void CreateTitleStar(Transform parent, Sprite sprite, float x)
        {
            Image star = CreateImage(parent, "TitleStar", TitleGold);
            star.sprite = sprite;
            star.type = Image.Type.Simple;

            RectTransform rect = star.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -100f);
            rect.sizeDelta = new Vector2(56f, 56f);
            star.raycastTarget = false;
        }

        private void OnSpinClicked()
        {
            if (_isSpinning || _gameManager == null)
                return;

            if (!_gameManager.TryStartSpin(out SpinOutcome outcome))
            {
                SetMessage(
                    "NOT ENOUGH CREDITS — PRESS RESET",
                    new Color(1f, 0.32f, 0.32f)
                );

                _sfx.PlayLose();
                return;
            }

            _isSpinning = true;

            UpdateSpinButton();

            _sfx.PlayClick();

            SetMessage("GOOD LUCK!", Color.white);

            StartCoroutine(SpinRoutine(outcome));
        }

        private IEnumerator SpinRoutine(SpinOutcome outcome)
        {
            int stoppedCount = 0;

            for (int i = 0; i < _reels.Count; i++)
            {
                int index = i;

                _reels[i].Spin(
                    outcome.Symbols[i],
                    startDelay: index * 0.18f,
                    duration: 1.4f + index * 0.15f,
                    onComplete: () =>
                    {
                        stoppedCount++;

                        _sfx.PlayTick();

                        StartCoroutine(
                            Punch(
                                (RectTransform)_reels[index].transform,
                                0.16f
                            )
                        );
                    }
                );
            }

            while (stoppedCount < _reels.Count)
            {
                yield return null;
            }

            _gameManager.CompleteSpin();

            SetMessage(
                outcome.ToString(),
                GetMessageColor(outcome)
            );

            PlayOutcomeSound(outcome);

            if (outcome.Payout > 0 || outcome.TriggeredBonus)
            {
                StartCoroutine(
                    Punch(_messageLabel.rectTransform, 0.28f)
                );
            }

            _isSpinning = false;

            UpdateSpinButton();
        }

        private void PlayOutcomeSound(SpinOutcome outcome)
        {
            if (outcome.TriggeredBonus)
                _sfx.PlayBonus();

            else if (outcome.Payout > 0)
                _sfx.PlayWin();

            else
                _sfx.PlayLose();
        }

        private IEnumerator Punch(RectTransform rect, float strength)
        {
            Vector3 original = rect.localScale;

            float elapsed = 0f;

            const float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);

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

        private void UnsubscribeFromGameEvents()
        {
            if (_gameManager == null)
                return;

            _gameManager.FundsChanged -= OnFundsChanged;
            _gameManager.FreeSpinsChanged -= OnFreeSpinsChanged;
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
            if (_gameManager == null)
                return;

            _balanceLabel.text = _gameManager.Balance.ToString();

            _betLabel.text = _gameManager.Bet.ToString();

            _freeSpinsLabel.text =
                _gameManager.FreeSpinsRemaining.ToString();

            _freeSpinsCard.SetActive(
                _gameManager.FreeSpinsRemaining > 0
            );
        }

        private void UpdateSpinButton()
        {
            if (_spinButton == null || _gameManager == null)
                return;

            bool canAfford =
                _gameManager.Balance >= _gameManager.Bet ||
                _gameManager.FreeSpinsRemaining > 0;

            _spinButton.interactable =
                !_isSpinning &&
                !_gameManager.IsBusy &&
                canAfford;

            _spinButtonLabel.text =
                _isSpinning || _gameManager.IsBusy
                ? "SPINNING..."
                : "SPIN";
        }

        private void SetMessage(string message, Color color)
        {
            _messageLabel.text = message;
            _messageLabel.color = color;
        }

        private static Color GetMessageColor(SpinOutcome outcome)
        {
            if (outcome.TriggeredBonus)
                return new Color(1f, 0.7f, 0.1f);

            return outcome.Payout > 0
                ? new Color(0.18f, 0.89f, 0.45f)
                : new Color(0.69f, 0.69f, 0.78f);
        }

        private Font LoadFont()
        {
            return _font;
        }

        private static RectTransform CreateRect(
            Transform parent,
            string name,
            Vector2 size)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform)
            );

            go.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)go.transform;

            rect.sizeDelta = size;

            return rect;
        }

        private static Image CreateImage(
            Transform parent,
            string name,
            Color color)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image)
            );

            go.transform.SetParent(parent, false);

            Image image = go.GetComponent<Image>();

            image.color = color;

            return image;
        }

        private RectTransform CreatePanel(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 position,
            Vector2 size)
        {
            Image image = CreateImage(
                parent,
                name,
                CardColor
            );

            RectTransform rect = image.rectTransform;

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;

            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.anchoredPosition = position;

            rect.sizeDelta = size;

            return rect;
        }

        private Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            FontStyle style,
            Color color)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Text)
            );

            go.transform.SetParent(parent, false);

            Text text = go.GetComponent<Text>();

            text.font = _font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;

            text.alignment = TextAnchor.MiddleCenter;

            text.raycastTarget = false;

            return text;
        }

        private Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 position,
            Vector2 size,
            UnityEngine.Events.UnityAction onClick,
            Color color)
        {
            Image image = CreateImage(
                parent,
                name,
                color
            );

            RectTransform rect = image.rectTransform;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);

            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.anchoredPosition = position;

            rect.sizeDelta = size;

            Button button = image.gameObject.AddComponent<Button>();

            button.targetGraphic = image;

            button.onClick.AddListener(onClick);

            Text text = CreateText(
                image.transform,
                "Label",
                label,
                44,
                FontStyle.Bold,
                Color.white
            );

            Stretch(text.rectTransform);

            return button;
        }

        private void CreateBetButton(
            Transform parent,
            string name,
            string label,
            Vector2 position,
            UnityEngine.Events.UnityAction onClick)
        {
            CreateButton(
                parent,
                name,
                label,
                position,
                new Vector2(160, 104),
                onClick,
                BetBlue
            );
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;

            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            UnsubscribeFromGameEvents();
        }
    }
}
