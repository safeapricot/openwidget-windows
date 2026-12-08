<div align="center">

# OpenWidget for Windows

**Lightweight, native frosted-glass desktop companion for Windows 10 & 11 — single ~550 KB `.exe`, zero dependencies, 0.0% idle CPU.**

[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20(x64)-0078D6?style=for-the-badge&logo=windows)](https://github.com/safeapricot/openwidget-windows)
[![C# WPF](https://img.shields.io/badge/C%23%20%2F%20WPF-~550%20KB-68217A?style=for-the-badge&logo=csharp)](https://github.com/safeapricot/openwidget-windows)
[![RAM Footprint](https://img.shields.io/badge/RAM-~23%20MB-10B981?style=for-the-badge)](https://github.com/safeapricot/openwidget-windows)
[![Idle CPU](https://img.shields.io/badge/Idle%20CPU-0.0%25-38BDF8?style=for-the-badge)](https://github.com/safeapricot/openwidget-windows)
[![Languages](https://img.shields.io/badge/UI-English%20%7C%20T%C3%BCrk%C3%A7e-E2925C?style=for-the-badge)](https://github.com/safeapricot/openwidget-windows)

<br />

[![Download OpenWidget v3.2.1](https://img.shields.io/badge/DOWNLOAD%20v3.2.1-OpenWidget%20ZIP-E2925C?style=for-the-badge&logo=windows)](https://github.com/safeapricot/openwidget-windows/releases/download/v3.2.1/OpenWidget-v3.2.1.zip)

*Download the `.zip`, extract anywhere, and run **`OpenWidget.exe`**.*

<br />

<img src="preview.jpg" alt="OpenWidget Desktop Preview" width="960" />

</div>

---

## Featured: Live Wireless Battery Right on Your Taskbar

<div align="center">
  <img src="taskbar-preview.png" alt="OpenWidget Taskbar Wireless Battery Overlay" width="240" />
</div>

See real-time battery percentages for your **wireless mouse, headset, keyboard, and gamepad** directly on the **Windows Taskbar** — without opening bloated vendor apps like G HUB, Synapse, iCUE, or GG Engine.

- **Clean Status Colors:** **Green** while charging, **Red** at `≤ 10%` with an optional Windows low-battery alert.
- **Smart Behavior:** Automatically hides during fullscreen games/videos and reappears on desktop.
- **Broad Native Support:** **Logitech** (HID++ 2.0/1.0, LIGHTSPEED, Bolt, Unifying, G Headsets), **Razer** (HyperSpeed & BlackShark), **Corsair** (Bragi, Slipstream, Void/HS70/HS80), **SteelSeries** (Arctis & Nova), **HyperX**, **ATK / VXE / Scyrox / CompX** (with Polling Rate `125–8000 Hz` & voltage), **Bluetooth / BLE**, **Generic HID**, and **XInput/DirectInput**.
- **Toggle Anytime:** Enable in **Settings → Widgets → Taskbar Device Batteries** or via the System Tray menu.

---

## Core Features

- **Main Desktop Sidebar:**
  - **Weather:** Live temperature, feels-like, humidity, wind, rain & 3-day forecast (`°C` / `°F`, auto-GPS or manual city, no API key needed).
  - **Monitor Brightness:** Auto-detects all displays — supports **Windows HDR SDR White Level** (bypassing firmware brightness locks) + **DDC/CI**, `Linked / Separate` sync, mouse-wheel `±5%` control, and quick presets (`15%`, `40%`, `75%`, `100%`).
  - **Wireless Devices:** Live battery levels, charging state & polling rate (`Hz`), hidden automatically when no wireless device is connected.
  - **Hardware Telemetry:** Auto-detected **CPU** (model, temp, load & sparkline), **RAM**, **NVIDIA GPU & VRAM** (`nvml.dll` C-API), **Network & Ping**, and **Disks** — show/hide or drag-and-drop reorder any section.
  - **Clipboard & Mic Mute:** Zero-polling clipboard history (`WM_CLIPBOARDUPDATE`) and instant **one-click System Tray / `Ctrl + Shift + M`** microphone mute.
- **Activity Widget** *(Companion Window — enable in Settings → Widgets)*:
  - **4 Modes:** **Default** (Stopwatch), **Gaming** (automatic game detection), **Study** (Pomodoro), and **Work** (click Study pill a second time to switch to Work Mode).
  - **Yearly Heatmap & Breakdown:** 10h proportional day squares with distinct Study / Work / Gaming bands + 8h PC uptime background, **Weekly & Monthly Activity Summary** strip in Detailed Day View (per game & completed tasks), **`[+]` manual time entry**, and **`[+]` Daily Journal** notes with power-loss-safe `.dat` + `.bak` storage.
- **Smart To-Do List** *(Companion Window — Smart Auto / Always On / Off in Settings → Widgets)*:
  - Auto-shows when active tasks exist and auto-hides when empty; **3 customizable priority tiers** (`Urgent`, `To-Do`, `Someday`) with FIFO sorting, completed archive + **Undo**, quick-add from Activity **`[+]`** / Calendar **`✓`** / System Tray, and automatic sync to **Activity Daily Summary**.
- **Calendar Widget** *(Companion Window — enable in Settings → Widgets)*:
  - Mini monthly calendar + daily agenda with Google Calendar / private `.ics` feed sync and quick event creation.
- **Native Polish:** Full 3-layer theme customization (**Accent Color**, independent **Background / Surface Tint**, and **Text & Icon Color**), custom frosted-glass **OpenWidget Color Picker + Screen Eyedropper**, one-click **Match Wallpaper** auto-accent extraction, opacity slider (`30%–100%`), `Win + D` (Show Desktop) immunity, Per-Monitor DPI crispness, and a quick first-run **Setup Wizard** (`EN / TR`).

### Quick Start

1. Download **`OpenWidget-v3.2.1.zip`** from the button above and extract it to a folder.
2. Run **`OpenWidget.exe`**, pick your language (`EN`/`TR`), location, and optional companion widgets in the Setup Wizard.

<details>
<summary><b>Build from Source (No Visual Studio required)</b></summary>

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 /win32icon:app.ico /lib:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:System.Device.dll /out:OpenWidget.exe OpenWidget.cs
```

</details>

---

## 🇹🇷 Kısa Türkçe Özet

**OpenWidget**, Windows 10/11 için tek bir **~550 KB `.exe`** dosyasından oluşan, sıfır kurulumlu ve **`%0.0` boşta CPU** tüketen yerel masaüstü widget'ıdır.

- **Görev Çubuğunda Kablosuz Pil Göstergesi:** Kablosuz fare, kulaklık, klavye ve kumanda şarj yüzdelerini ekstra sürücü yazılımı olmadan doğrudan Windows taskbar'ında gösterir (**şarjda yeşil**, **`≤ %10` kırmızı + isteğe bağlı düşük pil bildirimi**; tam ekranda otomatik gizlenir). **Ayarlar → Ek Widget'lar** kısmından tek tıkla açabilirsiniz.
- **Ana Widget:** Canlı **Hava Durumu**, **Monitör Parlaklığı**, **Kablosuz Cihazlar**, **Donanım Telemetrisi** (CPU/RAM/GPU/VRAM/Ağ & Ping/Diskler), **Pano Geçmişi** ve **Sistem Tepsisi / `Ctrl + Shift + M`** tek tık mikrofon susturma; tüm modüller **sürükle-bırak** ile sıralanabilir. **3 katmanlı tema özelleştirmesi** (*Ana Tema Rengi*, bağımsız *Arka Plan / Yüzey Tonu* ve *Yazı & İkon Rengi*), buzlu cam **OpenWidget Renk Seçici + Ekran Damlalığı**, tek tıkla **Duvar Kağıdımdan Al** ve saydamlık ayarı (`%30–%100`) içerir.
- **Akıllı To-Do, Aktivite & Takvim Widget'ları** *(Ek Widget'lardan isteğe bağlı açılır)*:
  - **Akıllı Yapılacaklar Listesi:** Aktif görev varken otomatik görünür, boşken otomatik gizlenir; özelleştirilebilir **3 öncelik seviyesi** (*Acil / Yapılacaklar / Bi ara yapılacaklar*, FIFO sıralama), tamamlananlar arşivi + **Geri Al** ve Aktivite Günlük Özeti senkronizasyonu.
  - **Aktivite Widgeti:** `Default`, otomatik oyun algılayan **Eğlence**, **Ders** (Pomodoro) ve **İş Modu** (Ders butonuna 2. tıkta açılır), başlıkta **`[+]` Günlük notu ekleme**, günlere detaylı bakışta **Haftalık & Aylık Aktivite Özeti** şeridi, manuel süre ekleme ve yıllık ısı haritası.
  - **Takvim Widget'ı:** Mini aylık takvim, günlük ajanda ve Google Takvim (`.ics`) senkronizasyonu.
- **Kurulum:** [OpenWidget-v3.2.1.zip](https://github.com/safeapricot/openwidget-windows/releases/download/v3.2.1/OpenWidget-v3.2.1.zip) dosyasını indirip klasöre çıkarın ve `OpenWidget.exe`'yi çalıştırın.

---

## License

MIT License — Created by [@safeapricot](https://github.com/safeapricot).
