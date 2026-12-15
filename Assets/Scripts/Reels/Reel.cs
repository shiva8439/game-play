using System;
using System.Collections;
using System.Collections.Generic;
using SlotMachine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Reels
{
    /// <summary>
    /// A single spinning reel. Internally it is a vertical strip of symbol
    /// tiles that scrolls upward through a fixed-size viewport. On
    /// <see cref="Spin"/> the strip accelerates conceptually via an ease-out
    /// curve and lands exactly on the requested symbol.
    ///
    /// Implementation notes:
    ///  - Tiles live on a <c>strip</c> RectTransform; scrolling is done by
    ///    animating <c>strip.anchoredPosition.y</c> — cheap and allocation-free.
    ///  - The strip is finite, so before each spin we check whether enough
    ///    tiles remain below the landing position. If not, <see cref="Rewind"/>
    ///    instantly shifts the symbol window; because the scroll offset is
    ///    shifted by the same amount, the player sees no visual jump.
    /// </summary>
    public sealed class Reel : MonoBehaviour
    {
        private int symbolCount = 24;
        private float cellSize = 130f;

        [Header("Spin feel")]
        [SerializeField] private int minTravelTiles = 12;
        [SerializeField] private int maxTravelTiles = 18;

        private RectTransform _viewport;
        private RectTransform _strip;
        private readonly List<Image> _tileBackgrounds = new List<Image>();
        private readonly List<Text> _tileLabels = new List<Text>();
        private readonly List<SymbolType> _symbols = new List<SymbolType>();

        private GameRng _rng;
        private Font _font;
        private int _centeredIndex;
        private float _scroll; // Strip offset: scroll == (_centeredIndex - 1) * cellSize,
                              // which places the centred tile in the viewport's middle row.
        private Coroutine _spinRoutine;

        /// <summary>True while a spin animation is playing.</summary>
        public bool IsSpinning => _spinRoutine != null;

        /// <summary>
        /// Builds the viewport and symbol strip under this GameObject.
        /// Must be called once before <see cref="Spin"/>.
        /// </summary>
        /// <param name="cellSize">Edge length of one symbol tile in pixels.</param>
        /// <param name="symbolCount">Number of tiles in the scrolling strip.</param>
        public void Initialize(GameRng rng, Font font, float cellSize, int symbolCount = 24)
        {
            _rng = rng;
            _font = font;
            this.cellSize = cellSize;
            this.symbolCount = symbolCount;

            // --- Viewport: the fixed "window" — three symbol rows tall.
            //     RectMask2D hard-clips the strip so symbols can never
            //     overflow outside the reel boundaries. ---
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(transform, false);
            _viewport = (RectTransform)viewportGo.transform;
            _viewport.sizeDelta = new Vector2(cellSize, cellSize * 3);
            var viewportImage = viewportGo.GetComponent<Image>();
            viewportImage.color = new Color(0.05f, 0.05f, 0.10f);

            // --- Strip: holds every tile, scrolls vertically inside the viewport. ---
            var stripGo = new GameObject("Strip", typeof(RectTransform));
            stripGo.transform.SetParent(_viewport, false);
            _strip = (RectTransform)stripGo.transform;
            _strip.pivot = new Vector2(0.5f, 1f);          // Top-centre pivot.
            _strip.anchorMin = new Vector2(0.5f, 1f);
            _strip.anchorMax = new Vector2(0.5f, 1f);
            _strip.anchoredPosition = Vector2.zero;
            _strip.sizeDelta = new Vector2(cellSize, cellSize * symbolCount);

            // --- Tiles: one background image + one centred label each. ---
            for (int i = 0; i < symbolCount; i++)
            {
                var tileGo = new GameObject($"Tile_{i:D2}", typeof(RectTransform), typeof(Image));
                var tileRect = (RectTransform)tileGo.transform;
                tileRect.SetParent(_strip, false);
                tileRect.anchorMin = new Vector2(0f, 1f);
                tileRect.anchorMax = new Vector2(1f, 1f);
                tileRect.pivot = new Vector2(0.5f, 0.5f);
                tileRect.sizeDelta = new Vector2(0f, cellSize);
                // Stack tiles downward from the strip's top edge.
                tileRect.anchoredPosition = new Vector2(0f, -(i * cellSize) - cellSize * 0.5f);

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(tileGo.transform, false);
                var labelRect = (RectTransform)labelGo.transform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                var label = labelGo.GetComponent<Text>();
                label.font = _font;
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Color.white;
                label.fontStyle = FontStyle.Bold;
                label.raycastTarget = false;
                // Glyphs like "BAR" need a smaller size to fit the tile.
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = Mathf.RoundToInt(cellSize * 0.45f);
                label.fontSize = label.resizeTextMaxSize;

                // Drop shadow makes the glyph pop against the coloured tile.
                var shadow = labelGo.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
                shadow.effectDistance = new Vector2(2f, -2f);

                // Dark outline gives each tile a clean casino-card edge.
                var outline = tileGo.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.45f);
                outline.effectDistance = new Vector2(2f, -2f);

                _tileBackgrounds.Add(tileGo.GetComponent<Image>());
                _tileLabels.Add(label);
            }

            // Fill the strip with random symbols and centre on a middle tile so
            // there are symbols above and below the viewport at start.
            _symbols.AddRange(_rng.PickSymbols(symbolCount));
            _centeredIndex = symbolCount / 3;
            _scroll = (_centeredIndex - 1) * cellSize;
            RefreshTiles();
            ApplyScroll();
        }

        /// <summary>
        /// Spins the reel so that <paramref name="target"/> is the symbol shown
        /// when the animation finishes.
        /// </summary>
        /// <param name="startDelay">Seconds to wait before this reel starts (stagger).</param>
        /// <param name="duration">Length of this reel's spin animation.</param>
        /// <param name="onComplete">Invoked when the reel has landed.</param>
        public void Spin(SymbolType target, float startDelay, float duration, Action onComplete)
        {
            if (_spinRoutine != null)
            {
                StopCoroutine(_spinRoutine);
            }
            _spinRoutine = StartCoroutine(SpinRoutine(target, startDelay, duration, onComplete));
        }

        private IEnumerator SpinRoutine(SymbolType target, float startDelay, float duration, Action onComplete)
        {
            if (startDelay > 0f)
            {
                yield return new WaitForSeconds(startDelay);
            }

            // Make sure enough tiles remain below for the whole travel distance.
            // The viewport shows tiles centredIndex-1 .. centredIndex+1, so the
            // landing index must stay at least 2 tiles inside the strip.
            if (_centeredIndex + maxTravelTiles > symbolCount - 2)
            {
                Rewind();
            }

            int travel = _rng.Next(minTravelTiles, maxTravelTiles + 1);
            int landingIndex = _centeredIndex + travel;

            // Force the landing tile to show the required outcome symbol.
            _symbols[landingIndex] = target;

            float fromScroll = _scroll;
            float toScroll = (landingIndex - 1) * cellSize;
            float elapsed = 0f;

            // Ease-out cubic: fast start, smooth deceleration into the stop —
            // the classic slot-machine feel.
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _scroll = Mathf.Lerp(fromScroll, toScroll, eased);
                ApplyScroll();
                yield return null;
            }

            _scroll = toScroll;
            _centeredIndex = landingIndex;
            ApplyScroll();

            _spinRoutine = null;
            onComplete?.Invoke();
        }

        /// <summary>
        /// Re-centres the symbol window without any visible change: removes the
        /// top tiles, appends fresh random symbols at the bottom, and shifts the
        /// scroll offset by the same number of tiles. Because both the symbol
        /// list and the scroll move together, the rendered frame is identical.
        /// </summary>
        private void Rewind()
        {
            // Rewind target must satisfy: targetIndex + maxTravelTiles <= symbolCount - 2,
            // otherwise the next spin could land past the safe margin of the strip.
            const int targetIndex = 3;
            int shift = _centeredIndex - targetIndex;
            if (shift <= 0)
            {
                return;
            }

            _symbols.RemoveRange(0, shift);
            _symbols.AddRange(_rng.PickSymbols(shift));
            _centeredIndex -= shift;
            _scroll -= shift * cellSize;
            RefreshTiles();
            ApplyScroll();
        }

        /// <summary>Pushes every logical symbol into its tile's visuals.</summary>
        private void RefreshTiles()
        {
            for (int i = 0; i < symbolCount; i++)
            {
                SymbolType symbol = _symbols[i];
                _tileBackgrounds[i].color = SymbolConfig.GetColor(symbol);
                _tileLabels[i].text = SymbolConfig.GetGlyph(symbol);
            }
        }

        /// <summary>Applies the current scroll offset to the strip transform.</summary>
        private void ApplyScroll()
        {
            var pos = _strip.anchoredPosition;
            pos.y = _scroll;
            _strip.anchoredPosition = pos;
        }
    }
}
