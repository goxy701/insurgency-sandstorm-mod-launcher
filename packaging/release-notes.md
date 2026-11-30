**1.17.5**

- Added GitHub and Ko-fi shortcuts above the version number.

**1.17.4**

- Added the Ko-fi cup in Settings → About. The version number checks for launcher updates.

**1.17.3**

- Local Checkpoint has a timed respawn setup in Play → Rules. The wave count and delay can be adjusted under Respawning.
- Entering a valid mod.io code turns on mods for servers started with launcher settings. The Mods card explains missing startup options and how to accept mod.io terms.
- Cleaned reports include dedicated-server mod.io status, error codes and mod counts.

**1.17.2**

- The launcher shows available updates on the main screen when it opens or when you click the version number.
- Report a problem in About now opens the report preview. Posting to GitHub fills in the issue form and copies the cleaned logs for pasting.

**1.17.1**

- The updater and project links now use the current GitHub account. If you are on an older build, close the launcher and install this ZIP once. Later releases can update from inside the app again.

**1.17.0**

- New look for the whole launcher: graphite surfaces, hairline lines and one amber colour that only marks what is selected, running or about to act. The old black-and-orange boxes are gone.
- Every control is drawn from the same set now (buttons, tabs, chips, switches, sliders, inputs, scrollbars, menus), so the pages match each other. Corners, spacing and headings are consistent.
- Each page opens with one line: what the page is, then the setting it changes. No label above the heading.
- The bottom bar shows the whole setup on one line instead of four boxes. The button says "Launch match" instead of "Start and launch", which said the same thing twice.
- Clearer wording in a few places: what the launcher types into the game console during a launch, that mutator order is the load order, and what a server start based on your own .bat file keeps or adds.
- Nothing about how the launcher behaves has changed.

**1.16.2**

- A note on the first start about the 1.16.0 revert. It is shown once, and only during the day after this release. No other changes.

**1.16.1**

- Reverts the "AI teammate respawn" setting added in 1.16.0. If you installed 1.16.0, this update puts the previous behaviour back. Nothing else changed.

**1.15.2**

- Fixes from a full audit of the code.
- A locked settings file is retried instead of resetting every setting to its default.
- Game.ini has one writer at a time: rules are no longer lost when the game restarts during a launch.
- Problem reports keep the text you typed; before, a note with words like "auth" or "token" was dropped.
- Turning "Dedicated server only" off points the big button back at the game.
- The rule slider no longer rebuilds the whole plan on every mouse move.
- The Steam server token and the game stats token are hidden until you press Show.
- A server whose mods can never load no longer has its whole log read every 10 seconds.
- Smaller fixes: an unfinished managed block keeps the Game.ini sections below it, a damaged mod file can no longer ask for huge allocations, the window search backs off, and dead code is gone. The update install step now has a test.

**1.15.1**

- The offline button is a real toggle again: it says "Go offline" while the launcher is online and "Go online" while it is offline, and it updates at once. 1.15.0 greyed it out while offline, which left no way back from the main window.

**1.15.0**

- Settings > "Dedicated server only": for a PC that only runs the server. The launcher stops looking for the game, the big button starts the server, and maps, scenarios and mutators are read from the server's own files.
- The offline button at the bottom left keeps its "Go offline" text and greys out while offline; the switch in Settings turns it back on. It now updates the moment the mode changes.
- Built-in translations: German, French, Turkish and Simplified Chinese (machine translated; corrections welcome).
- Mods: a launch now says when the game mounted none of the mods in the match. The game itself signs in to mod.io, which no launcher can do for it.
- Fixes from a full audit: a damaged mod file can no longer hang the launcher at startup, passwords with spaces are hidden in reports, an update can no longer leave the folder without an exe, and smaller hardening fixes.

**1.14.1**

- The offline switch says what a click will do: "Go offline" while the launcher is online, "Go online" while it is offline.

**1.14.0**

