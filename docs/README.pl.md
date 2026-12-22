🌐 **Języki:** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · **🇵🇱 Polski**

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Języki](https://img.shields.io/badge/J%C4%99zyki-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Wskazówka:** Tę wtyczkę możesz też zainstalować i aktualizować jednym kliknięciem przez **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Wielojęzyczna **minigra napadu na bank** dla **Streamer.bot v1.0.7+** z natywnym **wielojęzycznym interfejsem WPF Dark-Mode z 6 zakładkami** (automatycznie wykrywa język systemu Windows), obsługą punktów **Streamer.bot** oraz **StreamElements**, szansami przeżycia wg roli z bonusem ekipy, wbudowanym systemem audio SFX/BGM i dwukanałowym aktualizatorem GitHub.

---

## ✨ Najważniejsze funkcje

- **🖥️ Wielojęzyczne GUI WPF Dark-Mode (6 zakładek):** Otwiera się automatycznie w języku systemu Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; domyślnie `en`). Zmiana języka w zakładce 3 działa na żywo i zapisuje się w `plugins\sbot_bankheist\data\settings.json`. W trybie `custom` GUI używa angielskiego, a czat Twoich własnych tekstów.
- **💰 Dwa systemy punktów:** Lokalne zmienne **Streamer.bot** lub **StreamElements Loyalty API** (JWT przechowywany osobno w `data\streamelements_jwt.txt`).
- **🛡️ Szanse przeżycia wg roli i bonus ekipy:** Oddzielne szanse (Broadcaster, Mod, VIP, Widz) oraz bonus drużynowy.
- **🔊 Wbudowany silnik SFX i BGM:** 5 dźwięków zdarzeń i 3 zapętlone ścieżki w tle.

---

## 🚀 Szybki start

1. Otwórz **Streamer.bot** (v1.0.7+) → **Import** → wklej [`import.sb`](../import.sb) *(lub blok z [głównego README](../README.md))*.
2. Uruchom **`[Bankheist] - Settings GUI - Open GUI`** *(prawy przycisk → **Test Trigger**)* → skonfiguruj opcje → kliknij **`💾 Zapisz`**.
3. Włącz **`!raub`** w **Commands** → `[sbot_bankheist] Bankheist` (możesz zmienić nazwę np. na `!heist` lub `!napad`).

---

## 🎮 Komendy

| Komenda | Uprawnienia | Opis |
| :--- | :--- | :--- |
| **`!raub <kwota\|all>`** | Wszyscy | Rozpoczyna nowy napad lub dołącza do aktywnego lobby. |
| **`!raub status`** | Wszyscy | Pokazuje status lobby lub cooldownu. |
| **`!heistUpdate [stable\|dev]`** | **Tylko Broadcaster** | Sprawdza aktualizacje na GitHubie. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Tylko Broadcaster** | Pobiera [`update.sb`](../update.sb) (lub [`import.sb`](../import.sb) z `full`) z weryfikacją SHA256. |

---

## 🔄 Aktualizacje i Licencja

- Używaj [`update.sb`](../update.sb) do bezpiecznych aktualizacji bez utraty ustawień.
- Licencja: **Apache-2.0** — zobacz [LICENSE](../LICENSE).
