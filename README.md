# Ly's Net Guard

Ly's Net Guard stops unwanted connections as early as a Vintage Story dedicated server can.

> Main repository: https://gitlab.com/lyoneel/ly-vs-netguard
> Any other host that serves this repository is a mirror. Open issues
> and merge requests on GitLab.

## Overview

This mod exists because foreign addresses were sending suspicious packets at the server.
The goal is to cut that traffic off before the game spends time on a login.

A Vintage Story server already has a player whitelist: a named player who is not on it
cannot stay. That check happens after the connection is already open. Net Guard sits
earlier. When a computer tries to open a connection, the mod looks at the IP address.
Hard blocks drop on the spot. An address that is simply not on the allow lists waits until
login, so a player already on the whitelist can still get in.

Version 0.1.2 is a server-only code mod for Vintage Story 1.22.7. The mod id is
`lynetguard`. Clients do not need it. Install it on the dedicated server only.

## Features

1. Early cut-off. A known bad address, a refused range, or a refused country is cut off at
   TCP accept. The game never gets as far as asking who the player is.
2. Allow mode. On a fresh install, people on the home network can still join. Someone
   coming from the wider internet can join if they are already on the server's player
   whitelist, or if the operator has allowed their address or country. If allowed
   countries are set, that country check still applies after an allowed address.
3. Deny mode. The operator can switch to `mode` `deny`, which admits a wider-internet
   address unless a deny rule or the blacklist hits. If allowed countries are set, an
   address whose country is missing or not on that list is still refused.
4. Remembered blocks. If a client sends a bad packet and the game kicks it, Net Guard
   remembers that address and drops later tries from it until the operator lifts the block.
5. Quiet play. Players who are already in the world notice nothing. A blocked connection
   simply fails to join. Chat stays quiet about those drops unless the operator turns
   announcements on.
6. Chat read-back. Anyone who can chat can look with `/netguard status`.

## Install on the server

Ly's Net Guard goes on the dedicated server only. Players do not install it. Keep the
native player whitelist on.

1. Open the latest release and download the attached zip. The file name looks like
   `lynetguard_<version>.zip`.
   - GitLab: https://gitlab.com/lyoneel/ly-vs-netguard/-/releases/permalink/latest
   - GitHub: https://github.com/lyoneel/ly-vs-netguard/releases/latest
2. Copy that zip into the server `Mods` folder, beside `serverconfig.json`. Leave the
   zip packed.
3. Restart the server. The first boot writes `<dataPath>/ModConfig/lynetguard.json`
   with `mode` `allow`.

On GitLab, take the release asset named `lynetguard_<version>.zip`. The source-code
archives on that page are the repository, and the server cannot load them as a mod.

## How the check runs

Blacklist hits, deny ranges, and deny countries drop at accept time. Allow-mode misses wait
until identification, so a player who is currently on the native whitelist can still join
from an address that is not on the allow lists. Loopback and RFC1918 LAN addresses stay
reachable while `exempt_loopback` and `exempt_lan` stay true. Those exemptions also skip
the blacklist and the deny lists.

The native player whitelist stays on. This mod never edits `playerswhitelisted.json`.

If country lists are set and GeoIP cannot resolve a WAN address, allow-mode refuses that
address and `deny_countries` does not refuse it.

## Defaults

First boot writes `mode` `allow`. Loopback and RFC1918 LAN addresses stay reachable. Those
home addresses also skip the blacklist and the deny lists while the matching exemption stays
on. A WAN friend who is not on the player whitelist needs an entry in `allow_cidrs` or
`allow_countries`. If `allow_countries` is set, the address must also resolve to one of
those countries. A current whitelist player passes even when those lists miss.

Unknown `mode` falls back to `allow`. Invalid CIDR strings are skipped and logged.

The config file is `<dataPath>/ModConfig/lynetguard.json`. `docs/usage.md` carries every
key, including the GeoIP credentials. The license key is never logged and never printed
from `/netguard status`.

## Commands

| Form | Who | What it does |
|---|---|---|
| `/netguard` | any chatting player | Usage line |
| `/netguard status` | any chatting player | Mode in force, listed ranges and countries, and blacklist count |
| `/netguard list` | `controlserver` | Listed ranges and blocked addresses |
| `/netguard deny <cidr>` | `controlserver` | Refuse that address range |
| `/netguard allow <cidr>` | `controlserver` | Admit that address range |
| `/netguard unban <ip>` | `controlserver` | Lift a remembered block |

The server console counts as an operator. Auto-blacklist rows live in
`<dataPath>/ModConfig/lynetguard-blacklist.json` until `/netguard unban`. A shared NAT or a
buggy legitimate client can lock out a real player. Recover with `/netguard unban`.

`announce_blocks` defaults off. When it is on, a blocked IP appears in chat and on the
server console only once until the server restarts.

## GeoIP

GeoIP defaults to GeoLite2-Country. The default file is
`<dataPath>/ModConfig/lynetguard/GeoLite2-Country.mmdb`. Autodownload needs a MaxMind
license key in `geoip_license_key`. An account id, when set with the key, uses the current
MaxMind permalink and HTTP Basic auth. A custom database path goes in `geoip_database` and
disables autodownload.

