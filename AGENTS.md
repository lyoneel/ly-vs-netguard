# ly-netguard

Rules for agents working in this repository. This repository is self-contained:
build, test, and official-template updates are described here.

## Session start

1. Pull first: `git pull --ff-only` inside this folder.
2. The mod id, project folder, assembly, Cake ProjectName, Makefile MOD_ID, and
   `lynetguard.sln` are `lynetguard`.

## Version

When this repository is updated, bump `version` in `lynetguard/modinfo.json` by at
least the minor number and reset the patch number to 0. `0.1.2` becomes `0.2.0`.
A major bump is allowed for a major release. A patch-only bump does not satisfy
this rule. Put the new version first in `docs/release-notes.md`. The release zip
name follows the new version.

## Build and verify

1. `make test` first: the game-free harness in `tests/NetGuardTest` compiles the Phase 3
   policy sources and pins normalize, CIDR, policy, blacklist, GeoIP path selection,
   once-per-IP block announce, deferred allow-mode misses, and whitelist matching.
2. `make build` next (`./build.sh`, CakeBuild). `make clean` removes `bin`, `obj`,
   `Releases` and the test output.
3. Behaviour behind the game is pinned only by the headless boots in `docs/testing.md`,
   run against a local dedicated server and read back from `data/Logs/server-main.log`.
4. Never test against a live production server, and never deploy to it from a development
   checkout.
5. `bin/`, `obj/`, `Releases/` and `ModConfig/` are generated or runtime output and are
   never committed. The runtime config lives in `<dataPath>/ModConfig/lynetguard.json`.
6. `make link` and `make test-server` need `MODS_DIR` and `DATA_PATH` for the server under
   test. `VINTAGE_STORY` must point at the game install.
7. CI lives in `ci/build.sh`, with thin wrappers in `.gitlab-ci.yml` and
   `.github/workflows/ci.yml`. Each forge reads its own wrapper.
   `ci/game-version` pins Vintage Story 1.22.7. When `VINTAGE_STORY` is unset, CI
   downloads the official dedicated-server tarball and checks `ci/game-sha256`.
   Pipelines run on merge requests, `master`, `public`, and tags.
   A tag `v` plus the `modinfo.json` version publishes the zip as a forge release.

## Hard rules

1. Harmony patches `TcpNetConnection.StartReceiving`, `DisconnectForBadPacket`, and
   `ServerMain.HandlePlayerIdentification`. Dispose unpatches so removing the mod returns
   stock accept behaviour. A current whitelist player passes Net Guard at identification.
2. Never log `geoip_license_key`, never print it from `/netguard status`, and never put it
   in a chat reply.
3. `/netguard status` and a bare `/netguard` stay open to any chatting player. `list`,
   `deny`, `allow`, and `unban` require `controlserver`.
4. `announce_blocks` defaults to false. When it is true, chat and the server console announce
   a blocked IP only once per normalized IP per process.
5. Log and chat replies start with `lynetguard: ` and carry no curly braces.
6. Target framework is net10.0. `modinfo.json` keeps `side` as `server` and
   `requiredOnClient` as false, and `ShouldLoad` is true only for the server side.

## Official template and Cake updates

Run this when Anego publishes a newer Vintage Story mod template, when the game moves to a
new .NET target, or when restore reports a NuGet vulnerability in the Cake host.

Run it when any of these is true:

1. A `make build` restore prints `NU1903` or `NU1904` for a Cake transitive package
   such as `NuGet.Common`, `NuGet.Packaging`, or `NuGet.Protocol`.
2. The installed or published template versions move:
   `VintageStory.Mod.BasicTemplate`, `VintageStory.Mod.Templates`.
3. The game or the wiki says the target framework changed.
4. `dotnet list ZZCakeBuild/CakeBuild.csproj package --outdated` shows a newer
   `Cake.Frosting` than the pin recorded below.

A vulnerability in the Cake host stays in the build tool. It is not copied into the
shipped mod zip. Still refresh it: restore warnings hide real mod warnings, and the
official template is the supported pin.

Read these live. Do not trust a remembered version number.

