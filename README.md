# Frontline 1914

Original two-staff campaign for phone. Central Powers against the Entente. Purchase, march, battle, supply. The map, fronts, units, and rules are original.

The solution opens in **Visual Studio 2022** with the **.NET MAUI** workload. One MAUI Blazor Hybrid project targets **Android** and **iOS**. Game rules live in a plain `net9.0` class library with no MAUI dependency.

## Solution layout

| Project | Role |
| --- | --- |
| `Frontline1914.App` | MAUI Blazor Hybrid UI (`net9.0-android`, `net9.0-ios`) |
| `Frontline1914.Core` | State, rules, combat (injectable d6), heuristic AI, JSON save |
| `Frontline1914.Core.Tests` | xUnit coverage for costs, hits, casualties, phases, victory, AI legality, save/load |

## Open in Visual Studio 2022

1. Install Visual Studio 2022 17.12 or later with the **.NET Multi-platform App UI development** workload (includes .NET 9 MAUI).
2. Open `Frontline1914.sln`.
3. Set `Frontline1914.App` as the startup project.
4. Restore NuGet packages if prompted.

From a terminal:

```bash
dotnet test Frontline1914.Core.Tests/Frontline1914.Core.Tests.csproj
dotnet build Frontline1914.App/Frontline1914.App.csproj -f net9.0-android
```

iOS builds require a Mac (or a paired Mac from Windows). Linux cannot compile the iOS target; the `.csproj` still lists `net9.0-ios` so Visual Studio on Windows/Mac can deploy.

## Android emulator

1. In Visual Studio: **Tools → Android → Android Device Manager**.
2. Create a phone emulator (portrait, API 24 or newer).
3. Select the emulator in the debug target list and run **Frontline1914.App**.

The app locks to portrait and uses large touch targets.

## iPhone (paired Mac or Hot Restart)

**Paired Mac (recommended):** On Windows, use **Tools → iOS → Pair to Mac**, pick the Mac with Xcode, then choose a connected iPhone or simulator and run.

**Hot Restart:** Connect the iPhone by USB, enable Developer Mode, sign in with an Apple ID in Visual Studio, select the device, and run. Hot Restart is for development only.

On a Mac, open the same solution in Visual Studio or `dotnet build -f net9.0-ios`.

## Play

- **New Game** — solo versus the other staff, or two staffs passing the phone.
- **Continue** — load the campaign autosaved on the device (`FileSystem.AppDataDirectory/frontline-1914-campaign.json`).
- **Reset** — delete the saved campaign.
- Autosave runs after every successful action and phase change.

Solo: you choose a side. The other staff is a heuristic AI that purchases, marches toward weak or valuable fronts, and attacks when the odds look good.

Two staffs: after Supply, a handoff screen hides the board until the next staff takes the phone.

## Rules

### Sides and victory

- **Central Powers** capitals: Berlin, Vienna, Constantinople.
- **Entente** capitals: Paris, London, Petrograd, Rome.
- Entente wins by holding **Berlin** plus **Vienna or Constantinople**.
- Central wins by holding **Paris or London** plus **one more Entente capital**.
- Holding a front means you own it and no enemy units remain there.

The Central Powers take the first turn.

### Phases

Each turn has four phases, in order:

1. **Purchase** — spend supply. A rifle corps costs **3**. A gun battery costs **4**. Place each new unit on a front you own that is not contested. Unspent supply stays in the treasury.
2. **March** — each rifle corps and gun battery may march once to an adjacent front (friendly, empty, or enemy). Units that arrive cannot march again this phase.
3. **Battle** — if both staffs occupy the same front, they fight. The staff whose turn it is attacks. Combat is **simultaneous**: both sides roll, then casualties apply. Rounds repeat until one side is eliminated or the attacker retreats. Retreat returns survivors to a safe adjacent front (preferring the front they marched from).
4. **Supply** — collect the printed supply of every front you own that is not contested. Then the other staff plays.

### Combat

- Rifle corps hit on **1–2** on a d6.
- Gun battery hits on **1–3** on a d6.
- Casualties come off **rifle corps first**, then gun batteries.

### Fronts, adjacency, opening setup

Eighteen fronts. Sea and mountain fronts are treated like any other front. Supply income is collected in the Supply phase. Opening treasuries equal the income of the fronts each staff holds at the start (Central 36, Entente 37), paid before the first Purchase.

| Front | Opens for | Capital | Supply | Opening garrison |
| --- | --- | --- | --- | --- |
| Berlin | Central | yes | 8 | 5 rifles, 2 batteries |
| Vienna | Central | yes | 6 | 4 rifles, 1 battery |
| Constantinople | Central | yes | 5 | 3 rifles, 1 battery |
| Paris | Entente | yes | 7 | 5 rifles, 2 batteries |
| London | Entente | yes | 7 | 4 rifles, 1 battery |
| Petrograd | Entente | yes | 6 | 4 rifles, 1 battery |
| Rome | Entente | yes | 5 | 3 rifles, 1 battery |
| the Rhine | Central | | 4 | 4 rifles, 1 battery |
| Silesia | Central | | 3 | 3 rifles, 1 battery |
| Galicia | Central | | 3 | 3 rifles, 1 battery |
| Courland | Central | | 2 | 2 rifles, 1 battery |
| Belgium | Central | | 3 | 3 rifles, 1 battery |
| the Channel | Entente | | 2 | 2 rifles |
| the Alps | Entente | | 3 | 2 rifles, 1 battery |
| the Balkans | Entente | | 3 | 3 rifles, 1 battery |
| the Adriatic | Entente | | 2 | 2 rifles |
| the Levant | Central | | 2 | 2 rifles |
| the North Sea | Entente | | 2 | 2 rifles |

Adjacency (original campaign graph):

- **Berlin** — the Rhine, Silesia, Courland, the North Sea
- **Vienna** — Silesia, Galicia, the Alps, the Adriatic, the Balkans
- **Constantinople** — the Balkans, the Adriatic, the Levant
- **Paris** — the Channel, Belgium, the Rhine, the Alps
- **London** — the Channel, the North Sea
- **Petrograd** — Courland, Galicia
- **Rome** — the Alps, the Adriatic
- **the Rhine** — Paris, Belgium, Berlin, Silesia
- **Silesia** — Berlin, the Rhine, Vienna, Galicia, Courland
- **Galicia** — Silesia, Courland, Petrograd, Vienna, the Balkans
- **Courland** — Berlin, Silesia, Galicia, Petrograd
- **Belgium** — the Channel, Paris, the Rhine, the North Sea
- **the Channel** — London, Paris, Belgium, the North Sea
- **the Alps** — Paris, Vienna, Rome
- **the Balkans** — Vienna, Galicia, the Adriatic, Constantinople
- **the Adriatic** — Rome, Vienna, the Balkans, Constantinople, the Levant
- **the Levant** — Constantinople, the Adriatic
- **the North Sea** — London, Berlin, Belgium, the Channel

The same tables appear on the in-app Rules screen.

## Architecture notes

- Combat takes `IDice` so tests can feed a fixed sequence.
- `CampaignSerializer` writes JSON with camelCase names and string enums.
- The MAUI app stores that JSON under `FileSystem.AppDataDirectory`.
- UI is Razor: schematic SVG map, phase bar, purchase panel, battle dice, supply summary, handoff, victory.
