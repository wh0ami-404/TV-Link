# TV Link for Samsung Tizen

**[Download for Windows x64 · 1.0.3 Beta 1](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.3-beta.1/TV-Link-Windows-x64.zip)** · [All release files](https://github.com/wh0ami-404/TV-Link/releases/tag/v1.0.3-beta.1)

[Русский](README_RU.md) · [Report compatibility](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml)

Watch YouTube on your TV through a phone or Windows PC. You need your own HTTP CONNECT proxy on your home network. In phone mode you can switch off the computer after installation.

## Start here

Download the Windows ZIP above, extract the entire folder and run **TVLinkTray.exe**. It includes the TV widget and Node.js. The **Source code** archives are for developers.

**Already using TV Link?** An iPhone tile means your TV still has the older menu. The wizard skips existing installations. To get the Phone tile, manually install **TVLink.wgt** from this ZIP using [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) and the original Samsung Partner signing certificate. If the update is rejected, keep your working installation. To update Windows, quit the previous tray app before launching the extracted copy.

## Which address goes where?

- In Windows, enter the TV address from Samsung network settings.
- For Host PC IP, enter the computer address from the installer without a port.
- In the TV app, use the address and port of your selected device. Replace any previous values if your network changed.

## First install

Use Windows x64 with .NET Framework 4.8 and internet access. Connect the TV and PC to the same home network. The Windows app is unsigned.

1. Turn on the TV. If TV Link Beta is already on the TV, skip to the connection instructions.
2. On Samsung, open All Settings → Connection or General → Network → Network Status → IP Settings. Enter the TV address in the Windows app and click **Install on TV**.
3. On the TV, open Apps → App Settings and enter **12345** with the remote or on-screen number pad. Enable Developer Mode. Enter **the computer address shown in the wizard** in Host PC IP without a port. Select OK and restart the TV. [Samsung instructions](https://developer.samsung.com/smarttv/develop/getting-started/using-sdk/tv-device.html).
4. Select **Check and install**. TV Link downloads [Apps2Samsung 3.3.1](https://github.com/Apps2Samsung/Apps2Samsung/releases/tag/v3.3.1) from GitHub (about 36 MB), verifies the files and checks installed apps. If missing, the helper signs and installs the widget. You may need to sign in to Samsung Account in a browser. Enter your password only on Samsung's site.
5. Wait for confirmation and open **TV Link Beta** under Apps on the TV. The standard YouTube tile still opens directly.

![Setup before entering an address](docs/windows.png)

## Choose a connection

Press Up on the home screen to switch language, Left or Right to select a device, then Down to edit. Use Left and Right to move the cursor and Up and Down to change digits. Pad each IP group to three digits and the port to five with leading zeros. On a blank position Up enters zero and Down enters nine. Press OK to save, then OK again to launch.

**Phone.** Connect to home Wi-Fi, enable LAN access in your proxy app and reconnect. Select **Phone** (iPhone in older versions). Use the phone’s current Wi-Fi address and the HTTP port shown in its proxy app. A SOCKS-only port will not work. The phone must stay connected and the proxy must stay active. Android and INCY remain unverified.

**Computer.** Start your local HTTP proxy on the PC and click **Save** in TV Link. Select **Computer** on the TV. Enter the PC address and port shown on the right, including the leading zeros. Keep your computer on.

![TV menu](docs/menu-en.png)

## Troubleshooting

- If the PC has multiple network adapters, select the home address in Advanced network settings. Restart the TV after changing Host PC IP.
- In Computer mode use the TV Link port shown in the Windows app. Only the Windows relay uses the local proxy port. Phone mode uses the phone’s own HTTP port.
- TV recognition requires port 8001 and matching first three IPv4 octets. If unavailable, disable recognition and use a fixed TV IP. Update the TV settings if the phone or computer address changes.
- For manual installation, use TVLink.wgt from this ZIP and use [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) with Samsung Partner signing for your TV. Keep signed packages and keys private.
- Open settings from the tray icon. For automatic start, add a shortcut with `--auto` to `shell:startup`.

## Compatibility and privacy

Screenshots show version 1.0.3. The new editor has automated tests. A clean wizard install and playback with this version still need hardware testing. In version 1.0.2, playback and seeking via both iPhone and Windows were tested on a Samsung M70H running Tizen 10. Cobalt may be unavailable on other firmware. [Report results](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml) without addresses, identifiers, login codes or config.json.

Use a trusted LAN. Other devices may reach the phone proxy. Never forward ports to the internet. A fixed IP or cached TV identifier (30 seconds) cannot prevent impersonation. Restrict firewall rules to the TV.

[Architecture and build notes](docs/architecture.md). Independent project, unaffiliated with Samsung, Google or Happ.
