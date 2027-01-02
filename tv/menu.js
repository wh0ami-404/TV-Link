"use strict";
const el = (id) => document.getElementById(id);
const keys = ["computer", "phone"];
const blanks = "_".repeat(17);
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
let language =
  get("language") === "ru" || get("language") === "en"
    ? get("language")
    : typeof navigator !== "undefined" && /^ru/i.test(navigator.language)
      ? "ru"
      : "en";
const t = (ru, en) => (language === "ru" ? ru : en);
function draw() {
  if (document.documentElement) document.documentElement.lang = language;
  el("language").textContent = edit ? "" : t("↑  English", "↑  Русский");
  el("computer").textContent = t("Компьютер", "Computer");
  el("mobile").textContent = t("Телефон", "Phone");
  el("title").textContent = t(
    "Как подключить YouTube?",
    "How should YouTube connect?",
  );
  el("hint").textContent = selected
    ? t("Откройте настройки VPN на телефоне. В Happ найдите «Текущий IP» и порт HTTP.",
        "Open your phone’s VPN app. In Happ look for Current IP and HTTP port in Settings.")
    : t("Введите IP и порт TV Link справа в окне на ПК. Порт Happ сюда не подходит.",
        "Enter the IP and TV Link port on the right of the PC window. Do not use the Happ port.");
  el("home").style.display = edit ? "none" : "block";
  el("edit").style.display = edit ? "block" : "none";
  el("pc").className = selected ? "" : "focus";
  el("phone").className = selected ? "focus" : "";
  el("pcstate").textContent =
    parse(entries[0]) || t("Указать адрес ПК", "Set computer address");
  el("addr").textContent =
    parse(entries[1]) || t("Указать адрес телефона", "Set phone proxy address");
  el("msg").textContent = edit
    ? t("5 вводите как 005. Точки уже стоят." + (selected ? " При ошибке в Happ попробуйте порт SOCKS5 с поддержкой HTTP." : ""),
        "Enter 5 as 005. Dots are automatic." + (selected ? " If HTTP fails, Happ’s SOCKS5 port may also accept HTTP." : ""))
    : selected
      ? t(
          "Подключите телефон к домашнему Wi-Fi и разрешите доступ к прокси по сети.",
          "Connect your phone to home Wi-Fi and enable LAN sharing in your proxy app.",
        )
      : t(
          "На компьютере должны работать TV Link и локальный прокси.",
          "Start TV Link and your local proxy on the computer.",
        );
  el("help").textContent = edit
    ? t(
        "← →  Цифра   ·   ↑ ↓  Изменить   ·   OK  Сохранить   ·   Назад  Отмена",
        "← →  Digit   ·   ↑ ↓  Adjust   ·   OK  Save   ·   Back  Cancel",
      )
    : t(
        "← →  Выбор   ·   OK  Открыть   ·   ↓  Изменить адрес   ·   Назад  Выход",
        "← →  Choose   ·   OK  Open   ·   ↓  Edit address   ·   Back  Exit",
      );
  if (edit) {
    el("heading").textContent = selected
      ? t("Адрес телефона", "Phone address")
      : t("Адрес компьютера", "Computer address");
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
    : blanks;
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
        el("msg").textContent = t("Открываю YouTube…", "Opening YouTube…");
        setTimeout(() => tizen.application.getCurrentApplication().exit(), 700);
      },
      (e) => fail(t("Ошибка запуска: ", "Launch failed: ") + e.message),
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
  el("msg").textContent = t(
    "Проверяю подключение к ПК…",
    "Checking computer connection…",
  );
  try {
    const req = new XMLHttpRequest();
    req.open("GET", url + "/ready");
    req.timeout = 3000;
    req.onloadend = () =>
      req.status === 200 && req.responseText === "ready"
        ? launch(url)
        : fail(
            t(
              "Нет связи с ПК. Нажмите ↓ и сверьте IP и порт справа в окне TV Link на ПК.",
              "PC unreachable. Press ↓ and check the IP and port on the right in TV Link on the PC.",
            ),
          );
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
    if (k === 38) {
      language = t("en", "ru");
      try {
        localStorage.setItem("language", language);
      } catch {}
      draw();
      return;
    }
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
      k >= 48 ? k - 48 : digits[cursor] === "_"
          ? (k === 38 ? 0 : 9)
          : (Number(digits[cursor]) + (k === 38 ? 1 : 9)) % 10;
    digits = digits.slice(0, cursor) + value + digits.slice(cursor + 1);
    if (k >= 48) cursor = (cursor + 1) % 17;
  }
  if (k === 13) {
    if (digits.includes("_")) {
      cursor = digits.indexOf("_");
      draw();
      return fail(t(
        "Заполните все позиции. Добавьте нули слева. ↑ ставит 0, ↓ ставит 9.",
        "Fill every position. Add leading zeros. Up enters 0, Down enters 9.",
      ));
    }
    if (!parse(digits))
      return fail(
        t(
          "Нужны частный IPv4 и порт от 1 до 65535.",
          "Enter a private IPv4 address and a port from 1 to 65535.",
        ),
      );
    entries[selected] = digits;
    edit = false;
    try {
      localStorage.setItem(keys[selected], digits);
    } catch {
      draw();
      return fail(
        t(
          "Адрес сохранён только до выхода.",
          "Address saved for this session only.",
        ),
      );
    }
  }
  draw();
});
draw();
