# How Long Did I Sleep? (HLDIS)

Client + server Vintage Story mod. When a player joins, they receive a chat message with:

- the in-game time elapsed since their last visit:
  - under 1 day: "less than a day";
  - under a month: number of whole days ("8 days");
  - one month to under a year: months rounded to the nearest half month ("2 and a half months");
  - one year or more: years and remaining whole months ("1 year and 3 months", "2 years");
- the part of the season at their position: early, mid or late spring / summer / autumn / winter, without the exact month.

The server owner can change the units and every text: see [Configuration](#configuration).

The message is translated client-side (`assets/hldis/lang/en.json`, `fr.json`) according to the player's language.

## Versions

| Component | Version |
|---|---|
| Vintage Story (compile-time API, minimum version) | 1.22.8 |
| Vintage Story pre-release also tested | 1.23.0-pre.5 (server side only) |
| Framework | net10.0 (same as `VintagestoryAPI.dll` 1.22.8) |
| SDK | .NET 10 (`global.json`: 10.0.100, `latestFeature`) |

## Configuration

The server writes `ModConfig/hldis.json` in its data folder on first start. Edit it, then restart the server. Clients have nothing to configure: the server sends them its settings when they join.

| Setting | Default | Effect |
|---|---|---|
| `ShowFirstVisitMessage` | `true` | Show the message on a player's first visit. |
| `MinimumDaysAway` | `0` | No message for absences shorter than this many in-game days. `1` hides "less than a day". |
| `ShowWeeks` | `false` | Use weeks (7 days) from 7 days up to a month, as version 1.0.0 did. |
| `ShowHalfMonth` | `false` | Say "half a month" from half a month, and "1 month" from three quarters of a month. |
| `ShowMonths` | `true` | Use months from one month. When off, days (or weeks) continue up to a year. |
| `ShowYears` | `true` | Use years from one year. When off, months continue. |
| `ShowHalves` | `true` | Round weeks and months to the nearest half ("2 and a half months") instead of a whole number. |
| `ShowMonthsWithYears` | `true` | "1 year and 3 months" instead of "1 year". |
| `ShowSeasonPart` | `true` | "early autumn" instead of "autumn". |
| `Texts` | empty | Your own texts, per language. |

### Texts

`Texts` holds one block per language code (`en`, `fr`, `de`, `pt-br`...), plus `default` for every language without its own text. A text is looked up in the player's language, then in `default`, then in the mod's translations. An empty text (`""`) counts as missing.

```json
"Texts": {
  "default": {
    "wakeup": "Welcome back, {player}! You've been away for {elapsed}. It is now {season}."
  },
  "fr": {
    "wakeup": "Bon retour, {player} ! Votre absence a duré {elapsed}. Nous sommes {season}."
  }
}
```

| Text | Shown | Placeholders |
|---|---|---|
| `wakeup` | after an absence of a day or more | `{elapsed}`, `{season}`, `{player}`, `{days}` |
| `wakeup-short` | after less than a day | `{season}`, `{player}`, `{days}` |
| `wakeup-first` | on the first visit | `{season}`, `{player}` |

`{days}` is the whole number of days, whatever the units shown. The wording of durations and seasons can be replaced too, with any other key of [`en.json`](HLDIS/assets/hldis/lang/en.json), for example `"elapsed-days": "{count} sunrises"` or `"season-early-fall": "the first days of harvest"`. The server log warns about unknown keys. If the file is not valid JSON, the server logs an error, leaves the file as it is and uses the default settings.

### Examples

A partial file is enough: any missing setting keeps its default. The messages below assume 9-day months and early autumn.

**Default** (`{}`)

| Absence | Message |
|---|---|
| under a day | You slept for less than a day. It is early autumn. |
| 8 days | You slept for about 8 days. It is early autumn. |
| 23 days | You slept for about 2 and a half months. It is early autumn. |
| 140 days | You slept for about 1 year and 4 months. It is early autumn. |

**Weeks, as in version 1.0.0**: 8 days gives "1 week"; with 30-day months, 20 days gives "3 weeks".

```json
{ "ShowWeeks": true }
```

**Custom welcome message with half months**: 5 days gives "Welcome back! You've been away for half a month. It is now early autumn."

```json
{
  "ShowHalfMonth": true,
  "Texts": {
    "default": {
      "wakeup": "Welcome back! You've been away for {elapsed}. It is now {season}."
    }
  }
}
```

With `default`, every player sees this sentence, but durations and seasons stay in the player's own language. Add a block for a language to translate the sentence too.

**Short and simple**: 23 days gives "You slept for about 3 months. It is autumn.", 140 days gives "1 year".

```json
{
  "ShowHalves": false,
  "ShowMonthsWithYears": false,
  "ShowSeasonPart": false
}
```

**Days only**: 140 days gives "140 days".

```json
{
  "ShowMonths": false,
  "ShowYears": false
}
```

**Roleplay server**: nothing on the first visit or under a day, and its own vocabulary. 13 days gives "Anna wakes after a moon and a half. It is harvest time."

```json
{
  "ShowFirstVisitMessage": false,
  "MinimumDaysAway": 1,
  "Texts": {
    "en": {
      "wakeup": "{player} wakes after {elapsed}. It is {season}.",
      "elapsed-day": "one night",
      "elapsed-days": "{count} nights",
      "elapsed-month": "one moon",
      "elapsed-month-half": "a moon and a half",
      "elapsed-months": "{count} moons",
      "elapsed-months-half": "{count} and a half moons",
      "season-early-fall": "harvest time"
    }
  }
}
```

## How it works

- **Server**: when the player enters the game (`PlayerNowPlaying`), compares `Calendar.TotalDays` with the date stored for that player, then sends a network packet (channel `hldis`). The date is updated on disconnect and on every world save (`GameWorldSave`) for connected players. It is stored in the world save (key `hldis-lastseen`).
- **Client**: picks the texts (server configuration, then translations) and shows the message in chat.
- **Season**: computed from `GetSeasonRel` at the player's position (hemisphere and `SeasonOverride` included). Season boundaries match those of `GameCalendar.GetSeason` in game version 1.22.8; each season is split into thirds.
- A week is always 7 in-game days. Months follow the world's "days per month" setting (sent by the server), and a year is 12 months, as in the game calendar. With weeks enabled and a month shorter than 7 days, the week step is skipped.

The mod is required on both sides (`requiredOnClient` and `requiredOnServer`).

## Limitations

- The game calendar stops while nobody is online, unless the server's `PassTimeWhenEmpty` setting is on (it is off by default). On a server where you play alone, and in singleplayer, the message will almost always say "less than a day"; time passes during your absence only while other players are online, or if `PassTimeWhenEmpty` is on.
- First visit to a world: only the season is shown.
- If the server crashes, the absence is counted from the last world save.

## Building

Requirements: .NET 10 SDK and an unmodified Vintage Story 1.22.8 client or server folder (game DLLs are not included in this repository). A folder patched by Optimum does not work for the tests.

The build scripts compile the mod in Release and write a ready-to-install ZIP to `dist/hldis_1.1.0.zip`, containing `HLDIS.dll`, `HLDIS.pdb`, `modinfo.json`, `modicon.png` and `assets/`. Copy it into the `Mods` folder of both the client and the server.

Linux / macOS / Git Bash:

```bash
./build.sh /path/to/vintagestory
```

Windows PowerShell or PowerShell 7 (any OS):

```powershell
./build.ps1 -GamePath "C:\path\to\Vintagestory"
```

Without a path, both scripts use the `VINTAGE_STORY` environment variable. Add `--test` (`build.sh`) or `-Test` (`build.ps1`) to run the Atlas test suite first. On Windows, if PowerShell blocks the script, run it with `powershell -ExecutionPolicy Bypass -File build.ps1`.

The ZIP content is defined by the `PackageMod` target in `HLDIS/HLDIS.csproj`, so a plain `dotnet build HLDIS/HLDIS.csproj -c Release -p:VintageStoryPath=...` produces the same archive.

## Tests

`HLDIS.Tests` uses [Atlas](https://github.com/Pixnop/Atlas) (`Pixnop.Atlas.XUnit` 0.17.0-rc.2, the first line that runs on 1.23 pre-releases): `dotnet test` boots a real headless Vintage Story server in the test process, stages the mod, joins test players and captures the packets the server sends them. No client and no manual server setup are needed.

- `WakeUpScenarios`: first join (season only), rejoin after 10 in-game days, rejoin with no time added, default settings sent, `MinimumDaysAway`.
- `PersistenceScenarios`: the last-seen date survives a real server restart (`RestartWorld`).
- `FormattingTests`: unit choice and rounding for each setting, season thirds (no server boot).
- `MessageTests`: final text from the configuration to the client, language fallback, placeholders, translation files (no server boot).

```bash
VINTAGE_STORY="C:/path/to/Vintagestory-1.22.8" dotnet test HLDIS.Tests/HLDIS.Tests.csproj
```

`VINTAGE_STORY` must point at the game folder (the one holding `VintagestoryLib.dll`), both to build and to run the tests. Atlas runs the server side only, so the client handler (reading the game language, chat display) is not covered.

## Verification status

- Build against the 1.22.8 API: successful.
- Test suite, server side and message text: all passing on Vintage Story 1.22.8. On 1.23.0-pre.5, all passing too (run before the README examples test was added).
- Chat display on a real client, Optimum and Stratum: **not tested**.

## License

MIT, see [LICENSE](LICENSE).
