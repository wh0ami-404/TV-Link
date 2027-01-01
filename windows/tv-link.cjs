"use strict";
const http = require("node:http");
const net = require("node:net");
const fs = require("node:fs");
const path = require("node:path");

function privateAddress(ip) {
  if (!net.isIPv4(ip)) return false;
  const [a, b] = ip.split(".").map(Number);
  return (
    a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168)
  );
}
function config(input) {
  const { pc, tv, port, upstream } = input;
  if (!privateAddress(pc) || !privateAddress(tv) || pc === tv)
    throw Error("Set two distinct private IPv4 addresses for pc and tv");
  for (const p of [port, upstream])
    if (!Number.isInteger(p) || p < 1 || p > 65535) throw Error("Invalid port");
  const result = { pc, tv, port, upstream };
  if ("fingerprint" in input) {
    if (
      typeof input.fingerprint !== "string" ||
      !/^[a-f0-9]{64}$/.test(input.fingerprint)
    )
      throw Error("Invalid TV fingerprint");
    result.fingerprint = input.fingerprint;
  }
  if ("secondaryPort" in input) {
    const p = input.secondaryPort;
    if (!Number.isInteger(p) || p < 1 || p > 65535 || p === port)
      throw Error("Invalid secondary port");
    result.secondaryPort = p;
  }
  return result;
}
const domains = [
  "youtube.com",
  "googlevideo.com",
  "ytimg.com",
  "googleapis.com",
  "googleusercontent.com",
  "ggpht.com",
  "gstatic.com",
  "google.com",
  "youtube-nocookie.com",
  "youtu.be",
  "gvt1.com",
  "googleadservices.com",
  "doubleclick.net",
];
function allowed(target) {
  const match = /^([a-z0-9-]+(?:\.[a-z0-9-]+)*):443$/i.exec(target);
  if (!match) return false;
  const host = match[1].toLowerCase();
  return domains.some((d) => host === d || host.endsWith("." + d));
}
const { createHash } = require("node:crypto");
const digest = (value) =>
  createHash("sha256").update(value.trim().toLowerCase()).digest("hex");
function identify(ip, pc) {
  return new Promise((resolve, reject) => {
    if (!privateAddress(ip) || ip === pc)
      return reject(Error("Not a home TV address"));
    const req = http.get(
      {
        host: ip,
        port: 8001,
        path: "/api/v2/",
        localAddress: pc,
        agent: false,
      },
      (res) => {
        if (res.statusCode !== 200) {
          res.destroy();
          return reject(Error("TV unavailable"));
        }
        let data = "";
        res.setEncoding("utf8");
        res.on("data", (s) => {
          data += s;
          if (data.length > 65536) req.destroy(Error("Oversize TV response"));
        });
        res.on("error", reject);
        res.on("end", () => {
          try {
            const d = JSON.parse(data).device;
            if (
              !d ||
              typeof d.modelName !== "string" ||
              typeof d.duid !== "string" ||
              d.duid.length < 20
            )
              throw Error("Unexpected TV");
            resolve({ hash: digest(d.duid), network: d.networkType });
          } catch (e) {
            reject(e);
          }
        });
      },
    );
    const timer = setTimeout(() => req.destroy(Error("TV timeout")), 1800);
    req.once("close", () => clearTimeout(timer));
    req.on("error", reject);
  });
}
function verifier(
  { pc, fingerprint: hash },
  lookup = (ip) => identify(ip, pc),
  now = Date.now,
) {
  const home = (ip) =>
    privateAddress(ip) &&
    ip !== pc &&
    ip.startsWith(pc.slice(0, pc.lastIndexOf(".") + 1)) &&
    !/\.(0|255)$/.test(ip);
  const pending = new Map(),
    denied = new Map();
  let active = "",
    until = 0;
  return async (ip) => {
    if (!home(ip)) return false;
    if (active === ip && now() < until) return true;
    if (pending.has(ip)) return pending.get(ip);
    if (pending.size >= 4 || now() < denied.get(ip)) return false;
    const task = Promise.resolve()
      .then(() => lookup(ip))
      .then((result) => {
        if (result.hash !== hash) {
          denied.set(ip, now() + 5000);
          return false;
        }
        active = ip;
        until = now() + 30000;
        denied.delete(ip);
        return true;
      })
      .catch(() => false)
      .finally(() => pending.delete(ip));
    pending.set(ip, task);
    return task;
  };
}
function createRelay(cfg) {
  const { tv, upstream, fingerprint } = cfg;
  const verify = fingerprint ? verifier(cfg) : (ip) => ip === tv;
  const server = http.createServer(async (req, res) => {
    if (
      (await verify(req.socket.remoteAddress)) &&
      req.method === "GET" &&
      req.url === "/ready"
    ) {
      res.writeHead(200, {
        "Access-Control-Allow-Origin": "*",
        "Cache-Control": "no-store",
        "Content-Length": 5,
      });
      res.end("ready");
    } else res.writeHead(403).end();
  });
  server.on("connection", (s) => {
    s.on("error", () => s.destroy());
    if (!fingerprint && s.remoteAddress !== tv) s.destroy();
  });
  server.on("connect", async (req, s, head) => {
    s.pause();
    if (!allowed(req.url) || !(await verify(s.remoteAddress)))
      return s.end("HTTP/1.1 403 Forbidden\r\n\r\n");
    if (s.destroyed) return;
    const peer = net.connect(upstream, "127.0.0.1", () => {
      peer.write(
        "CONNECT " + req.url + " HTTP/1.1\r\nHost: " + req.url + "\r\n\r\n",
      );
      if (head.length) peer.write(head);
      peer.pipe(s);
      s.pipe(peer);
    });
    peer.setTimeout(120000, () => peer.destroy());
    peer.on("error", () => s.destroy());
    s.on("close", () => peer.destroy());
    peer.on("close", () => s.destroy());
  });
  return server;
}
module.exports = { config, allowed, createRelay, verifier };
if (require.main === module) {
  if (process.argv[2] === "--pair") {
    const [pc, tv] = process.argv.slice(3);
    config({ pc, tv, port: 1, upstream: 1 });
    if (
      !tv.startsWith(pc.slice(0, pc.lastIndexOf(".") + 1)) ||
      /\.(0|255)$/.test(tv)
    )
      throw Error("Use fixed IP for different subnets");
    identify(tv, pc)
      .then((d) => console.log(d.hash))
      .catch(() => {
        process.exitCode = 1;
      });
    return;
  }
  const file = path.join(__dirname, "config.json");
  const cfg = config(
    JSON.parse(fs.readFileSync(file, "utf8").replace(/^\uFEFF/, "")),
  );
  createRelay(cfg).listen(cfg.port, cfg.pc, () => console.log("TV Link ready"));
  if (cfg.secondaryPort) {
    createRelay(cfg)
      .on("error", (e) => console.error("Secondary port unavailable:", e.code))
      .listen(cfg.secondaryPort, cfg.pc);
  }
}
