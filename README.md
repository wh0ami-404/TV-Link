# TV Link for Samsung Tizen

[Русский](README_RU.md) · **[Download for Windows x64](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.3/TV-Link-Windows-x64.zip)** · [Report compatibility](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml)

Watch YouTube on your TV through a phone or Windows PC. You need your own HTTP CONNECT proxy on your home network. In phone mode you can switch off the computer after installation.

## First install

**Download just the [Windows ZIP](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.3/TV-Link-Windows-x64.zip).** It includes the Windows app, Node.js and the TV widget. Use Windows x64 with .NET Framework 4.8 and internet access. Connect the TV and PC to the same home network. The Windows app is unsigned.

1. Extract the entire ZIP and run **TVLinkTray.exe**. If TV Link Beta 1.0.2 is already on the TV, skip to the connection instructions.
2. On Samsung, open All Settings → Connection or General → Network → Network Status → IP Settings. Enter the TV address in the Windows app and click **Install on TV**.
3. On the TV, open Apps → App Settings and enter **12345** with the remote or on-screen number pad. Enable Developer Mode. Enter **the computer address shown in the wizard** in Host PC IP without a port. Select OK and restart the TV. [Samsung instructions](https://developer.samsung.com/smarttv/develop/getting-started/using-sdk/tv-device.html).
4. Select **Check and install**. TV Link downloads [Apps2Samsung 3.3.1](https://github.com/Apps2Samsung/Apps2Samsung/releases/tag/v3.3.1) from GitHub (about 36 MB), verifies the files and checks installed apps. If missing, the helper signs and installs the widget. You may need to sign in to Samsung Account in a browser. Enter your password only on Samsung's site.
5. Wait for confirmation and open **TV Link Beta** under Apps on the TV. The standard YouTube tile still opens directly.

![Example setup with fictional addresses](docs/windows.png)

## Choose a connection

Press Up on the home screen to switch language, Left or Right to select a device, then Down to edit. Use Left and Right to move the cursor and Up and Down to change digits. Enter 007 for 7. Press OK to save, then OK again to launch.

**Phone.** Connect the phone to home Wi-Fi and enable LAN access in your proxy app. In Happ, reconnect after enabling LAN. Select **iPhone** on the TV and enter the phone's IP and HTTP CONNECT port. One tested setup accepted 10808. A SOCKS-only port will not work. The phone proxy must stay active in the background. You can turn the PC off. Android has not been tested.

**Computer.** Start your local HTTP proxy on the PC and click **Save** in TV Link. Select **Computer** on the TV. Enter the PC address and port shown on the right, including the leading zeros. Keep your computer on.

![TV menu](docs/menu-en.png)

## Troubleshooting

- If the PC has multiple network adapters, select the home address in Advanced network settings. Restart the TV after changing Host PC IP.
- The TV Link port (default 48763) goes on the TV. The proxy port (default 10809) connects to 127.0.0.1 on the PC only. Change ports under Advanced network settings if needed.
- TV recognition requires port 8001 and matching first three IPv4 octets. If unavailable, disable recognition and use a fixed TV IP. Update the TV settings if the phone or computer address changes.
- For manual installation, [download TVLink.wgt](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.2-beta.3/TVLink.wgt) and use [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) with Samsung Partner signing for your TV. Keep signed packages and keys private.
- Open settings from the tray icon. For automatic start, add a shortcut with `--auto` to `shell:startup`.

## Compatibility and privacy

Playback and seeking via both iPhone and Windows were tested on a Samsung M70H running Tizen 10. Cobalt may be unavailable on other firmware. [Report results](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml) without addresses, identifiers, login codes or config.json.

Use a trusted LAN. Other devices may reach the phone proxy. Never forward ports to the internet. A fixed IP or cached TV identifier (30 seconds) cannot prevent impersonation. Restrict firewall rules to the TV.

[Architecture and build notes](docs/architecture.md). Independent project, unaffiliated with Samsung, Google or Happ.
