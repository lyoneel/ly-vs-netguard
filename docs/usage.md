# Using Ly's Net Guard

Install `lynetguard` on the dedicated server only. The native player whitelist stays on.
A player with a current whitelist entry passes Net Guard even when their IP is not on the
allow lists. Blacklist hits, deny ranges, and deny countries still drop at accept, before
the game knows the player.

## Config

The file is `<dataPath>/ModConfig/lynetguard.json`. First boot writes these defaults:

| Key | Default | Meaning |
|-----|---------|---------|
| `mode` | `allow` | `allow` refuses a WAN address that matches no allow CIDR and no allow country, unless the identifying player is currently on the native whitelist. If `allow_countries` is set, the address must also resolve to one of those countries. `deny` admits unless a deny rule or the blacklist hits. If `allow_countries` is set, `deny` still refuses a WAN address whose country is missing or not on that list. |
| `allow_cidrs` | `[]` | IPv4 or IPv6 CIDR strings admitted in allow-mode. |
| `deny_cidrs` | `[]` | CIDR strings refused in either mode. |
| `allow_countries` | `[]` | ISO 3166-1 alpha-2 codes. In allow-mode a WAN address must match a CIDR or one of these countries. When this list is set, the country must also match, even after a CIDR hit. In deny mode a set list still refuses a WAN address whose country is missing or not listed. |
| `deny_countries` | `[]` | ISO codes refused when GeoIP can resolve them. |
| `geoip_database` | empty | Empty uses `<dataPath>/ModConfig/lynetguard/GeoLite2-Country.mmdb`. A non-empty path is a custom database and disables autodownload. |
| `geoip_account_id` | empty | When set with the license key, autodownload uses the current MaxMind permalink and HTTP Basic auth. |
| `geoip_license_key` | empty | Required for autodownload. Never logged. |
| `auto_blacklist` | `true` | After an invalid packet, oversized packet, or invalid packet id, record the IP. |
| `exempt_loopback` | `true` | `127.0.0.1` and `::1` skip auto-blacklist, the blacklist, the deny lists, and allow-mode refusal. |
| `exempt_lan` | `true` | `10.0.0.0/8`, `172.16.0.0/12`, and `192.168.0.0/16` get the same exemption. |
| `announce_blocks` | `false` | When true, global chat and the server console show `lynetguard: blocked <ip> from <country>` the first time that IP is refused in the current process. Later refuses of that IP stay silent. A restart allows one more line for that IP. |

Unknown `mode` falls back to `allow`. Invalid CIDR strings are skipped and logged.

## Commands

| Form | Who |
|------|-----|
| `/netguard` | any chatting player |
| `/netguard status` | any chatting player |
| `/netguard list` | `controlserver` |
| `/netguard deny <cidr>` | `controlserver` |
| `/netguard allow <cidr>` | `controlserver` |
| `/netguard unban <ip>` | `controlserver` |

The server console counts as an operator. `status` never prints `geoip_license_key`.

## Blacklist

Auto-blacklist rows live in `<dataPath>/ModConfig/lynetguard-blacklist.json` until
`/netguard unban`. Loopback and LAN stay exempt while the matching flag is true.

A shared NAT or a buggy legitimate client can lock out a real player. Recover with
`/netguard unban`.

## GeoIP

Default file: `<dataPath>/ModConfig/lynetguard/GeoLite2-Country.mmdb`.

Autodownload URLs:

- Account id set: `https://download.maxmind.com/geoip/databases/GeoLite2-Country/download?suffix=tar.gz` with Basic auth `account_id:license_key`
- License key only: `https://download.maxmind.com/app/geoip_download?edition_id=GeoLite2-Country&license_key=KEY&suffix=tar.gz`

GeoLite accounts may make 30 direct downloads in 24 hours. HEAD checks for Last-Modified do
not count. Destroy outdated databases within 30 days of a new release. GeoLite Country
updates Tuesday and Friday.

If country lists are set and GeoIP cannot resolve a WAN address, allow-mode refuses that
address and `deny_countries` does not refuse it.

## Boot window

Dedicated servers open sockets before mods load. A short window exists before Harmony
attaches. A host firewall remains a follow-up for that window.

## Chat announce

`announce_blocks` defaults off. When it is true, each distinct blocked IP can produce one
global-chat line and the same line on the server console per process. Later reconnects from
that IP stay silent until restart.
