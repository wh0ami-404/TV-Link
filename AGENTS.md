# Working on TV Link

- Start with README.md and docs/architecture.md. Keep the remote UI usable without a mouse. The phone path must work when the PC is off.
- Build with `python build.py`. Only the four explicitly listed TV assets belong in the unsigned widget. Keep credentials, signed packages, logs, local endpoints, screenshots of login screens and windows/config.json out of git.
- Run `node --test tests/*.test.cjs` with Node 24. The network tests use loopback only. Keep the relay restricted to a designated TV, private LAN binding, loopback upstream and allowed CONNECT targets.
- On 64-bit Windows, run `windows\build.cmd` and check configuration parsing with `TVLinkTray.exe --check`. The latter returns 1 for invalid configuration.
- Hardware checks require a signed widget. Record TV model family, Tizen version and whether the test is simulated. Confirm cold launch, selecting both endpoints, cancellation and persistence. Play a new video, seek, lock the phone and verify phone mode with the PC off. Check cable and Wi-Fi independently. Keep the previous working build available.
