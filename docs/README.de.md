🌐 **Sprachen:** **🇩🇪 Deutsch** · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Sprachen](https://img.shields.io/badge/Sprachen-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tipp:** Dieses Plugin lässt sich auch per 1-Klick über das **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)** installieren und aktuell halten.

Ein mehrsprachiges **Bankraub-Minigame** für **Streamer.bot v1.0.7+** (`C# Inline Code`) mit nativer **mehrsprachiger 6-Tab-WPF-Dark-Mode-Settings-GUI** (automatische Windows-Spracherkennung beim ersten Start), Unterstützung für **Streamer.bot-interne Punkte** und **StreamElements Loyalty Points**, rollenbasierten Überlebenschancen, Crew-Bonus, integriertem Sound-/BGM-System und frei anpassbaren Chat-Texten.

---

## ✨ Highlights

- **🖥️ Mehrsprachige Dark-Mode WPF Settings-GUI (6 Tabs):** Startet automatisch in deiner Windows-Betriebssystemsprache (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; Fallback `en`). Sprachwechsel in Tab 3 wirken sofort live und werden in `plugins\sbot_bankheist\data\settings.json` gespeichert. Im `custom`-Modus bleibt die GUI auf Englisch, während der Chat deine eigenen Texte verwendet.
- **💰 Zwei Punktesysteme:** **Streamer.bot Persistent User Variables** oder **StreamElements Loyalty API** (JWT getrennt in `data\streamelements_jwt.txt`).
- **🛡️ Rollen-Überlebenschancen & Crew-Bonus:** Individuelle Chancen für Broadcaster, Moderatoren, VIPs & Zuschauer (0–100 %) plus additiver Crew-Bonus pro `X` weitere Spieler.
- **🔊 Sound- & BGM-System (WPF MediaPlayer):** 5 Event-SFX (Start, Abort, Success, Partial, Failed) und 3 loopende BGM-Tracks (Waiting, Heist, Getaway).

---

## 🚀 Schnellstart & Installation

1. Öffne **Streamer.bot** (v1.0.7+) → **Import** → füge [`import.sb`](../import.sb) ein *(vollständiger Inline-Block in der [Haupt-README](../README.md))* → **Import**.
2. Öffne **`[Bankheist] - Settings GUI - Open GUI`** *(Rechtsklick → **Test Trigger**)* → Einstellungen vornehmen → **💾 Speichern**.
3. Unter **Commands** → `[sbot_bankheist] Bankheist`: **`!raub`** aktivieren (und bei Bedarf z. B. in `!heist` umbenennen).

---

## 🎮 Befehle

| Befehl | Berechtigung | Beschreibung |
| :--- | :--- | :--- |
| **`!raub <Einsatz\|all>`** | Alle | Startet eine neue Bankraub-Lobby oder tritt der laufenden Lobby bei. |
| **`!raub status`** | Alle | Zeigt den aktuellen Lobby-/Cooldown-Status. |
| **`!heistUpdate [stable\|dev]`** | **Nur Broadcaster** | Prüft GitHub auf Updates im gewählten Kanal. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Nur Broadcaster** | Lädt [`update.sb`](../update.sb) (oder [`import.sb`](../import.sb) mit `full`) inkl. SHA256-Prüfung herunter. |

---

## 🔄 Updates & Lizenz

- Für reguläre Updates [`update.sb`](../update.sb) verwenden (*Overwrite Existing*) — alle Einstellungen, Commands & Timer bleiben erhalten.
- Lizenz: **Apache-2.0** — siehe [LICENSE](../LICENSE).
