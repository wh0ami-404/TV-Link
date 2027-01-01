# TV Link for Samsung Tizen

[Инструкция на русском](README_RU.md) · **[Download TVLink.wgt](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.2/TVLink.wgt)** · **[Download Windows x64 ZIP](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.2/TV-Link-Windows-x64.zip)** · [Report compatibility](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml) · [Architecture](docs/architecture.md)

**Open YouTube on a Samsung TV through your iPhone or Windows PC.** Pick the connection with your remote. The TV plays the video. With the phone option, you can turn the PC off after setup.

![TV Link on Samsung Tizen — computer and iPhone options](docs/menu-en.png)

## Before you install

- You need a Tizen TV that allows Cobalt launches and your own HTTP CONNECT proxy on the same trusted LAN. No router changes required.
- An owner tested playback and seeking via both iPhone and Windows on a Samsung M70H with Tizen 10 using TV Link Beta 1.0.2. Other firmware may block the launch.
- Addresses stay in local storage on your TV. The widget ships without any configured endpoints, credentials or subscription.
- **Press Up on the home screen** to switch between English and Russian. Choose a device with Left or Right, press Down to edit, then OK to save and OK again to launch.

## Which download?

For phone playback, download **TVLink.wgt** only. The **Windows x64 ZIP** includes that same widget, the optional tray app and START.txt. The Windows app is unsigned. No VPN service is included.

## Install

1. [Download the unsigned widget](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.2/TVLink.wgt) or run `python build.py` from the repository root with Python 3.9+ to build `dist/TVLink.wgt`.
2. On your TV, follow [Samsung’s developer mode instructions](https://developer.samsung.com/smarttv/develop/getting-started/using-sdk/tv-device.html). Enter the development PC’s LAN address and restart the TV.
3. Sign the widget for your own device with a Samsung certificate and install it. The original setup used [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) and its local file install option with Samsung partner signing. Review permissions before authorizing a third-party tool. Keep your certificate, keys and account details private.
4. Open **TV Link Beta** under Apps. Leave the stock YouTube tile installed. Opening it directly does not apply the TV Link selection.

## Choose a connection

**Phone only.** The TV option is labeled iPhone. Other phones need a LAN-accessible HTTP CONNECT proxy that works in the background. Only iPhone has been tested. Connect the phone and TV to the same trusted LAN. Enable [LAN connections in Happ](https://www.happ.su/main/ru/faq/local-network-connections) or use another HTTP CONNECT proxy. Reconnect after changing the setting. Enter the phone’s local IP and the port that actually accepts HTTP CONNECT. One tested setup accepted HTTP on 10808. A SOCKS-only port will not work. The phone needs to stay connected while watching. Check background operation by locking it and starting a different video.

**Windows x64 (.NET Framework 4.8).** Extract the whole portable ZIP to a writable folder and run **TVLinkTray.exe**. Node.js is bundled. For source builds install Node.js 22+ and run `windows\build.cmd`. Enter the TV's current IP. The PC address is selected automatically. On Samsung, open All Settings → Connection or General → Network → Network Status → IP Settings. Copy IP Address without a port. Leave the TV settings unchanged. Start your HTTP CONNECT proxy on PC loopback. Use Advanced network settings only to change the PC address, TV Link port (48763 on the TV) or local proxy port (10809 on the PC only). Save and select Computer on the TV. Enter the PC address and TV Link port shown in the dialog. Reopen setup from the tray triangle. For automatic start, add a shortcut with `--auto` to `shell:startup`.

Pairing stores a hash of the TV identifier locally and checks Samsung's API on port 8001 when the TV connects. Both IPs must share the first three octets. Uncheck the option for fixed-IP mode if unsupported. Never share your config.json.

![Windows setup with example addresses](docs/windows.png)

If the relay port is busy, choose a free port and enter the same number on the TV. The indicator checks the local port only. Verify playback by starting and seeking through a new video.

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
- The relay checks destination domains and either a fixed source IP or a TV identifier cached for 30 seconds. Neither protects against impersonation. Restrict any firewall exception to the TV. Check addresses again after DHCP changes or switching between Wi-Fi and Ethernet.
- A successful launch does not prove that the video is playing. Try a new video and seek. If switching fails, exit the player fully and reopen TV Link.
- No VPN credentials, signed builds or proxy subscription are included. Use services you are authorized to access.

## Tests

Run `node --test tests/*.test.cjs` with Node.js 24. Tests exercise the remote, saved settings and a local CONNECT stub. See [developer notes](AGENTS.md) for the hardware checklist.

## Does your TV work?

[Share a compatibility report](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml) even if it worked on the first try. A new video and a seek with the computer off are especially useful checks. Omit IP addresses, serial numbers, sign-in codes and subscription links.

Independent project. No affiliation with Samsung, Google or Happ.
