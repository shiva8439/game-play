# Slot Machine — Unity Game

A classic 3-reel slot machine built with **Unity (C# / uGUI)**. Spin the reels,
match symbols, trigger Wilds and free spins, and manage your credits.

## Game Overview

- **3 reels, 1 pay-line** — you win when all reels land on the same symbol.
- **6 symbols**: `7` (100×), `BAR` (50×), `◆` (25×), `●` (10×), `★` Wild, `B` Bonus.
- **Wild `★`** substitutes for any regular symbol; three Wilds pay the **500× jackpot**.
- **Bonus `B`** — three Bonus symbols award **10 free spins**, retriggerable.
- **Free spins** cost no credits and pay **2×** normal winnings.
- Economy: 1,000 starting credits, adjustable bet (5–100), RESET button when broke.

## Project Structure

```
Assets/
├── Scenes/Main.unity        ← single bootstrap object; UI is built at runtime
├── Scripts/
│   ├── Bootstrap.cs         ← entry point: creates manager, UI, EventSystem
│   ├── Core/                ← game rules, RNG, pay-table (UI-agnostic)
│   ├── Reels/Reel.cs        ← scrolling-strip reel animation
│   └── UI/SlotMachineUI.cs  ← builds the whole canvas in code
├── Prefabs/                 ← (reserved for prefab assets)
├── Animations/              ← (reserved for animation clips)
├── UI/                      ← (reserved for UI sprite assets)
└── Sounds/                  ← (reserved for audio)
Build/WebGL/                 ← WebGL build output (see below)
Packages/                    ← Unity package manifest
ProjectSettings/             ← Unity project settings
```

## How to Run

### Instant browser version (no install)

`web/index.html` is a single-file HTML/CSS/JS port of the game — double-click
it or open it in any browser. No server or install needed.

### In the Unity Editor

1. Install **Unity Hub** → install **Unity 2022.3 LTS** (or newer).
2. Unity Hub → **Open** → select this project folder.
3. Open `Assets/Scenes/Main.unity` and press **Play**.

### WebGL Build

A WebGL build lives in `Build/WebGL/` so the game can be played directly in a
browser. See `Build/WebGL/README.txt` for generation instructions — it requires
the Unity Editor with the **WebGL Build Support** module.

To play a generated build locally (the build is uncompressed, so any static
server works — `serve.py` is included for convenience):

```bash
python serve.py        # serves Build/WebGL at http://localhost:8000
# or any static server, e.g.:
npx serve Build/WebGL
```

## Bonus Features

- **Wild symbol** with jackpot payout.
- **Free spins round**: 3× BONUS → 10 free spins at 2× payouts, retriggerable.
- **Weighted RNG**: each symbol has a configurable probability weight
  (`SymbolConfig.GetWeight`), so the pay-table and odds are easy to balance.
- **Seamless reel strip**: reels scroll through a recycled symbol window with
  an invisible "rewind", so spins can continue indefinitely without rebuilding.

## Thought Process / Approach

- **Separation of concerns**: `GameManager` owns all rules and state
  (credits, bet, free spins, win evaluation) and knows nothing about visuals.
  `SlotMachineUI` owns presentation and simply asks the manager for a
  `SpinOutcome`, animates the reels to those symbols, then calls
  `CompleteSpin()` when they land — so payouts are credited at the dramatic
  moment the last reel stops.
- **Reel animation**: each reel is a vertical strip of symbol tiles inside a
  fixed viewport. Spinning animates `anchoredPosition.y` with an ease-out
  cubic curve (fast start, smooth stop) and staggered per-reel delays.
  Because the strip is finite, a mathematically invisible "rewind" shifts the
  symbol window and scroll offset together whenever the strip runs low.
- **Runtime-built UI**: the entire interface (canvas, panels, buttons, labels)
  is generated in code, keeping the scene to a single bootstrap object and
  making layout constants easy to tweak in one file.
- **Fairness**: all randomness flows through `GameRng`, which wraps
  `System.Random` and picks symbols via configurable weights.
