# ⚡ SensiOX - Universal Windows Gaming Mouse Tuning Utility

**SensiOX** is a high-performance, lightweight, universal Windows desktop application built in C# (.NET / WPF / WinUI 3 architecture). It empowers competitive gamers and power users to create, persist, and dynamically switch mouse DPI profiles, polling rates, and in-game sensitivity multipliers without relying on heavy vendor software suite bloat.

---

## 🛡 Anti-Cheat & Security Policy Compliance

SensiOX is designed from the ground up for strict anti-cheat engine compatibility (Riot Vanguard, Easy Anti-Cheat, BattEye, Call of Duty Ricochet, Valve VAC).

- ❌ **No DLL Injection**
- ❌ **No Kernel Drivers**
- ❌ **No Game Process Memory Editing**
- ❌ **No Virtual Device Spoofing or Input Emulation**
- ✅ **100% User-Mode Windows Win32 API Compliant** (`SystemParametersInfo`, Raw Input HID, `WS_EX_NOACTIVATE` Overlay Windows).

---

## 🔥 Key Features

1. **DPI & Hardware Profiles**
   - Unlimited profiles (Name, DPI range 100-32000, Polling rate 125-8000Hz, Windows pointer speed 1-20, Acceleration toggle, Angle snapping, Lift-Off Distance (LOD), RGB color, Scroll speed).
2. **Game Sensitivity Mapping**
   - Game-specific Hipfire, ADS, Sniper sensitivity, Horizontal/Vertical multipliers, Acceleration curves, Precision mode, and eDPI calculator.
3. **Transparent Game Overlay**
   - Non-focus-stealing transparent overlay (`ALT + Mouse Button 5`) rendering over DirectX, Vulkan, and OpenGL games.
4. **Global Hotkeys & OSD Notifications**
   - Instant profile switching hotkeys (`CTRL + 1..9`) with 2-second animated On-Screen Display notifications.
5. **Auto-Switching Per Game Process**
   - Asynchronous process monitor automatically switching profiles on game launch (`cs2.exe`, `valorant.exe`, `pubg.exe`, `fortnite.exe`, `fivem.exe`, `gta5.exe`) and restoring defaults on game exit.
6. **Hardware Detection & Official SDK Interop**
   - Supports Logitech G HUB, Razer Chroma, Corsair iCUE, SteelSeries GG, Glorious Core, Pulsar, Lamzu with standard Windows HID API fallback.
7. **Real-Time Preview Canvas**
   - Live telemetry showing velocity, input polling latency, distance moved, and sensitivity curve simulation.
8. **Plugin Architecture**
   - Dynamic plugin system supporting Discord Rich Presence, OBS Studio Stream Source, RGB Ecosystem Sync, and Custom Scripts.

---

## 📁 Visual Studio Solution Structure

```
SensiOX.sln
 ├── SensiOX.Core         (Domain Models, Win32 P/Invoke Native Methods, Security Guardrails)
 ├── SensiOX.Devices      (HID Detection Service, Vendor SDK Interop Abstraction)
 ├── SensiOX.Profiles     (SQLite & JSON Profile Repository, Auto-Backup & Migration)
 ├── SensiOX.Services     (Process Monitor, Global Hotkeys, OSD Toast Notifications)
 ├── SensiOX.Overlay      (Transparent Non-Focus DirectX/Vulkan/OpenGL Overlay Window)
 ├── SensiOX.Plugins      (Plugin Framework SDK, Discord RPC, OBS, RGB Sync Sample Extensions)
 ├── SensiOX.UI           (Modern Fluent Dark Gaming GUI, Dashboard, Profile Editor)
 └── SensiOX.Tests        (MSTest / Unit Test Suite)
```

---

## 🛠 Build & Run Instructions

### Prerequisites
- Windows 10 / 11 64-bit
- Visual Studio 2022 / Build Tools or Roslyn C# Compiler

### Quick Build Scripts
- **Build Core Engine Library**:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\build_engine.ps1
  ```
- **Build Standalone Application**:
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\build_app.ps1
  ```
- **Build via Visual Studio / MSBuild**:
  ```cmd
  MSBuild.exe .\SensiOX.sln /p:Configuration=Release
  ```

---

## 📜 License
Licensed under MIT License.
