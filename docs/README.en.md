🌐 **Languages:** [🇩🇪 Deutsch](README.de.md) · **🇬🇧 English** · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Languages](https://img.shields.io/badge/Languages-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tip:** You can also install and update this plugin with 1 click via the **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

A multilingual **Bankheist chat minigame** for **Streamer.bot v1.0.7+** with a native **multilingual 6-tab WPF Dark-Mode Settings GUI** (auto-detecting your Windows OS language on first launch), Streamer.bot & StreamElements points support, role-based survival chances with crew bonus, integrated SFX/BGM audio, and dual-channel GitHub updater.

---

## ✨ Highlights

- **🖥️ Native Multilingual Dark-Mode WPF Settings GUI (6 Tabs):** Opens in your Windows OS language (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; fallback `en`). Changing the language in Tab 3 updates the GUI live and saves to `plugins\sbot_bankheist\data\settings.json`. In `custom` mode, the GUI stays in English while chat uses your custom texts.
- **💰 Two Points Systems:** **Streamer.bot Persistent User Variables** or **StreamElements Loyalty API** (JWT stored separately in `data\streamelements_jwt.txt`).
- **🛡️ Role Survival Chances & Crew Bonus:** Per-role chances (Broadcaster, Mod, VIP, Viewer) plus additive crew bonus.
- **🔊 Integrated Sound & BGM Engine:** 5 event SFX and 3 auto-looping BGM tracks with separate volumes and live preview.

---

## 🚀 Quick Start

1. Open **Streamer.bot** (v1.0.7+) → **Import** → paste [`import.sb`](../import.sb) *(or copy the inline block from the [main README](../README.md))*.
2. Run **`[Bankheist] - Settings GUI - Open GUI`** *(Right-click → **Test Trigger**)* → configure settings → click **`💾 Save`**.
3. Enable **`!raub`** under **Commands** → `[sbot_bankheist] Bankheist` (rename to `!heist` if desired).

---

## 🎮 Commands

| Command | Permission | Description |
| :--- | :--- | :--- |
| **`!raub <amount\|all>`** | Everyone | Starts or joins a bankheist lobby. |
| **`!raub status`** | Everyone | Shows lobby / cooldown status. |
| **`!heistUpdate [stable\|dev]`** | **Broadcaster only** | Checks GitHub for updates. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Broadcaster only** | Downloads [`update.sb`](../update.sb) (or [`import.sb`](../import.sb) with `full`) with SHA256 verification. |

---

## 🔄 Updates & License

- Use [`update.sb`](../update.sb) for safe updates without overwriting settings or timers.
- License: **Apache-2.0** — see [LICENSE](../LICENSE).
