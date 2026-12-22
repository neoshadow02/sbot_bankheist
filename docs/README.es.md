🌐 **Idiomas:** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · **🇪🇸 Español** · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Idiomas](https://img.shields.io/badge/Idiomas-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Consejo:** También puedes instalar y actualizar este plugin con 1 clic desde **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Un **minijuego multilingüe de atraco al banco** para **Streamer.bot v1.0.7+** con interfaz nativa **WPF Dark-Mode multilingüe de 6 pestañas** (detecta automáticamente el idioma de Windows), soporte para puntos de **Streamer.bot** y **StreamElements**, probabilidades de supervivencia por rol con bono de equipo, audio SFX/BGM integrado y actualizador de GitHub.

---

## ✨ Características principales

- **🖥️ Interfaz WPF Dark-Mode multilingüe (6 pestañas):** Se abre automáticamente en el idioma de Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; inglés por defecto). Cambiar el idioma en la pestaña 3 actualiza la GUI en vivo y se guarda en `plugins\sbot_bankheist\data\settings.json`. En modo `custom`, la GUI usa inglés y el chat usa tus textos personalizados.
- **💰 Dos sistemas de puntos:** Variables locales de **Streamer.bot** o **StreamElements Loyalty API** (JWT guardado por separado en `data\streamelements_jwt.txt`).
- **🛡️ Supervivencia por rol y bono de equipo:** Probabilidades por rol (Broadcaster, Mod, VIP, Viewer) más bono acumulativo por equipo.
- **🔊 Audio SFX y BGM integrado:** 5 efectos de evento y 3 pistas BGM en bucle con volúmenes independientes.

---

## 🚀 Inicio rápido

1. Abre **Streamer.bot** (v1.0.7+) → **Import** → pega [`import.sb`](../import.sb) *(o el bloque del [README principal](../README.md))*.
2. Ejecuta **`[Bankheist] - Settings GUI - Open GUI`** *(clic derecho → **Test Trigger**)* → configura los ajustes → pulsa **`💾 Guardar`**.
3. Activa **`!raub`** en **Commands** → `[sbot_bankheist] Bankheist` (puedes renombrarlo a `!heist` o `!atraco`).

---

## 🎮 Comandos

| Comando | Permiso | Descripción |
| :--- | :--- | :--- |
| **`!raub <cantidad\|all>`** | Todos | Inicia o se une a una lobby de atraco. |
| **`!raub status`** | Todos | Muestra el estado actual de la lobby o cooldown. |
| **`!heistUpdate [stable\|dev]`** | **Solo Broadcaster** | Busca actualizaciones en GitHub. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Solo Broadcaster** | Descarga [`update.sb`](../update.sb) (o [`import.sb`](../import.sb) con `full`) con verificación SHA256. |

---

## 🔄 Actualizaciones y Licencia

- Usa [`update.sb`](../update.sb) para actualizaciones seguras sin perder tus ajustes.
- Licencia: **Apache-2.0** — ver [LICENSE](../LICENSE).
