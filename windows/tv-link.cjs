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
  return { pc, tv, port, upstream };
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
function createRelay({ tv, upstream }) {
  const server = http.createServer((req, res) => {
    if (
      req.socket.remoteAddress === tv &&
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
    if (s.remoteAddress !== tv) s.destroy();
  });
  server.on("connect", (req, s, head) => {
    if (s.remoteAddress !== tv || !allowed(req.url))
      return s.end("HTTP/1.1 403 Forbidden\r\n\r\n");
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
module.exports = { config, allowed, createRelay };
if (require.main === module) {
  const file = path.join(__dirname, "config.json");
  const cfg = config(
    JSON.parse(fs.readFileSync(file, "utf8").replace(/^\uFEFF/, "")),
  );
  createRelay(cfg).listen(cfg.port, cfg.pc, () => console.log("TV Link ready"));
}
