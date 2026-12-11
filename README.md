# ImposterPeek

A small BepInEx plugin for Among Us that adds a few extra ways to keep an eye on the chaos.

## What it does

- **Impostor list** - see detected impostors in the menu.
- **Dead body tracers** - spot unreported bodies, with distance and direction.
- **Player tracker** - select players to see their distance, direction, and a tracer.
- **Camera zoom** - zoom out for a wider view while keeping the HUD full size.
- **Cosmetics** - locally marks cosmetics as owned; it does not grant purchases.

## How to use

Requires Among Us with BepInEx IL2CPP installed. Copy `ImposterPeek.dll` into:

`Among Us/BepInEx/plugins/ImposterPeek/`

Press **F1** in a match to open the menu, then click a feature to toggle it.

## How it works

```mermaid
flowchart TD
    A[Among Us starts] --> B[BepInEx loads Plugin]
    B --> C[Register Overlay with IL2CPP]
    C --> D[Attach Overlay and install Harmony patches]
    D --> E[Unity game loop]
    E --> F[Update: F1 toggles menu and features Tick]
    F --> G[LateUpdate: enabled features update]
    G --> H{Menu open?}
    H -->|Yes| I[OnGUI draws menu and feature info]
    H -->|No| E
    I --> E
    D --> J[Patched game methods]
    J --> K[Role changes refresh impostor list]
    J --> L[Cosmetic checks report owned locally]
    J --> M[Input stays aligned while zoomed]
```
