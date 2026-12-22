🌐 **Diller:** [🇩🇪 Deutsch](README.de.md) · [🇬🇧 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português](README.pt-br.md) · **🇹🇷 Türkçe** · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

# 🏦 Streamer.bot Bankheist Minigame (`sbot_bankheist`)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Diller](https://img.shields.io/badge/Diller-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v3.1.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **İpucu:** Bu eklentiyi **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)** üzerinden tek tıkla kurup güncelleyebilirsiniz.

**Streamer.bot v1.0.7+** için **6 sekmeli çok dilli karanlık mod WPF Ayarlar arayüzü** (ilk açılışta Windows dilini otomatik algılar), **Streamer.bot** ve **StreamElements** puan desteği, role göre hayatta kalma oranları, ekip bonusu, dahili SFX/BGM ses motoru ve çift kanallı GitHub güncelleyici içeren çok dilli **Banka Soygunu mini oyunu**.

---

## ✨ Öne Çıkanlar

- **🖥️ Çok Dilli Karanlık Mod WPF Arayüzü (6 Sekme):** İlk açılışta Windows dilinde açılır (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; varsayılan `en`). 3. sekmede dil değiştirildiğinde arayüz anında güncellenir ve `plugins\sbot_bankheist\data\settings.json` dosyasına kaydedilir. `custom` modunda arayüz İngilizce kalır, sohbet özel metinlerinizi kullanır.
- **💰 İki Puan Sistemi:** **Streamer.bot** yerel kullanıcı değişkenleri veya **StreamElements Loyalty API** (JWT ayrı olarak `data\streamelements_jwt.txt` dosyasında saklanır).
- **🛡️ Role Göre Şanslar ve Ekip Bonusu:** Yayıncı, Moderatör, VIP ve İzleyici için ayrı oranlar + ekip bonusu.
- **🔊 Dahili SFX ve BGM Motoru:** 5 olay sesi ve 3 döngülü arka plan müziği.

---

## 🚀 Hızlı Başlangıç

1. **Streamer.bot** (v1.0.7+) → **Import** → [`import.sb`](../import.sb) içeriğini yapıştırın *(veya [ana README](../README.md) bloğunu kopyalayın)*.
2. **`[Bankheist] - Settings GUI - Open GUI`** çalıştırın *(sağ tık → **Test Trigger**)* → ayarları yapıp **`💾 Kaydet`** tıklayın.
3. **Commands** → `[sbot_bankheist] Bankheist` altında **`!raub`** komutunu etkinleştirin (dilerseniz `!heist` veya `!soygun` olarak yeniden adlandırabilirsiniz).

---

## 🎮 Komutlar

| Komut | Yetki | Açıklama |
| :--- | :--- | :--- |
| **`!raub <miktar\|all>`** | Herkes | Yeni banka soygunu başlatır veya aktif lobiye katılır. |
| **`!raub status`** | Herkes | Lobi / bekleme süresi durumunu gösterir. |
| **`!heistUpdate [stable\|dev]`** | **Yalnızca Yayıncı** | GitHub güncellemelerini kontrol eder. |
| **`!heistGetUpdate [force] [full] [stable\|dev]`** | **Yalnızca Yayıncı** | [`update.sb`](../update.sb) (veya `full` ile [`import.sb`](../import.sb)) dosyasını SHA256 doğrulamasıyla indirir. |

---

## 🔄 Güncellemeler ve Lisans

- Ayarlarınızı kaybetmeden güncellemek için [`update.sb`](../update.sb) kullanın.
- Lisans: **Apache-2.0** — bkz. [LICENSE](../LICENSE).
