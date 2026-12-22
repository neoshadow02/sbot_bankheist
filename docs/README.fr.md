🌐 **Langues :** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · **🇫🇷 Français** · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Langues](https://img.shields.io/badge/Langues-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Astuce :** Vous pouvez aussi installer et mettre à jour ce plugin en 1 clic via **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Un **mini-jeu de braquage de banque multilingue** pour **Streamer.bot v1.0.7+** avec interface native **WPF Dark-Mode multilingue à 6 onglets** (détection automatique de la langue Windows), support des points **Streamer.bot** et **StreamElements**, chances de survie par rôle avec bonus d'équipe, audio SFX/BGM intégré et mise à jour GitHub double canal.

---

## ✨ Points forts

- **🖥️ Interface WPF Dark-Mode multilingue (6 onglets) :** S'ouvre automatiquement dans la langue de Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl` ; anglais par défaut). Changer de langue dans l'onglet 3 met à jour l'interface en direct et sauvegarde dans `plugins\sbot_bankheist\data\settings.json`. En mode `custom`, la GUI reste en anglais tandis que le chat utilise vos textes personnalisés.
- **💰 Deux systèmes de points :** Variables locales **Streamer.bot** ou **StreamElements Loyalty API** (JWT stocké dans `data\streamelements_jwt.txt`).
- **🛡️ Survie par rôle & bonus d'équipe :** Chances individuelles (Broadcaster, Mod, VIP, Spectateur) plus bonus d'équipe.
- **🔊 Audio SFX & BGM intégré :** 5 effets d'événement et 3 pistes BGM en boucle avec volumes séparés.

---

## 🚀 Démarrage rapide

1. Ouvrez **Streamer.bot** (v1.0.7+) → **Import** → collez [`import.sb`](../import.sb) *(ou le bloc du [README principal](../README.md))*.
2. Lancez **`[Bankheist] - Settings GUI - Open GUI`** *(clic droit → **Test Trigger**)* → configurez vos réglages → cliquez sur **`💾 Enregistrer`**.
3. Activez **`!raub`** dans **Commands** → `[sbot_bankheist] Bankheist` (renommable en `!heist` ou `!braquage`).

---

## 🎮 Commandes

| Commande | Permission | Description |
| :--- | :--- | :--- |
| **`!raub <mise\|all>`** | Tous | Démarre ou rejoint un braquage. |
| **`!raub status`** | Tous | Affiche l'état du lobby ou du cooldown. |
| **`!heistUpdate [stable\|dev]`** | **Broadcaster uniquement** | Vérifie les mises à jour sur GitHub. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Broadcaster uniquement** | Télécharge [`update.sb`](../update.sb) (ou [`import.sb`](../import.sb) avec `full`) avec vérification SHA256. |

---

## 🔄 Mises à jour & Licence

- Utilisez [`update.sb`](../update.sb) pour les mises à jour courantes sans perdre vos paramètres.
- Licence : **Apache-2.0** — voir [LICENSE](../LICENSE).
