const fs = require("node:fs"),
  vm = require("node:vm"),
  assert = require("node:assert/strict");
const test = require("node:test");
const code = fs.readFileSync(require.resolve("../tv/menu.js"), "utf8");
function boot(data = {}, online = true) {
  let key,
    flags,
    requests = 0;
  const els = {};
  const env = {
    document: {
      getElementById: (id) => (els[id] ??= { style: {} }),
      addEventListener: (n, fn) => (key = (k) => fn({ keyCode: k })),
    },
    localStorage: { getItem: (k) => data[k], setItem: (k, v) => (data[k] = v) },
    XMLHttpRequest: function () {
      this.open = () => requests++;
      this.send = () => {
        this.status = online ? 200 : 0;
        this.responseText = "ready";
        this.onloadend();
      };
    },
    setTimeout() {},
    tizen: {
      ApplicationControlData: function (k, v) {
        flags = v[0];
      },
      ApplicationControl: function () {},
      application: { launchAppControl: (c, t, f) => f() },
    },
  };
  vm.runInNewContext(code, env);
  return {
    key,
    write: (digits) => [...digits].forEach((d) => key(48 + Number(d))),
    flags: () => flags,
    requests: () => requests,
    els,
  };
}
test("PC: configure full IP, save and open", () => {
  const app = boot();
  app.key(13);
  app.write("01000000201248763");
  app.key(13);
  app.key(13);
  assert.match(app.flags(), /http:\/\/10\.0\.2\.12:48763 /);
});
test("Phone: cold start without PC, remember choice and cancel edits", () => {
  const data = {};
  let app = boot(data, false);
  app.key(39);
  app.key(13);
  app.write("17201600101910808");
  app.key(13);
  app.key(13);
  app = boot(data, false);
  app.key(40);
  app.key(38);
  app.key(10009);
  app.key(13);
  assert.match(app.flags(), /http:\/\/172\.16\.1\.19:10808 /);
  assert.equal(app.requests(), 0);
});
test("Invalid endpoint never launches", () => {
  for (const bad of [
    "00800800800810808",
    "19216825600110808",
    "01000000000100000",
    "01000000000165536",
  ]) {
    const app = boot();
    app.key(13);
    app.write(bad);
    app.key(13);
    assert.match(app.els.msg.textContent, /IPv4/);
    assert.equal(app.flags(), undefined);
  }
});
test("Offline computer allows switching back to phone", () => {
  const app = boot(
    { computer: "01000000201248763", phone: "01000000201310808" },
    false,
  );
  app.key(13);
  assert.equal(app.flags(), undefined);
  app.key(39);
  app.key(13);
  assert.match(app.flags(), /10\.0\.2\.13:10808/);
});
test("Language survives restart and Up edits only digits inside settings", () => {
  const db = {},
    app = boot(db);
  assert.equal(app.els.computer.textContent, "Computer");
  app.key(38);
  assert.equal(db.language, "ru");
  const next = boot(db);
  assert.equal(next.els.computer.textContent, "Компьютер");
  next.key(40);
  next.key(38);
  assert.equal(db.language, "ru");
  assert.match(next.els.hint.textContent, /Введите/);
  next.key(27);
  next.key(38);
  assert.equal(db.language, "en");
});
test("HTML contains all menu targets and no damaged text", () => {
  const html = fs.readFileSync(require.resolve("../tv/index.html"), "utf8");
  for (const [, id] of code.matchAll(/el\("([^"]+)"\)/g))
    assert.ok(html.includes('id="' + id + '"'), id);
  assert(!/\?{3}|�/.test(html + code));
});
test("No sample can be saved on first setup, even after partial entry", () => {
  for (const phone of [false, true]) {
    const db = {};
    const app = boot(db);
    if (phone) app.key(39);
    app.key(13);
    assert.doesNotMatch(app.els.num.innerHTML, /[0-9]/);
    assert.match(app.els.hint.textContent, phone ? /phone/ : /PC/);
    app.key(13);
    app.write("010000002012");
    app.key(13);
    assert.match(app.els.msg.textContent, /Fill every/);
    assert.equal(app.requests(), 0);
    assert.equal(app.flags(), undefined);
    assert.deepEqual(db, {});
    app.write("08080");
    app.key(13);
    assert.equal(db[phone ? "phone" : "computer"], "01000000201208080");
  }
});
test("Remote arrows alone can fill a blank address and port", () => {
  const db = {};
  const app = boot(db);
  app.key(39);
  app.key(40);
  for (const digit of "01000000101908080") {
    if (digit === "9") app.key(40);
    else for (let n = 0; n <= Number(digit); n++) app.key(38);
    app.key(39);
  }
  app.key(13);
  assert.equal(db.phone, "01000000101908080");
  const next = boot(db);
  next.key(39);
  next.key(13);
  assert.match(next.flags(), /10\.0\.1\.19:8080/);
});

test("Failed PC check points to the right panel without launching", () => {
  const app = boot({ language: "ru", computer: "01000000201248763" }, false);
  app.key(13);
  assert.match(app.els.msg.textContent, /порт справа/);
  assert.equal(app.flags(), undefined);
  app.key(40);
  assert.match(app.els.hint.textContent, /порт TV Link/);
});
