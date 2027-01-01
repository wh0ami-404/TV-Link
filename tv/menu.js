"use strict";
const el = (id) => document.getElementById(id);
const keys = ["computer", "phone"];
const defaults = [48763, 10808];
function get(key) {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}
function parse(value) {
  if (!/^\d{17}$/.test(value)) return null;
  const [a, b, c, d] = value.slice(0, 12).match(/.../g).map(Number);
  const port = Number(value.slice(12));
  const privateIP =
    a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168);
  if (!privateIP || Math.max(a, b, c, d) > 255 || port < 1 || port > 65535)
    return null;
  return [a, b, c, d].join(".") + ":" + port;
}
const entries = keys.map((key) => get(key));
let selected = get("last") === keys[1] ? 1 : 0;
let edit = false,
  busy = false,
  digits = "",
  cursor = 0;
function draw() {
  el("home").style.display = edit ? "none" : "block";
  el("edit").style.display = edit ? "block" : "none";
  el("pc").className = selected ? "" : "focus";
  el("phone").className = selected ? "focus" : "";
  el("pcstate").textContent = parse(entries[0]) || "Указать адрес ПК";
  el("addr").textContent = parse(entries[1]) || "Указать адрес Happ";
  el("msg").textContent = edit
    ? ""
    : selected
      ? "Подключи iPhone к домашнему Wi-Fi и включи LAN в Happ."
      : "На компьютере должны работать TV Link и локальный прокси.";
  el("help").textContent = edit
    ? "← →  Цифра   ·   ↑ ↓  Изменить   ·   OK  Сохранить   ·   Назад  Отмена"
    : "← →  Выбор   ·   OK  Открыть   ·   ↓  Изменить адрес   ·   Назад  Выход";
  if (edit) {
    el("heading").textContent = selected ? "Адрес iPhone" : "Адрес компьютера";
    el("num").innerHTML = digits
      .split("")
      .map(
        (d, i) =>
          (i === 12 ? " : " : i && i % 3 === 0 && i < 12 ? "." : "") +
          (i === cursor ? "<mark>" + d + "</mark>" : d),
      )
      .join("");
  }
}
function settings() {
  edit = true;
  digits = parse(entries[selected])
    ? entries[selected]
    : "192168001000" + String(defaults[selected]).padStart(5, "0");
  cursor = 0;
  draw();
}
function fail(msg) {
  busy = false;
  el("msg").textContent = msg;
}
function launch(url) {
  const flags =
    " --base_url=https://www.youtube.com/tv --proxy=" +
    url +
    " --dial_name=TVLink --use_eden";
  try {
    const data = new tizen.ApplicationControlData("USERDATA", [flags]);
    const control = new tizen.ApplicationControl(
      "http://tizen.org/appcontrol/operation/default",
      null,
      null,
      null,
      [data],
      "SINGLE",
    );
    tizen.application.launchAppControl(
      control,
      "com.samsung.tv.cobalt-app-test",
      () => {
        try {
          localStorage.setItem("last", keys[selected]);
        } catch {}
        el("msg").textContent = "Открываю YouTube…";
        setTimeout(() => tizen.application.getCurrentApplication().exit(), 700);
      },
      (e) => fail("Ошибка запуска: " + e.message),
    );
  } catch (e) {
    fail(e.message);
  }
}
function openSelected() {
  const address = parse(entries[selected]);
  if (!address) return settings();
  busy = true;
  const url = "http://" + address;
  if (selected) return launch(url);
  el("msg").textContent = "Проверяю подключение к ПК…";
  try {
    const req = new XMLHttpRequest();
    req.open("GET", url + "/ready");
    req.timeout = 3000;
    req.onloadend = () =>
      req.status === 200 && req.responseText === "ready"
        ? launch(url)
        : fail("Нет связи с ПК. Проверь адрес и локальный прокси.");
    req.send();
  } catch (e) {
    fail(e.message);
  }
}
document.addEventListener("keydown", (e) => {
  const k = e.keyCode;
  if (k === 10009 || k === 27) {
    if (edit) {
      edit = false;
      draw();
    } else tizen.application.getCurrentApplication().exit();
    return;
  }
  if (busy) return;
  if (!edit) {
    if (k === 40) return settings();
    if (k === 37 || k === 39) {
      selected = Number(k === 39);
      draw();
    }
    if (k === 13) openSelected();
    return;
  }
  if (k === 37 || k === 39) cursor = (cursor + (k === 37 ? 16 : 1)) % 17;
  if ((k >= 48 && k <= 57) || k === 38 || k === 40) {
    const value =
      k >= 48 ? k - 48 : (Number(digits[cursor]) + (k === 38 ? 1 : 9)) % 10;
    digits = digits.slice(0, cursor) + value + digits.slice(cursor + 1);
    if (k >= 48) cursor = (cursor + 1) % 17;
  }
  if (k === 13) {
    if (!parse(digits)) return fail("Нужны частный IPv4 и порт от 1 до 65535.");
    entries[selected] = digits;
    edit = false;
    try {
      localStorage.setItem(keys[selected], digits);
    } catch {
      draw();
      return fail("Адрес сохранён только до выхода.");
    }
  }
  draw();
});
draw();