| Source | What it pins |
|--------|----------------|
| NuGet `VintageStory.Mod.BasicTemplate` | `ZZCakeBuild/` layout used by this repository |
| NuGet `VintageStory.Mod.Templates` | `CakeBuild/` layout of the full `vsmod` template |
| GitHub `anegostudios/VSdotnetModTemplates` | source of those NuGet packages |
| GitHub `anegostudios/vsmodtemplate` | older sample repo; confirm it still matches the NuGet package |
| Wiki [Preparing For Code Mods](https://wiki.vintagestory.at/Modding:Preparing_For_Code_Mods) | .NET SDK and target-framework migration notes |

```bash
curl -fsSL https://api.nuget.org/v3-flatcontainer/vintagestory.mod.basictemplate/index.json
curl -fsSL https://api.nuget.org/v3-flatcontainer/vintagestory.mod.templates/index.json
```

Unpack the newest BasicTemplate package into a scratch directory and read the Cake project:

```bash
# replace VERSION with the newest value from the index
curl -fsSL -o /tmp/vs-basic.nupkg \
  "https://api.nuget.org/v3-flatcontainer/vintagestory.mod.basictemplate/VERSION/vintagestory.mod.basictemplate.VERSION.nupkg"
unzip -p /tmp/vs-basic.nupkg content/VintageStoryBasicMod/ZZCakeBuild/CakeBuild.csproj
unzip -p /tmp/vs-basic.nupkg content/VintageStoryBasicMod/ZZCakeBuild/Program.cs
unzip -p /tmp/vs-basic.nupkg README.md
```

Also read the template `*.csproj`, `Properties/launchSettings.json`, `build.sh`,
`build.ps1`, and `modinfo.json`. Take any README or wiki upgrade instruction into
account before editing this repository.

Adopt from the official template:

1. `ZZCakeBuild/CakeBuild.csproj` target framework.
2. Cake package pins: `Cake.Frosting`, `Cake.Json`, `Newtonsoft.Json`.
3. `AppendTargetFrameworkToOutputPath` on the Cake project when the template sets it.
4. `ZZCakeBuild/Program.cs` task graph, after keeping this repository's `ProjectName`.
5. `build.sh` and `build.ps1`, which must stay the standard one-liners.
6. The mod project's `TargetFramework`, matching the shipped game assemblies.
7. `Properties/launchSettings.json` when the template changes the client or server
   launch line.

Keep this repository's own shape even when a fresh template differs:

1. References stay limited to what the mod code imports.
2. `<Private>false</Private>` stays lower case.
3. `modinfo.json` keeps the local key order and the measured game dependency.
4. Do not turn on `<Nullable>enable</Nullable>` as part of a Cake sweep.
5. Makefile, ignore block, tests, and docs stay as they are unless the template
   change actually requires a plumbing edit.
6. A mod id or solution rename stays its own change.

If a vulnerability is reported and the official template has not moved yet, still
raise Cake only as far as a released Cake version whose `NuGet.*` pins clear the
advisory, then record that pin below. Prefer the official template pin when it
already clears the advisory. Do not bump a single transitive package such as
`NuGet.Common` under an older `Cake.Frosting`. `Cake.NuGet` owns that version.

After the pin change:

1. `git pull --ff-only`
2. `make test`
3. `make build`
4. Confirm restore no longer reports the advisory that started the update.
5. Confirm `Releases/lynetguard/` and `Releases/lynetguard_<version>.zip` exist.
6. Update the pin table below.

Never test against a live production server as part of this update.

Current recorded pins, last measured against the official 1.22 templates:

| Item | Pin |
|------|-----|
| Template packages | `VintageStory.Mod.BasicTemplate` 1.22.1, `VintageStory.Mod.Templates` 1.22.0 |
| Cake host TFM | `net10.0` |
| `Cake.Frosting` | 6.1.0 |
| `Cake.Json` | 7.0.1 |
| `Newtonsoft.Json` | 13.0.4 |
| Cake `NuGet.*` | 7.3.0 through Cake.Frosting 6.1.0 |
