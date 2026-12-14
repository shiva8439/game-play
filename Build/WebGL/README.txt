# Unity WebGL Build Output

This folder contains the WebGL build of the Slot Machine game.

## Status

The build has not been generated yet — it requires the Unity Editor
(2022.3 LTS or newer) with the **WebGL Build Support** module installed.

## How to produce the build

1. Install Unity Hub → install Unity 2022.3 LTS with the
   *WebGL Build Support (Android? no — WebGL)* module.
2. Open this project folder in Unity Hub.
3. Open `Assets/Scenes/Main.unity`.
4. **File → Build Settings → WebGL → Build**.
5. Choose this folder (`Build/WebGL`) as the target directory.
6. Commit the generated files (`Build.framework.js`,
   `Build.framework.js.unityweb`, `Build.wasm`, `index.html`, ...).

Once generated, open `Build/WebGL/index.html` in a browser (a local
static server is recommended, e.g. `npx serve Build/WebGL`).
