# SMARTCLASS Windows — Building `SMARTCLASS_Setup.exe` (Self-Contained 64-bit Installer)

End users on classroom Windows 10 / 11 smartboards do **not** need Visual Studio, .NET SDK, or internet access—`SMARTCLASS_Setup.exe` bundles the entire self-contained 64-bit .NET 8 + WPF runtime, SQLite (`e_sqlite3.dll`), PDFium (`pdfium.dll`), PdfSharpCore, QRCoder, Arabic (RTL) & English (LTR) support, Start Menu & Desktop shortcuts, and automatic offline local firewall configuration.

---

## Option A — Generate `SMARTCLASS_Setup.exe` via GitHub Actions (No Local Windows Tools Needed)
1. Push this repository to GitHub (the workflow is already included at `.github/workflows/build-windows-installer.yml`).
2. Open the **Actions** tab → select **Build SMARTCLASS Windows Installer (SMARTCLASS_Setup.exe)** → click **Run workflow**.
3. Microsoft's real `windows-latest` 64-bit runner will automatically:
   - Run all automated **xUnit** tests (`SmartClass.Core.Tests`, `SmartClass.Storage.Tests`, `SmartClass.Networking.Tests`).
   - Publish the self-contained 64-bit Windows build (`win-x64`, `--self-contained true`).
   - Compile **`SMARTCLASS_Setup.exe`** with **Inno Setup 6** (with Arabic RTL & English LTR wizard).
   - Run an automated silent install & uninstall smoke test verifying `SMARTCLASS.exe`, Start Menu shortcut, and Desktop shortcut.
4. Download **`SMARTCLASS_Setup.exe`** directly from the workflow **Artifacts** section.

---

## Option B — Build `SMARTCLASS_Setup.exe` Locally on a Windows 10 / 11 PC
### Prerequisites (Build Machine Only — Not Required on Classroom Smartboards)
Install via `winget` in PowerShell:
```powershell
winget install Microsoft.DotNet.SDK.8
winget install JRSoftware.InnoSetup
```

### One-Command Installer Build
Open PowerShell inside `smartclass-windows/` and run:
```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\installer\build-installer.ps1
```

### Output
- Installer: `smartclass-windows\dist\SMARTCLASS_Setup.exe`
- Checksum: `smartclass-windows\dist\SMARTCLASS_Setup.exe.sha256`

---

## Post-Installation Verification Checklist (Target Windows 10/11 64-bit PC)
- [ ] Run `SMARTCLASS_Setup.exe` on a clean Windows 10/11 64-bit PC **with no .NET SDK and no internet connection**.
- [ ] Verify Arabic (RTL) and English (LTR) installer wizard language selector works cleanly.
- [ ] Verify Desktop shortcut (`SMARTCLASS`) and Start Menu shortcut (`SMARTCLASS`) are created automatically.
- [ ] Launch `SMARTCLASS` offline -> confirms Arabic RTL default, English LTR switcher, Dark/Light themes, persistent settings on restart, Whiteboard/PDF open & export, SQLite lesson library, and offline QR code pairing.
