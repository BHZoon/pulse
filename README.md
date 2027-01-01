# Pulse

Pulse is an independent Codex usage monitor for Windows with an optional Android companion. The Windows app reads the local Codex session and shows daily token totals, account limits, credits and active tasks. Android displays the dashboard and an ongoing notification with remaining usage and the estimated agent count.

## Screenshots

Both Windows views use sample data.

**Usage** shows daily token totals, remaining limits and credit balance.

![Pulse Usage tab with a seven-day token chart, three running agents and remaining limits](docs/screenshots/usage.png)

**Agents** shows each task, the latest action and the agent’s progress update.

![Pulse Agents tab showing three example tasks and their latest updates](docs/screenshots/agents.png)

## Windows

Use 64-bit Windows 10 or 11, PowerShell 7.3 or newer and the .NET Framework 4.8 compiler. Install the Codex CLI or open the desktop app with Codex. Run these commands from the repository root.

```powershell
./windows/build.ps1
./windows/Pulse.exe
```

For a Program Files installer, add Inno Setup 6.7.4 to PATH and run `./windows/build.ps1 -Installer`. The installer appears in `dist`. Installation requires administrator access.

Choose **Sign in with Codex** if needed. Codex handles browser authentication. Account data depends on the installed Codex version and available usage reports. Local history may include multiple accounts sharing a Codex home folder. Days use UTC. Token totals are not billing estimates.

## Android

The Android dashboard shows daily usage, remaining limits and the active agent count. This screenshot was edited to show sample data.

<p align="center">
  <img src="docs/screenshots/android.png" width="340" alt="Pulse on Android showing seven days of token usage, remaining weekly allowance and three active agents">
</p>

Build on Windows with PowerShell 7.3+, JDK 17 on PATH, Android SDK Platform 35 and Build Tools 35.0.0. Set `ANDROID_HOME` to the SDK directory. Android 8 or later is required.

```powershell
./android/build.ps1
```

This creates an unsigned APK for inspection. For installation, supply your own single-key keystore outside the checkout. The signer prompts for the password.

```powershell
./android/build.ps1 -Keystore "D:\private\my-key.p12"
```

Install `dist/Pulse.apk`. Keep the signing key private and reuse it for updates.

## Pair a phone

1. Connect both devices to the same trusted private network. In Windows Pulse, choose **Pair phone** and select the PC address on that network.
2. Save the pairing file and transfer it privately to your phone. If Windows prompts, allow Pulse only on private networks. The listener uses TCP port 48736.
3. Import the file in Android Pulse and allow notifications. Delete the transfer copies after pairing. Keep Windows Pulse running.
4. To revoke access, select **Phone • On** in Windows Pulse. Revoke before uninstalling or changing networks. Pair again if the PC address changes.

**Protect the pairing file like a password.** Anyone with the file and network access to the listener can read usage and agent messages, including task text. The phone checks the pinned certificate over TLS. Windows stores pairing material using the current user’s data protection keys. Android keeps its copy in app preferences. Windows uninstall leaves settings and pairing data in the user profile.

## Refresh and limitations

Windows estimates active agents from unfinished local turns updated in the last five minutes. Quiet tasks may disappear. Windows checks activity every five seconds and account limits about every three minutes. Android polls every 15 seconds while monitoring runs. The phone relies on the PC for data. Background restrictions or sleep can delay updates.

Keep pairing files, signing keys, local logs, screenshots, generated packages and account data out of commits. The ignore rules allow only source and project assets by default.
