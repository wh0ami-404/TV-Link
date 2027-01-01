# TV Link for Samsung Tizen

[Инструкция на русском](README_RU.md) · [Architecture](docs/architecture.md)

Use a Samsung remote to open the YouTube TV interface through a proxy on your home network. Choose a phone with an HTTP proxy or a Windows relay. The phone path works independently of the PC. The TV plays the video.

![TV Link menu with Computer and iPhone options](docs/menu.png)

**Experimental.** The original configuration played video on a Samsung M70H running Tizen 10. The portable build adds full IPv4 editing and a separate app ID. It has passed local tests but still needs hardware verification. The UI is in Russian. The launcher depends on a firmware-specific Cobalt target that may be missing or restricted on another TV. This is an independent project with no affiliation to Samsung, Google or Happ.

## Build and install

1. Use Python 3.9+ from the repository root. Run `python build.py`. This produces an **unsigned** `dist/TVLink.wgt` using only the Python standard library.
2. On your TV, follow [Samsung’s developer mode instructions](https://developer.samsung.com/smarttv/develop/getting-started/using-sdk/tv-device.html). Enter the development PC’s LAN address and restart the TV.
3. Sign the widget for your own device with a Samsung certificate and install it. The original setup used [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) and its local file install option with Samsung partner signing. Review permissions before authorizing a third-party tool. Keep your certificate, keys and account details private.
4. Open **TV Link** under Apps. Leave the stock YouTube tile installed. Opening it directly does not apply the TV Link selection.

## Choose a connection

**Phone only.** Connect the phone and TV to the same trusted LAN. Enable [LAN connections in Happ](https://www.happ.su/main/ru/faq/local-network-connections) or use another HTTP CONNECT proxy. Reconnect after changing the setting. Enter the phone’s local IP and the port that actually accepts HTTP CONNECT. One tested setup accepted HTTP on 10808. A SOCKS-only port will not work. The phone needs to stay connected while watching. Check background operation by locking it and starting a different video.

**Windows.** Install Node.js 22+ on PATH. The optional tray app uses Windows x64 with .NET Framework 4.8. In `windows`, run `build.cmd` to compile the tray and initialize `config.json`. Set `pc` and `tv` to your devices’ private IPv4 addresses. Set `port` to the relay port and `upstream` to the HTTP proxy port on PC loopback. Start your local proxy and run `TVLinkTray.exe`. To start at sign-in, add a shortcut to the EXE with argument `--auto` in `shell:startup`. Alternatively copy `config.example.json` to `config.json`, edit it and run `node tv-link.cjs` directly. Use one method at a time.

## Remote controls

| Key | Action |
| --- | --- |
| Left / right | Choose Computer or iPhone |
| Down | Edit selected address |
| Left / right while editing | Move between digits |
| Up / down or number keys | Change a digit |
| OK | Save, then OK again to open |
| Back | Cancel edit or exit |

Enter three digits per IP octet and five per port. For example, enter `010.000.000.012 : 08080` for `10.0.0.12:8080`. Use the relay port for the PC and the phone’s own HTTP port for the phone. The last accepted launch is remembered.

## Limits and safety

- Use a trusted network. LAN sharing may expose the phone proxy to other devices. Disable it on public networks. Never forward the relay port to the internet.
- The Windows relay checks source IP and destination domains. An IP check is not strong authentication. Restrict any firewall exception to the TV. Check addresses again after DHCP changes or switching between Wi-Fi and Ethernet.
- A successful launch does not prove that the video is playing. Try a new video and seek. If switching fails, exit the player fully and reopen TV Link.
- No VPN credentials, signed builds or proxy subscription are included. Use services you are authorized to access.

## Tests

Run `node --test tests/*.test.cjs` with Node.js 24. Tests exercise the remote, saved settings and a local CONNECT stub. See [developer notes](AGENTS.md) for the hardware checklist.
