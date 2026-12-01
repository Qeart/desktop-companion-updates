# Desktop Companion

Aurum Meter for AION 2: a Windows desktop overlay with party/force DPS and healing,
pet progress, a pet atlas, Hidden Cube guidance and PvE equipment/Arcana advice.
This is an independent fork, with no affiliation to NCSOFT or Kisk.

## Install

Open [Releases](https://github.com/Qeart/desktop-companion-updates/releases), choose
the latest stable release and download its Windows **Setup.exe**. The application
is self-contained: a separate .NET installation and Npcap are not required for PktMon.
Windows requests administrator permission when PktMon capture starts.
OCR features use a Windows text recognition language (English recommended).
If installing over an older portable copy, close that copy from its tray menu first.

Use the round floating menu or Ctrl+Shift+A. Ctrl+Shift+M toggles the meter;
Ctrl+Shift+G opens the pet atlas. Hold Ctrl over an equipment tooltip for advice.
Meter rows use game class icons. The Odyle footer shows basic(+charged)/capacity;
right-click it to set the account's basic capacity (unknown until selected).
Meter settings in the three-dot menu or Aurum hub adjust background transparency.
The lock before Odyle enables click-through; unlock there or with Ctrl+Shift+L.

## Updates and local data

Use **Aktualizacje** in the round Aurum menu or the tray menu to open the updater.
The default channel is **Stabilny**. **Testowy** also considers beta releases.
Checks run in the background one second after startup and once an hour when enabled.
A nonmodal Aurum notice offers the new version even when Windows notification
banners are disabled. Downloads do not restart the
application; use **Uruchom ponownie** after combat to apply the verified package.
Failed downloads leave the current application running. No GitHub credentials are
bundled or required for this public repository.

Installed copies keep settings, character caches, pet progress and fights in
`%LocalAppData%\DesktopCompanionData`, outside the application directory replaced
by updates. Portable development copies retain their adjacent `user-data` folder.
The updates window can import data from an older `user-data` folder. Existing data
is preserved; restart the application to load imported values.
No player data or captures are uploaded by the application.

The compact meter's **Σ …/s** header value shows the tracked group's total damage per second
over the same fight duration used for individual rows, including saved fights.
Solo, it equals your own DPS. HEAL mode shows the group's HPS. Hover the header
for fight totals and the boss kill estimate; **⋮** opens history, reset and layout.
The header uses 27 px including its top inset and spacing (under 10% at the
280 px minimum window height). Player rows use 28 px plus a 4 px gap.
Each player has a single line: an original vector class symbol, a light name,
rounded CP, total damage/healing, a gold rate and percentage share. The muted
class-coloured bar is behind the line; the local player has a small gold edge.
Below about 312 px window width, the total moves to the hover tooltip to keep
the other values readable. Full class, CP and skill details remain in the tooltip.
At widths of about 612 px and above, more than five players are split into ranking
columns of up to five. Each column gets at least 300 px. Smaller chunks are used when they avoid scrolling.
These are ranking ranges, not confirmed raid subgroups. Narrow windows retain
a single list with scrolling when needed. The columns setting is remembered.

The bottom-left **energy icon + number** shows local Odyle energy (basic + charged).
Hover for both parts and the last server confirmation time. It uses content
resource packets, without OCR, recharge prediction or a cross-session cache.
An unknown resource or an unconfirmed character is shown as **—**. Starting
Aurum after the game may require the next server resource update or one login
to receive the initial list. Ownership uses server self records and the named
character, separately from combat identity inference. Map changes and temporary
actor ids do not erase the balance. A different named character or confirmed
server cannot display the previous character's value; a fresh full list awaits
its own self record. There is no loading-time expiry. Fight history does not
replace the current energy counter. See [energy state handling](ENERGY.md).

## Build

**Pets → Genus Insight** shows class-specific PvE DPS targets beside the game's
stat rows. A checkmark means the observed stat type matches the selected plan;
an approximation mark means an alternative. Roll values and stat caps need a
separate assessment. Toggle **Aurum → BiS sprzętu, arkan i petów**; Genus and
Arcana are automatic, while equipment keeps its Ctrl trigger. Sources and
limitations are in [BIS-RESEARCH.md](BIS-RESEARCH.md).

On Windows x64, install the .NET 10 SDK, then run:

```powershell
dotnet test Aurum.Tests/Aurum.Tests.csproj -c Release
./scripts/Build-Release.ps1 -Version 0.2.2 -Channel stable
```

The script restores pinned Velopack 1.2.161 tooling, tests, publishes a self-contained
application, builds an installer/update feed and includes a corresponding source ZIP
and SHA-256 checksums. Output is in `artifacts/releases/stable`.
Development/debug builds are not installed Velopack applications and cannot apply updates.

## Publish a version

1. Commit the final code and edit `RELEASE-NOTES.md` for that version.
2. Open **Actions → Prepare release → Run workflow**.
3. Choose a new version number and `stable` or `beta` (for example `0.3.0-beta.1`).
4. Wait for the tests/build and inspect the **draft** release and its installer/source assets.
5. Publish the draft when ready. Only published releases are visible to users' updaters.

Existing published version numbers are not reused. Ordinary commits do not publish updates.
The workflow reuses the previous channel package for delta generation when available.
An actual second-computer installation and in-game check are required before marking
a release stable. Code signing is not configured until a publisher certificate/service
is provided; see the release notes for the signing status of a build.

## Licence and attribution

The combined application is **GPL-3.0**. See [LICENSE](LICENSE), [NOTICE.txt](NOTICE.txt),
[data/NOTICE.md](data/NOTICE.md), and the files under `licenses/`.
The combat parser/engine is a modified AionMeter.Core fork from
[cyberbadger6969/aion2-dps-meter](https://github.com/cyberbadger6969/aion2-dps-meter).
The UI and local extensions are documented in the notices; this is not an exclusively
authored replacement for that upstream work. Game artwork/data retain their original
ownership. Every distributed binary release includes corresponding sources and notices.
