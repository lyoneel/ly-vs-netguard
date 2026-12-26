# Testing Ly's Net Guard

Two verification surfaces:

1. `make test` pins normalize, CIDR, policy, blacklist, GeoIP path selection, once-per-IP
   announce, deferred allow-mode misses, and whitelist matching with no game involved.
2. The boots below pin Harmony accept refusal, auto-blacklist, command privilege, and chat
   announce on the local test instance.

## The instance

Every boot runs against a local dedicated server, never against a live production server.
Pass that server's paths as `MODS_DIR` and `DATA_PATH`.

| | |
|---|---|
| Instance | a local dedicated server data path |
| Data path | `DATA_PATH` |
| Log to assert on | `data/Logs/server-main.log` under `DATA_PATH` |
| Mod load path | `MODS_DIR`, which holds the `make link` symlink |
| Port | 42420 (`localhost:42420`) |

This device connects as loopback. Default `exempt_loopback` true skips auto-blacklist and
allow-mode refusal for that address.

## Boot shape

```bash
rm -f "$DATA_PATH/Logs/server-main.log" "$DATA_PATH/Logs/server-crash.log"
{ sleep 90
  echo '/netguard status'; sleep 6
  echo '/stop'; sleep 45
} | "$VINTAGE_STORY/VintagestoryServer" --dataPath "$DATA_PATH" --addModPath "$MODS_DIR" --append \
  > /tmp/vs-netguard-boot.log 2>&1
```

Delete the logs first. Never kill the server; only `/stop`. Never use a live production
server. Piped console replies may miss `server-main.log`; if they do, assert the stdout line
that starts with `lynetguard:`.

## Boot A, blacklist and reconnect refuse

Set `mode` to `deny` and `exempt_loopback` to false for this boot only. Default allow-mode
would refuse loopback at accept once the exemption is off, so the invalid-packet path would
never run.

1. Link the built mod. Start the server. Wait until the world is up.
2. Open a TCP connection to `127.0.0.1:42420` and send a payload that is not packet 8 or 18.
3. Assert `invalid packet received` and a `lynetguard:` blacklist line.
4. Connect again from the same address. Assert `lynetguard: refused`.
5. Restore defaults.

## Boot B, default loopback exemption

Boot with defaults. Send the same garbage payload. Assert the vanilla invalid-packet line
and assert that `lynetguard-blacklist.json` does not gain `127.0.0.1`.

## Boot C, vanilla accept

Unlink the mod and boot. A garbage connection still logs the vanilla invalid-packet line.
No `lynetguard:` line appears.

## Commands

On the server console issue `/netguard status`, `/netguard list`, `/netguard deny`,
`/netguard allow`, and `/netguard unban`.

## Boot D, announce once per IP

Set `announce_blocks` true, `mode` to `deny`, `exempt_loopback` to false, and add
`127.0.0.1/32` to `deny_cidrs`. That hard block still refuses at accept. Assert a
standalone `lynetguard: blocked` console line and `Message to all in group` plus that same
line in `data/Logs/server-main.log` after the first refuse. Reconnect from the same IP and
assert that a second `lynetguard: blocked` line for that IP is absent.

Default allow-mode with `exempt_loopback` false no longer refuses loopback at accept. The
allow-mode miss waits until identification.

A default boot asserts that announce line is absent after a refused or garbage connection.

When GeoIP is missing, the announce line uses `unknown`.
