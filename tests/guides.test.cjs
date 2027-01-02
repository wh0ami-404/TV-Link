const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const read = (file) => fs.readFileSync(path.join(__dirname, "..", file), "utf8");

test("Guides have no copyable IP or machine-specific port suggestion", () => {
  for (const file of ["README_RU.md", "README.md", "windows/START.txt", "TV-Link-RU.html"]) {
    const text = read(file);
    assert.doesNotMatch(text, /\b(?:\d{1,3}\.){3}\d{1,3}\b|\b(?:10808|10809|48763|48764)\b/, file);
  }
});

test("Offline guide only formats user input, with no preset address", () => {
  const page = read("TV-Link-RU.html");
  assert.doesNotMatch(page, /<input[^>]*\bvalue=/i);
  const env = { document: { addEventListener() {} } };
  vm.runInNewContext(page.split("<script>")[1].split("</script>")[0], env);
  assert.equal(env.formatTV("10.2.3.4", "4567"), "010.002.003.004 : 04567");
  for (const address of ["", "10.1", "10.1.1.256", "127.0.0.1"])
    assert.doesNotMatch(env.formatTV(address, "4567"), / : /);
});

test("One local guide, working anchors, support and Host PC IP labels", () => {
  const page = read("TV-Link-RU.html");
  for (const [, id] of page.matchAll(/href="#([^"]+)"/g)) assert.ok(page.includes('id="' + id + '"'), id);
  assert.match(page, /Host PC IP.*Адрес этого компьютера/);
  assert.match(page, /wh0ami-404\/TV-Link\/issues\/new/);
  assert.doesNotMatch(page, /мастер/iu);
  assert.match(read("windows/START.txt"), /TV-Link-RU.html/);
  assert.match(read("tv/config.xml"), /<name>TV Link<\/name>/);
});
