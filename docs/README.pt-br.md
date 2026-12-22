🌐 **Idiomas:** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · **🇧🇷 Português** · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Idiomas](https://img.shields.io/badge/Idiomas-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Dica:** Você também pode instalar e atualizar este plugin com 1 clique pelo **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Um **minijogo multilíngue de assalto ao banco** para **Streamer.bot v1.0.7+** com interface nativa **WPF Dark-Mode multilíngue de 6 abas** (detecção automática do idioma do Windows), suporte a pontos do **Streamer.bot** e **StreamElements**, chances de sobrevivência por função com bônus de equipe, áudio SFX/BGM integrado e atualizador GitHub de canal duplo.

---

## ✨ Destaques

- **🖥️ Interface WPF Dark-Mode multilíngue (6 abas):** Abre automaticamente no idioma do Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; inglês como padrão). Alterar o idioma na aba 3 atualiza a interface na hora e salva em `plugins\sbot_bankheist\data\settings.json`. No modo `custom`, a GUI fica em inglês enquanto o chat usa seus textos personalizados.
- **💰 Dois sistemas de pontos:** Variáveis locais do **Streamer.bot** ou **StreamElements Loyalty API** (JWT salvo em `data\streamelements_jwt.txt`).
- **🛡️ Sobrevivência por função e bônus de equipe:** Chances individuais (Broadcaster, Mod, VIP, Espectador) mais bônus acumulativo.
- **🔊 Áudio SFX e BGM integrado:** 5 efeitos de evento e 3 trilhas BGM em loop com volumes separados.

---

## 🚀 Início rápido

1. Abra o **Streamer.bot** (v1.0.7+) → **Import** → cole [`import.sb`](../import.sb) *(ou o bloco do [README principal](../README.md))*.
2. Execute **`[Bankheist] - Settings GUI - Open GUI`** *(botão direito → **Test Trigger**)* → configure → clique em **`💾 Salvar`**.
3. Ative **`!raub`** em **Commands** → `[sbot_bankheist] Bankheist` (pode renomear para `!heist` ou `!assalto`).

---

## 🎮 Comandos

| Comando | Permissão | Descrição |
| :--- | :--- | :--- |
| **`!raub <valor\|all>`** | Todos | Inicia ou entra em um assalto ao banco. |
| **`!raub status`** | Todos | Mostra o status atual da lobby ou cooldown. |
| **`!heistUpdate [stable\|dev]`** | **Somente Broadcaster** | Verifica atualizações no GitHub. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Somente Broadcaster** | Baixa [`update.sb`](../update.sb) (ou [`import.sb`](../import.sb) com `full`) com verificação SHA256. |

---

## 🔄 Atualizações e Licença

- Use [`update.sb`](../update.sb) para atualizações seguras sem perder suas configurações.
- Licença: **Apache-2.0** — veja [LICENSE](../LICENSE).
