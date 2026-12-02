# Live Unity Editor on Android

Use the existing private Codespace desktop, not a Pages deployment. The phone is the display/input client; Unity runs as a graphical Linux x86-64 application.

The launcher is pinned to the tested cottage V2 source (39078d2935c2853bc17048a6ca8273ad75e38134). It preserves the existing checkout, checks graphics and disk, installs only the exact Editor if necessary, obtains a local license through user sign-in and explicit consent, installs the Pipeline package, opens the real GUI and invokes the native scene builder. Do not expose noVNC or Unity Pipeline publicly. No Actions workflow is triggered by this launcher. Stop the Codespace when finished to conserve its separate compute allowance. Remaining allowance and actual GUI compatibility must be confirmed in the user's Codespace.

Use an existing Codespace terminal:
```sh
curl -fsSL https://raw.githubusercontent.com/jeremiahspelas-a11y/unity-chat-sandbox/main/tools/open-live-unity.sh -o /tmp/open-live-unity.sh && bash /tmp/open-live-unity.sh
```

If the browser VS Code terminal fails, use the existing private forwarded 6080 desktop's terminal instead. Follow the private desktop URL printed by the launcher. No external tunnel is required. The GitHub connector cannot start or execute inside the user's Codespace.
