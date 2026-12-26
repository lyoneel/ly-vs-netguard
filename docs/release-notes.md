# Release notes

Player-facing release text. Every setting and its cost lives in `docs/usage.md`.
This is the first public release. Earlier private builds are not published.

## 0.1.2

This patch publishes the downloadable zip. Play and server behaviour are the
same as 0.1.1.

## 0.1.1

First public release. Built for Vintage Story 1.22.7.

Ly's Net Guard watches who is trying to connect to the server and drops the connections
the owner does not want, before the game even asks who the player is. The game's own
player whitelist still runs after that.

A player who is currently on the server whitelist can join even when their IP address is
not on the Net Guard allow lists. The game learns the player name at login, and Net Guard
lets that listed player through. Blacklist hits, refused address ranges, and refused
countries still drop the connection before login.

### What it does

A Vintage Story server already has a player whitelist: a named player who is not on it
cannot stay. That check happens after the connection is already open. Net Guard sits
earlier. When a computer tries to open a connection, the mod looks at the IP address. Hard
blocks drop on the spot. An address that is simply not on the allow lists waits until
login, so a player already on the whitelist can still get in.

It decides from four lists the owner controls:

1. Allowed address ranges. In the shipped mode, a connection from the wider internet is
   admitted only when its address is on this list, or when its country is on the allowed
   country list. If allowed countries are set, that country check still applies after an
   allowed address.
2. Refused address ranges. An address on this list is dropped even if something else
   would have admitted it.
3. Allowed and refused countries. The mod looks up the country of a wider-internet
   address and applies those lists.
4. A remembered block list. When the game itself kicks a client for a bad packet, the
   mod records that IP address. Later connections from the same address are dropped
   until the owner lifts the block with `/netguard unban`.

Computers on the same local network, and the server talking to itself, stay reachable
on a fresh install. A friend connecting from the wider internet needs the owner to add
their address or their country, unless that player is already on the whitelist.

The shipped mode is "allow only what is listed." The owner can switch to "admit unless
refused," which lets wider-internet connections in unless a refuse list or the remembered
block list hits them.

### What you can do

If you can already join, play as usual. This mod adds no block, no item and no mob.

One command is open to anyone who can chat:

```
/netguard status              the mode in force, how many ranges and countries are
                              listed, and how many addresses are on the block list
```

Everything else belongs to whoever runs the server.

### What you notice

1. While you are playing, the world, chat and inventory stay the same.
2. A dropped connection never reaches the login screen. The client simply fails to join.
3. The player whitelist still applies after a connection is admitted.
4. Chat stays quiet about dropped connections unless the owner turns announcements on.
   When that is on, the first drop of an address can appear once as
   `lynetguard: blocked <address> from <country>`. Later tries from the same address
   stay silent until the server restarts.

If you suddenly cannot join, ask whoever runs the server. A shared home-network address, or
a client that sent a bad packet, can put a real player on the block list until they lift
it.

### For whoever runs the server

```
/netguard status              open to any player
/netguard list                control rights: the listed ranges and the blocked addresses
/netguard deny <range>        control rights: refuse that address range
/netguard allow <range>       control rights: admit that address range
/netguard unban <address>     control rights: lift a remembered block
```

The server console carries every right. The settings file is written on the first boot.
Country lookup needs a country database; the mod can download one when a license key is
set. The announcement of a dropped connection stays off until you turn it on.