- Offline mode: a switch above the version, and in Settings. It says what a click does ("Go offline" / "Go online"). It stops the launcher doing anything on the internet (SteamCMD, mod.io, sending a problem report). Your mods, maps and rules are read from this PC either way, so nothing else changes.
- The launcher no longer looks for a new version every 10 minutes. It checks once when it opens, and offline mode skips that too.
- The version at the bottom left is now a button. Click it to look for a release: it is downloaded and put in place for the next start. It works with offline mode on, and offline mode stays on afterwards.

**1.13.0**

- Server: restart the server when it closes without Stop (a crash), at most 3 times in 15 minutes.
- Server: message of the day (Motd.txt), tick rate (Engine.ini), timed chat messages, unban by Steam ID.
- Epic: one unreadable manifest of another game no longer hides Sandstorm.
- Mods: a broken date in mod.io's state.json no longer drops every mod's name; a background scan that cannot read the mods folder no longer shows an error.

**1.12.2**

- Live: the game watch no longer lists every module of the running game 2.5 times a second (less CPU and fewer open handles while you play).
- RCON: a reply cut off by a timeout no longer garbles the next command's reply.
- Server: starting the server again within a minute no longer gives two mod checks and a false "no mods" warning.

**1.12.1**

- Mods: a mod the game is updating or removing during a scan no longer empties the mod list.
- Mods: one broken entry in mod.io's state.json no longer drops the names of the others or lists unsubscribed mods.

**1.12.0**

- Settings > Launching > "Use the rules in my Game.ini": your game keeps the rules, bots and AI teammates you set in Game.ini. The launcher writes and sends none; Play gives the map, scenario, lighting and mutators.
- The dedicated server still gets Play's rules (it has its own switch for its Game.ini).
- Updates: looked for every time the launcher opens, then every 10 minutes (was every 3), with the same tiny request.

**1.11.0**

- Server: keep the rules in its own Game.ini, game stats token, match mutators on the command line.
- AI teammates: the number shown is the AI you get (the game counts you too).
- Rules put back to default reach a running game; switched-off rules stay off on map loads.
- Hand edits to the map cycle, vote kick lines and Admins.txt are kept.
- Problem reports hide the server token and mod.io code; names from mod files are checked.

**1.10.0**

- Server mods work again. Since game update 1.20 the server logs in to mod.io with an e-mailed security code and loads the mods its own account is subscribed to.
- Mods card: send the code, enter it, subscribe the server's account to your mod list. Mods.txt can be imported into the list.
- The old token and Mods.txt are no longer used; the old token section is removed from the server's ini files.
- Start with your own options: paste your server's command line or import your .bat.
- Mod status also shows a refused code, mods still downloading and a server on your game's own account.

**1.9.1**

- Server page shows whether the server actually loaded its mods (reads its log).
- mod.io token is written to Engine.ini and GameUserSettings.ini and restored on every start.
- Warns before start if mods are on and no token is saved.

**1.9.0**

- Install and update the dedicated server from the Server page (SteamCMD, only when you press the button).
- Server types: Co-op, Co-op Hardcore, Co-op Frenzy, Push, Competitive.
- Join info: LAN address, ports to forward, Windows Firewall state.
- Options: vote kick, official rules.

**1.8.1**

- Saved setups keep their preset, so the next preset removes its mutators (Hardcore no longer sticks).
- Checkpoint playlists set hardcore like the official ones; mutator playlists switch mutators on.
- Free For All, Ambush and Defusal show the 5 bots the launch sends. Rule count matches the Rules tab.
- Setups on a deleted custom map or missing mod map load on the scenario's map and count as changed.
- Only the applied preset is marked in use when names repeat.

**1.8.0**

- Renamed to Sandstorm Local, Server & Mod Manager.
- A preset removes the previous preset's rules, mutators, night and hardcore.
- Saved setups replace profiles and mutator presets. Old ones are converted.
- The big button can start the dedicated server. Live is its own page.
- Installed mods lists only mods on disk.
- Preset search. Added the missing night playlists.

