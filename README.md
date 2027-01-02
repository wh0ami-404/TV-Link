# TV Link for Samsung Tizen

**Watch YouTube on your Samsung TV through the VPN on your phone or Windows PC. No VPN app is needed on the TV.**

**[Download for Windows x64 · 1.0.4 Beta 1](https://github.com/wh0ami-404/TV-Link/releases/download/v1.0.4-beta.1/TV-Link-Windows-x64.zip)** · [All release files](https://github.com/wh0ami-404/TV-Link/releases/tag/v1.0.4-beta.1)

[Website](https://wh0ami-404.github.io/TV-Link/) · [Русский](README_RU.md) · [Report compatibility](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml)

I built TV Link to get around YouTube throttling in Russia. TV Link launches the YouTube player with an HTTP CONNECT proxy you run on your phone or PC. Only that player uses the proxy. The TV and your chosen device must share a home network. In phone mode you can turn off the PC after setup.

## Start here

**Already have [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) connected to your TV?** Open the [community catalog](https://github.com/Apps2Samsung/tizen-community-packages), find **TV Link** under **Streaming** and select **Install**. Open TV Link on your TV and follow the [phone setup](#phone). For phone mode you can skip the Windows ZIP. For computer mode you still need **TVLinkTray.exe** from the ZIP.

**First time installing a Samsung TV app from a PC?** Download the Windows ZIP above, extract the entire folder and run **TVLinkTray.exe**. It includes the TV widget and Node.js. The **Source code** archives are for developers.

**Already using TV Link?** An iPhone tile means your TV still has the older menu. TV Link on Windows skips existing installations. To get the Phone tile, manually install **TVLink.wgt** from this ZIP using [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) and the original Samsung Partner signing certificate. If the update is rejected, keep your working installation. To update Windows, quit the previous tray app before launching the extracted copy.

Earlier builds appear as TV Link Beta on the TV. [Ask @wh0ami-404 for help](https://github.com/wh0ami-404/TV-Link/issues/new). Issues are public. Omit addresses and sign-in codes.

## Which address goes where?

- In Windows, enter the TV address from Samsung network settings.
- For Host PC IP, enter the value of “This computer’s address” in TV Link on Windows without a port.
- In the TV app, use the address and port of your selected device. Replace any previous values if your network changed.

## First install

Use Windows x64 with .NET Framework 4.8 and internet access. Connect the TV and PC to the same home network. The Windows app is unsigned.

1. Turn on the TV. If TV Link is already on the TV, skip to the connection instructions.
2. On Samsung, open All Settings → Connection or General → Network → Network Status → IP Settings. Enter the TV address in the Windows app and click **Install on TV**.
3. On the TV, open Apps → App Settings and enter **12345** with the remote or on-screen number pad. Enable Developer Mode. Enter **This computer’s address in TV Link on Windows** in Host PC IP without a port. Select OK and restart the TV. [Samsung instructions](https://developer.samsung.com/smarttv/develop/getting-started/using-sdk/tv-device.html).
4. Select **Check and install**. TV Link downloads [Apps2Samsung 3.3.1](https://github.com/Apps2Samsung/Apps2Samsung/releases/tag/v3.3.1) from GitHub (about 36 MB), verifies the files and checks installed apps. If missing, the helper signs and installs the widget. You may need to sign in to Samsung Account in a browser. Enter your password only on Samsung's site.
5. Wait for confirmation and open **TV Link** under Apps on the TV. The standard YouTube tile still opens directly.

![Setup before entering an address](docs/windows.png)

## Choose a connection

Press Up on the home screen to switch language, Left or Right to select a device, then Down to edit. Use Left and Right to move the cursor and Up and Down to change digits. Pad each IP group to three digits and the port to five with leading zeros. On a blank position Up enters zero and Down enters nine. Press OK to save, then OK again to launch.

For installation, connect the PC and TV to the same home network. For playback, the TV and selected device must share that network. Ethernet and Wi-Fi can be mixed. Guest Wi-Fi may isolate devices.

### Phone

1. Connect the phone to home Wi-Fi. Open your VPN app. In Happ, open Settings, allow LAN connections and reconnect the VPN.
2. Copy Current IP from Happ. On iPhone, check Settings → Wi-Fi → ⓘ beside your network → IP Address.
3. Start with the HTTP proxy port. If YouTube shows a network error, try the port labelled SOCKS5 in Happ on that phone. Some ports accept both protocols. TV Link always uses HTTP CONNECT. A port that speaks exclusively SOCKS5 cannot handle this request.
4. On the TV open TV Link → Phone → ↓. Enter the phone IP and port. Type 5 as 005 within a single group. Press OK to save. The card will show 5 again. Press OK again to launch.
5. Keep the phone on home Wi-Fi with the proxy running. You can turn off the PC after installation.

### Computer

**For PC playback keep Happ connected on the PC. If you changed Happ settings and lost connectivity, disconnect and reconnect the VPN once. Installing the TV app itself does not require Happ.**

In Computer mode the TV contacts TV Link over your home network. Copy the PC home address and TV Link port from the right panel. Do not enter the VPN server or virtual adapter address. TV Link forwards requests to Happ locally. Port numbers can differ across devices.

1. On your PC open your VPN app, such as Happ. Select a working profile and connect. Check both ports under Advanced network settings in TV Link. Start with the defaults.
2. Run TVLinkTray.exe or left-click its icon near the Windows clock. Enter the TV IP. If the window says “Local proxy port is open”, try the defaults first. This only checks whether a program is listening.
3. “Install without a PC proxy” means you can install the widget now. The PC address is still required. If playback fails, find the HTTP proxy port in Happ on the PC. In TV Link → Advanced network settings, match Local HTTP proxy port to that number. This connects TV Link to Happ inside the PC. Other apps must accept HTTP CONNECT locally without credentials. If only SOCKS5 is listed, try the TV Link defaults first instead of guessing the port. You do not need to share the PC proxy over LAN.
4. Go back to setup. Write down the IP and TV Link port shown on the right. These are the two values for the TV. Keep the Happ port on the PC.
5. Click Save at the bottom of TV Link on Windows. First setup saves your settings and starts the relay in the background. The window closes and the icon stays near the clock. If you previously stopped TV Link, right-click the icon and select Start TV Link.
6. On the TV open TV Link → Computer → ↓. Enter the two values you wrote down. Press OK to save and again to launch. Keep the PC awake with TV Link and your VPN app running.

“PC unreachable”? Check that you clicked Save and TV Link is running near the clock. Press ↓ on the TV and compare every digit with the right panel. Check that the TV and PC share one home network. If you changed networks, check the TV address in Windows again.

![TV menu](docs/menu-en.png)

## Troubleshooting

- If the PC has multiple network adapters, select the home address in Advanced network settings. Restart the TV after changing Host PC IP.
- In Computer mode use the TV Link port shown in the Windows app. Only the Windows relay uses the local proxy port. Phone mode uses a port on the phone that accepts HTTP CONNECT.
- TV recognition requires port 8001 and matching first three IPv4 octets. If unavailable, disable recognition and use a fixed TV IP. Update the TV settings if the phone or computer address changes.
- For manual installation, use TVLink.wgt from this ZIP and use [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) with Samsung Partner signing for your TV. Keep signed packages and keys private.
- Open settings from the tray icon. For automatic start, add a shortcut with `--auto` to `shell:startup`.

## Compatibility and privacy

Screenshots are from 1.0.3. Some labels changed in 1.0.4. In version 1.0.2, playback and seeking via both iPhone and Windows were tested on a Samsung M70H running Tizen 10. Cobalt may be unavailable on other firmware. [Report results](https://github.com/wh0ami-404/TV-Link/issues/new?template=compatibility.yml) without addresses, identifiers, login codes or config.json.

Use a trusted LAN. Other devices may reach the phone proxy. Never forward ports to the internet. A fixed IP or cached TV identifier (30 seconds) cannot prevent impersonation. Restrict firewall rules to the TV.

[Architecture and build notes](docs/architecture.md). Independent project, unaffiliated with Samsung, Google or Happ.
