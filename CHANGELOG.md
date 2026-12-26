# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog 2.0.0](https://keepachangelog.com/en/2.0.0/),
and this project adheres to [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html).
The version lives in `lynetguard/modinfo.json`.

## [Unreleased]

## [0.1.2] - 2026-12-26

Patch release. Play and server behaviour are the same as 0.1.1. This version
publishes the downloadable zip from a `v0.1.2` tag.

### Added

- CI on GitLab and GitHub that tests the current tree and builds the mod zip.
  Shared scripts live in `ci/`. Each forge has its own thin wrapper. The job
  downloads the official Vintage Story 1.22.7 dedicated-server tarball.
- Tag releases. A `v` tag that matches `lynetguard/modinfo.json` publishes the
  versioned zip on GitLab and GitHub.

## [0.1.1] - 2026-12-26

First public release. Everything this mod does is in this version. Earlier private
builds are not published.

Ly's Net Guard is a server-only Vintage Story 1.22.7 mod. It refuses unwanted
connections as early as the dedicated server can. The native player whitelist still
runs after a connection is admitted. This mod never edits `playerswhitelisted.json`.
Clients do not need the mod. Install it on the dedicated server only.

The mod exists because foreign addresses were sending suspicious packets at the
server. The goal is to cut that traffic off before the game spends time on a login.

### Added

- Hard blocks at TCP accept. A blacklist hit, a `deny_cidrs` match, or a
  `deny_countries` match drops the connection before the game asks who the player is.
- Deferred allow-mode misses. An address that is simply not on the allow lists waits
  until identification. A player who is currently on the native whitelist can still
  join from an address that is not on those lists.
- Default `mode` `allow`. A WAN address is admitted when it matches `allow_cidrs` or
  `allow_countries`, or when the identifying player is currently on the whitelist.
  If `allow_countries` is set, the address must also resolve to one of those countries.
  Unknown `mode` falls back to `allow`.
- `mode` `deny`. A wider-internet address is admitted unless a deny rule or the
  blacklist hits. If `allow_countries` is set, an address whose country is missing or
  not on that list is still refused.
- Loopback and RFC1918 exemptions, on by default through `exempt_loopback` and
  `exempt_lan`. Those addresses also skip the blacklist and the deny lists while the
  matching exemption stays on.
- Auto-blacklist, on by default. After an invalid packet, oversized packet, or
  invalid packet id, the IP is recorded in
  `<dataPath>/ModConfig/lynetguard-blacklist.json` until `/netguard unban`.
- GeoIP country lookup from GeoLite2-Country. The default database path is
  `<dataPath>/ModConfig/lynetguard/GeoLite2-Country.mmdb`. Autodownload needs a
  MaxMind license key. An account id, when set with the key, uses the current
  MaxMind permalink. A custom `geoip_database` path disables autodownload. The
  license key is never logged and never printed from `/netguard status`.
- Unresolved WAN addresses. If country lists are set and GeoIP cannot resolve a WAN
  address, allow-mode refuses that address and `deny_countries` does not refuse it.
- Config at `<dataPath>/ModConfig/lynetguard.json`. First boot writes the defaults.
  Invalid CIDR strings are skipped and logged.
- `/netguard` command, registered at the `chat` privilege. Any chatting player can
  run `/netguard` and `/netguard status`. `list`, `deny`, `allow`, and `unban` need
  `controlserver`. The server console holds every privilege.
- Optional `announce_blocks`, off by default. When on, a blocked IP appears in chat
  and on the server console only once until the server restarts.
- Harmony patches on `TcpNetConnection.StartReceiving`,
  `ServerMain.HandlePlayerIdentification`, and
  `TcpNetConnection.DisconnectForBadPacket`. Dispose unpatches, so removing the mod
  returns stock accept behaviour.
- Game-free harness in `tests/NetGuardTest`. `make test` pins normalize, CIDR,
  policy, blacklist, GeoIP path selection, once-per-IP announce, deferred allow-mode
  misses, and whitelist matching.
- Operator guide in `docs/usage.md`, player notes in `docs/release-notes.md`,
  local dedicated-server boot recipes in `docs/testing.md`, a contributor
  guide in `CONTRIBUTING.md`, and `CODE_OF_CONDUCT.md`.

### Notes

- Dedicated servers open sockets before mods load. A short window exists before
  Harmony attaches. Until the runtime loads, the patches admit every connection. A
  host firewall remains a follow-up for that window.
- A shared NAT or a buggy legitimate client can lock out a real player. Recover with
  `/netguard unban`.

### Release statistics

| Measure | Value |
|---------|-------|
| C# source lines | 1210 across 16 files |
| Harness checks | 29 |
| Game | Vintage Story 1.22.7, `net10.0` |
| Direct game references | `VintagestoryAPI`, `VintagestoryLib`, `0Harmony`, `Newtonsoft.Json` |
| NuGet | MaxMind.GeoIP2 6.2.0 |
| Side | Server only |
| License | MIT |