Country lists need a readable database. Without one, country lookup returns nothing, and
the unresolved-WAN rule above applies.

## Boot window

Dedicated servers open sockets before mods load. A short window exists before Harmony
attaches. Until `NetGuardRuntime` loads, the patches admit every connection. A host
firewall remains a follow-up for that window.

## Architecture

`NetGuardPolicy` is the game-free refuse decision. Harmony patches and the command surface
call it. They do not reimplement the order.

Three Harmony patches attach at start:

| Patch | Target | When it runs |
|---|---|---|
| `AcceptPatch` | `TcpNetConnection.StartReceiving` | Hard blocks at TCP accept |
| `IdentificationPatch` | `ServerMain.HandlePlayerIdentification` | Whitelist pass, then allow-mode misses |
| `BadPacketPatch` | `TcpNetConnection.DisconnectForBadPacket` | Record the IP after a bad-packet kick |

`NetGuardSystem` loads config, GeoIP, and the blacklist, then hands them to
`NetGuardRuntime`. Until that load runs, the patches admit every connection. Dispose
unpatches, so removing the mod returns stock accept behaviour.

The other production files each own one job:

| File | Job |
|---|---|
| `NetGuardConfig.cs` | Config keys, defaults, and clamp on load |
| `CidrSet.cs` | IPv4 and IPv6 range matching |
| `IpAddressKey.cs` | Address normalisation |
| `WhitelistPass.cs` | Current native whitelist match at identification |
| `BlacklistStore.cs` | Persistent remembered blocks |
| `GeoIpLookup.cs` | Country lookup from the MaxMind database |
| `GeoIpDownloader.cs` | Optional GeoLite2-Country download |
| `BlockAnnounce.cs` | Once-per-IP chat and console line |
| `NetGuardCommand.cs` | Chat and console command surface |

## Quick start

Install the built folder or zip on the dedicated server only. Point the game at that Mods
folder, then restart the server. The first boot writes the config with the defaults above.
Keep the native player whitelist on.

To build from source:

```bash
git clone https://gitlab.com/lyoneel/ly-vs-netguard.git
cd ly-vs-netguard
export VINTAGE_STORY=/path/to/vintagestory      # the game install, for the assembly references
make build                                     # Releases/lynetguard and Releases/lynetguard_0.1.2.zip
make test                                      # the net guard checks: no game, no network
make link MODS_DIR=/path/to/dataPath/Mods DATA_PATH=/path/to/dataPath
```

`make link` is the deploy step for any host. `make test-server` builds, links, and boots a
local dedicated server. The boot recipes and every log assertion live in `docs/testing.md`.
`make clean` removes `bin`, `obj`, and `Releases`.

## Technology stack

| Item | Value |
|---|---|
| Game | Vintage Story 1.22.7 dedicated server |
| Language | C# on .NET 10 (`net10.0`) |
| Patching | Harmony, from the game `Lib/0Harmony.dll` |
| Country lookup | MaxMind.GeoIP2 6.2.0 |
| Build | CakeBuild from the official BasicTemplate layout |
| Tests | `tests/NetGuardTest`, game-free |
| Side | Server only (`requiredOnClient` is false) |

The shipped zip contains `lynetguard.dll`, `modinfo.json`, the MaxMind runtime assemblies,
and the matching debug files. Game assemblies stay on the server install.

## Dependencies

Build and test need Vintage Story 1.22.7 at `VINTAGE_STORY` and the .NET 10 SDK. CI downloads the official server tarball.

| Dependency | Where it comes from | Role |
|---|---|---|
| `VintagestoryAPI` | game install | Mod API |
| `VintagestoryLib` | game install | Server connection types the patches target |
| `0Harmony` | game `Lib/` | Accept, identification, and bad-packet patches |
| `Newtonsoft.Json` | game `Lib/` | Config JSON |
| MaxMind.GeoIP2 6.2.0 | NuGet | Country lookup, copied into the mod output |
| Cake.Frosting 6.1.0 | NuGet, Cake host only | Build tool, not shipped in the zip |
| Cake.Json 7.0.1 | NuGet, Cake host only | Build tool |
| Newtonsoft.Json 13.0.4 | NuGet, Cake host only | Build tool |

The Cake host pins live in `AGENTS.md`. A Cake vulnerability stays in the build tool. It is
not copied into the shipped mod zip.

## Extensibility

Add a refuse rule in `NetGuardPolicy` and pin it in `tests/NetGuardTest`. Keep game types
out of that file. A new Harmony target belongs in its own patch class, and `Dispose` must
still unpatch. Do not edit `playerswhitelisted.json`. Do not log the GeoIP license key.

## Documentation

| File | Audience |
|---|---|
| `docs/usage.md` | Operator: every config key, command, blacklist, GeoIP, and the boot window |
| `docs/release-notes.md` | Player: what changed, with no flag names |
| `docs/testing.md` | Developer: game-free harness and local dedicated-server boots |
| `CHANGELOG.md` | Public version history |
| `CONTRIBUTING.md` | Contributor setup, tests, and merge requests |
| `CODE_OF_CONDUCT.md` | States that this repository has no code of conduct |
| `AGENTS.md` | Developer: architecture rules, hard rules, and official template updates |
| `LICENSE` | MIT |

## License

MIT. See [LICENSE](LICENSE).
