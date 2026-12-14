using SlotMachine.Core;
using SlotMachine.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SlotMachine
{
    /// <summary>
    /// Scene entry point. Creates the two long-lived objects — the
    /// <see cref="GameManager"/> (rules &amp; state) and the
    /// <see cref="SlotMachineUI"/> (presentation) — and hands control to the UI.
    /// Because the UI builds itself at runtime, the scene only needs this
    /// single component.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            var gameManagerGo = new GameObject("GameManager");
            var gameManager = gameManagerGo.AddComponent<GameManager>();

            var uiGo = new GameObject("SlotMachineUI");
            var ui = uiGo.AddComponent<SlotMachineUI>();
            ui.Setup(gameManager);

            // Required for UI buttons to receive click input.
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();
        }
    }
}