**1.7.0**

- Server page: run the Play match on a dedicated server, start/stop, control over RCON (players, kick/ban, chat, round restart, any command).
- Map cycle editor.
- Translations from a CSV table.
- Start the game without Steam (own exe or command).

**1.6.1**

- Fix: stuck on the class screen after launching from the main menu. The map is now opened as a typed console command.
- Cheats, AI difficulty and Live buttons go over RCON. Typing is only a fallback.
- Fix: false "no RCON" during long map loads. Mod names like "Authentic" no longer hide the map load.

**1.6.0**

- Launch and rule changes go over RCON (127.0.0.1, random password) instead of typing into the game.
- Settings: RCON status and check.
- Typing fallback verifies each key on screen.
- Extra URL options replace the launcher's value for the same key.

**1.5.1**

- Fix: versus "Fill teams with bots" could not be turned off. Official versus presets no longer turn bots off.
- Fix: stale and duplicate extra Game.ini lines.
- Fix: profile names that collide as file names (a/b, a?b, CON).
- Fix: spaces in custom mutator IDs, URL options and mode override broke the open command. Now validated.
- Live rule values accept one clean value only.

**1.5.0**

- Rules presets replace the previous preset instead of adding to it. Squad presets change bot values only.
- Squad tab. "Save setup" keeps the whole match. "Your match" column on every tab.
- Fix: read-only Game.ini. Fix: versus with team size 0 started without bots.
- Problem report from the launcher, shown in full before sending.

**1.4.0**

- Fix: Styles presets ignored versus scenarios.
- Playlists moved into Play > Rules, tagged Co-op or Versus.
- Removed presets that change nothing.

**1.3.9**

- Same as 1.3.8, published for Windows and Linux on mod.io.

**1.3.8**

- Playlists page back in the left bar. The updater installs releases rebuilt under the same version.

**1.3.7**

- Fix: Ambush and Free For All waited for players with no bots.
- Mods became a tab of Play.

**1.3.6**

- New license, see LICENSE. 1.3.5 and earlier stay MIT.

**1.3.5**

- Pages scroll at large text sizes.

**1.3.4**

- Fix: drop-downs showed a type name instead of the entry.

**1.3.3**

- Text size 90-150% (Ctrl +/-/0, Ctrl + wheel).
- Update check every 3 minutes (a HEAD request, no download unless newer).

**1.3.2**

- Report a problem on GitHub from the launcher.
- Fix: false "A keyboard key is held down".

**1.3.1**

- Plain Windows-style layout, fixed tab row, faster console.

**1.3.0**

- Self-updater, SHA-256 checked. Settings > About turns it off.
- Fixes: profile rename by letter case, key binding copies, AI difficulty compare, playlist rule counts.

**1.2.4**

- Co-op with AI teammates gets at least 8 player slots.

**1.2.3**

- Co-op starts with bBots on so AI teammates join.

**1.2.2**

- Solo-game flag no longer blocks AI teammates.
- Console: long commands, Enter fallback.
- Versus is played against bots by default.

**1.2.1**

- Fix: Enter ignored after the game window came to the front. The console is reopened before Enter.

**1.2**

- Game.ini is written by key, one line each (duplicates broke AI teammates), only while the game is closed.
- Player slots fit the AI teammates.
- Console key ` / ~ or F10. Commands wait for the loading screen.

**1.1**

- Console verified on screen before typing. F10 added automatically.
- Key binding backups with restore.
- Play and Rules merged. Fully offline. Logs and problem report.

**Download** `SandstormModLauncher-{VERSION}.zip`, extract, run `SandstormModLauncher.exe`. Windows 10/11, no installer.

Built by GitHub Actions from this tag: {RUN_URL}

**SHA-256**

```
{SHA256}
```

**Verify**

```powershell
Get-FileHash .\SandstormModLauncher-{VERSION}.zip -Algorithm SHA256
gh attestation verify .\SandstormModLauncher-{VERSION}.zip --repo {REPO}
```
