🌐 **Talen:** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · **🇳🇱 Nederlands** · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Talen](https://img.shields.io/badge/Talen-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tip:** Je kunt deze plugin ook met 1 klik installeren en bijwerken via het **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Een meertalige **Bankheist-minigame** voor **Streamer.bot v1.0.7+** met een native **meertalige Dark-Mode WPF Settings-GUI met 6 tabbladen** (automatische Windows-taaldetectie bij de eerste start), ondersteuning voor **Streamer.bot**- en **StreamElements**-punten, overlevingskansen per rol met crew-bonus, ingebouwde SFX/BGM-audio en dual-channel GitHub-updater.

---

## ✨ Hoogtepunten

- **🖥️ Meertalige Dark-Mode WPF Settings-GUI (6 tabbladen):** Opent automatisch in je Windows-taal (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; terugval op `en`). Taalwijzigingen in tabblad 3 zijn direct zichtbaar en worden opgeslagen in `plugins\sbot_bankheist\data\settings.json`. In `custom`-modus blijft de GUI in het Engels, terwijl chatberichten je eigen teksten gebruiken.
- **💰 Twee puntensystemen:** Lokale **Streamer.bot**-gebruikersvariabelen of **StreamElements Loyalty API** (JWT apart in `data\streamelements_jwt.txt`).
- **🛡️ Overlevingskansen per rol & crew-bonus:** Individuele kansen (Broadcaster, Mod, VIP, Kijker) plus crew-bonus.
- **🔊 Geïntegreerde SFX & BGM-engine:** 5 event-geluiden en 3 achtergrondtracks in loop.

---

## 🚀 Snelstart

1. Open **Streamer.bot** (v1.0.7+) → **Import** → plak [`import.sb`](../import.sb) *(of het blok uit de [hoofd-README](../README.md))*.
2. Start **`[Bankheist] - Settings GUI - Open GUI`** *(rechtermuisknop → **Test Trigger**)* → stel opties in → klik op **`💾 Opslaan`**.
3. Schakel **`!raub`** in onder **Commands** → `[sbot_bankheist] Bankheist` (hernoem naar `!heist` indien gewenst).

---

## 🎮 Commando's

| Commando | Rechten | Beschrijving |
| :--- | :--- | :--- |
| **`!raub <bedrag\|all>`** | Iedereen | Start of neemt deel aan een bankoverval. |
| **`!raub status`** | Iedereen | Toont huidige lobby- of cooldownstatus. |
| **`!heistUpdate [stable\|dev]`** | **Alleen Broadcaster** | Controleert GitHub op updates. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Alleen Broadcaster** | Downloadt [`update.sb`](../update.sb) (of [`import.sb`](../import.sb) met `full`) met SHA256-controle. |

---

## 🔄 Updates & Licentie

- Gebruik [`update.sb`](../update.sb) voor veilige updates zonder instellingen te verliezen.
- Licentie: **Apache-2.0** — zie [LICENSE](../LICENSE).
