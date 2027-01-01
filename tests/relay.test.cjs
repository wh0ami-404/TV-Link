const { test } = require("node:test"),
  assert = require("node:assert/strict");
const net = require("node:net"),
  http = require("node:http");
const { config, allowed, createRelay } = require("../windows/tv-link.cjs");
test("Reject unsafe settings and unrelated destinations", () => {
  const base = { pc: "10.0.0.2", tv: "10.0.0.3", port: 48763, upstream: 10809 };
  assert.deepEqual(config(base), base);
  for (const bad of [
    { tv: base.pc },
    { port: 0 },
    { upstream: 65536 },
    { pc: "0.0.0.0" },
    { tv: "localhost" },
  ])
    assert.throws(() => config({ ...base, ...bad }));
  assert(allowed("r1.googlevideo.com:443"));
  for (const host of [
    "notyoutube.com:443",
    "youtube.com.invalid:443",
    "localhost:443",
    "youtube.com:80",
    "127.0.0.1:443",
  ])
    assert(!allowed(host));
});
function listen(server, t) {
  t.after(() => server.close());
  return new Promise((resolve) =>
    server.listen(0, "127.0.0.1", () => resolve(server.address().port)),
  );
}
function send(port, request) {
  return new Promise((resolve, reject) => {
    const s = net.connect(port, "127.0.0.1", () => s.write(request));
    let buf = "";
    s.setTimeout(3000, () => s.destroy(Error("timeout")));
    s.on("error", (e) => (e.code === "ECONNRESET" ? resolve(buf) : reject(e)));
    s.on("data", (d) => (buf += d));
    s.on("close", () => resolve(buf));
  });
}
test("Loopback relay rejects other clients, forwards approved CONNECT to stub", async (t) => {
  const upstream = await listen(
    http
      .createServer()
      .on("connect", (req, s) => s.end("HTTP/1.1 200 OK\r\n\r\n" + req.url)),
    t,
  );
  const denied = await listen(createRelay({ tv: "10.0.0.3", upstream }), t);
  const relay = await listen(createRelay({ tv: "127.0.0.1", upstream }), t);
  const ready =
    "GET /ready HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n";
  assert.equal(await send(denied, ready), "");
  assert.match(await send(relay, ready), /ready$/);
  const connect = (host) =>
    "CONNECT " + host + " HTTP/1.1\r\nHost: " + host + "\r\n\r\n";
  assert.match(await send(relay, connect("example.org:443")), /403/);
  assert.match(
    await send(relay, connect("www.youtube.com:443")),
    /200 OK[\s\S]*www.youtube.com:443/,
  );
});
test("Paired TV changes IP, rejects stale address and fails closed", async () => {
  const { verifier } = require("../windows/tv-link.cjs");
  const pc = "10.0.0.2",
    first = "10.0.0.3",
    next = "10.0.0.4";
  let current = first,
    calls = 0,
    time = 0;
  const fingerprint = "a".repeat(64);
  const base = { pc, tv: first, port: 48763, upstream: 10809 };
  assert.throws(() => config({ ...base, fingerprint: "" }));
  const verify = verifier(
    config({ ...base, fingerprint }),
    async (ip) => {
      calls++;
      if (!current) throw Error("offline");
      return { hash: ip === current ? fingerprint : "unknown" };
    },
    () => time,
  );
  for (const ip of [pc, "10.0.1.3", "127.0.0.1", "10.0.0.255"])
    assert(!(await verify(ip)));
  assert.equal(calls, 0);
  assert.deepEqual(await Promise.all([verify(first), verify(first)]), [
    true,
    true,
  ]);
  assert.equal(calls, 1);
  current = next;
  assert(await verify(next));
  assert(!(await verify(first)));
  current = null;
  time += 31000;
  assert(!(await verify(next)));
  current = first;
  assert(await verify(first));
});

test("Optional second TV port must be distinct and valid", () => {
  const base = { pc: "10.0.0.2", tv: "10.0.0.3", port: 48763, upstream: 10809 };
  assert.equal(config({ ...base, secondaryPort: 48764 }).secondaryPort, 48764);
  for (const secondaryPort of [0, -1, 65536, 1.5, "12", base.port])
    assert.throws(() => config({ ...base, secondaryPort }));
});
