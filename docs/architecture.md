# How TV Link works

The remote chooses one of two endpoints saved in Tizen local storage. Both paths use the same YouTube TV URL. They differ in who accepts the CONNECT request.

```text
Samsung Cobalt ──┬── phone LAN proxy ────────────────► upstream
                 └── Windows relay ─► local proxy ──► upstream
```

## Launcher

The widget accepts RFC 1918 IPv4 addresses and numeric ports. It validates stored and edited values before composing a launch argument. The computer path calls GET /ready before handing off to Cobalt. This confirms reachability of the relay only. The phone path skips that check entirely. There is no background polling of a computer in phone mode.

The firmware-specific target is `com.samsung.tv.cobalt-app-test`. Another firmware may reject it, retain an earlier session or ignore its launch arguments. The widget exits after Cobalt accepts a request. TV Link never receives a Google password or handles the player’s sign-in UI.

## Windows

The optional tray supervises a Node process. It waits for the configured local listener, checks that the PC has its configured address and monitors active TCP connections. A listener does not prove that the provider is connected. The relay binds to the specified LAN address, accepts one source IPv4, filters CONNECT destinations to selected Google domains on 443 and passes bytes to a loopback HTTP proxy. It does not terminate TLS. Requests to domains outside the list can fail as services evolve.

Only the Windows relay applies those filters. The phone proxy has its own access policy. Other LAN users may be able to use it. Keep the network private, protect device access and disable sharing when unnecessary.

## Packaging and provenance

The widget is built from local HTML, JavaScript, an original play icon and a Tizen manifest. The Cobalt launch approach was informed by [TizenTubeX](https://github.com/REFFIXX/TizenTubeX). No upstream widget, injection script, modified certificate or background service from that project is packaged. [Apps2Samsung](https://github.com/Apps2Samsung/Apps2Samsung) is a separate installation tool. This repository does not include player binaries.
