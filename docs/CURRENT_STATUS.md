# Current version and acceptance

**Recovery 2.4.7 is the current private installer candidate.** When Windows contrast mode is on, the desktop app and installer use Windows colours instead of the branded backgrounds and primary buttons. The normal palette returns when contrast mode is turned off. The candidate installs 113 verified files and remains unsigned and unpublished. The tested physical TV is still the LG OLED55CX6LA; this is not a new compatibility claim.

| Item | Latest evidence |
| --- | --- |
| Update without uninstalling | 2.4.4 to 2.4.5 passed through the normal Windows 11 VM installer UI; settings, pairing, shortcuts, uninstall registration and the idle audio task were preserved. |
| Source regression | 279 passed, 2 expected live-HLS skips, 0 failures on Windows. |
| Update guards | Active-session refusal, settings preservation, concurrent update refusal and rollback at both replacement stages passed. |
| Packaged install/uninstall | 24 guarded checks on 2.4.7; normal GUI clean-profile install verified in the Windows 11 VM. |
| LG picture and sound | Recovery 2.4.6 passed the physical LG OLED55CX6LA picture, TV sound, and audible laptop sound after Stop. Recovery 2.4.7 does not change TV/audio code. |
| FFmpeg provenance | The specific libzvbi/LittleCMS findings were addressed in the rebuilt runtime; pinned build evidence, notices, source archives and reconstruction instructions are retained. |
| Accessibility | Tested Windows contrast theme with both windows open, plus app startup in contrast mode. NVDA read the Find TVs result in contrast mode. Setup (2.4.7) and the control panel (2.4.6) had their key controls checked at 200% scale. |
| Public installer | Not published. Existing GitHub package releases remain drafts. Source availability is not a claim that a general installer release has passed acceptance. |

## Recovery 2.4.7 follow-up

- In a Windows 11 QA VM, switched on the system contrast theme while Setup was open, installed through the normal GUI into a clean app-data folder, and verified the hashes and sizes of all 113 installed files. No saved TV settings were created.
- Opened the installed app while contrast mode was already on, then switched to normal, back to contrast, and back to normal without restarting the app. Screen captures matched the system window colour, with no residual branded primary-button colour in contrast mode. In contrast mode, keyboard activation of Find TVs moved focus to the results and NVDA spoke the result. This checks one Windows contrast palette, not a full independent usability audit.
- At Windows 200% (192 DPI, 2560 × 1440), the installer checkbox, Install button, Close button and progress log were visible and accepted keyboard focus. This was a layout and focus check, not a second installation or a human usability study.
- The 24 guarded installer checks passed, including runtime checks and install/uninstall safety. This palette change does not change the TV or audio behaviour tested on 2.4.6.

## Recovery 2.4.6 follow-up

- The normal Windows 11 installer updated 2.4.5 to 2.4.6 in a separate account, preserved saved settings, and reopened from the desktop shortcut. All 113 installed files matched the manifest. The guarded installer suite passed 24 checks, including installed-runtime fixtures.
- On the physical LG OLED55CX6LA, the old local TV address no longer reached the set. Finding, selecting and saving the TV again restored the connection. The receiver reported advancing video and the owner confirmed both the laptop desktop picture and Windows app audio on the TV. Stop completed, logged laptop audio restoration, cleared the pending audio state, and left no streaming listeners. The owner also confirmed that sound returned to the laptop after Stop. This does not imply broader TV support.

### Clean Windows 11 retest

- Installed 2.4.6 through the normal GUI into an empty app-data location in the isolated VM's existing QA Windows account. All 113 installed files verified, with no saved TV settings. This was not an independent customer or an Internet-download test.
- The clean keyboard/NVDA retest verified that Find TVs held focus before the manual scan, focus moved to the actual results, and NVDA spoke the result. A separate attempt lacking initial focus was inconclusive, not a pass.
- At verified 200% scale (192 DPI), Find TVs and the lower activity log were focusable; the window scrolled to reveal the lower controls. In 2.4.6, some panels and buttons retained branded colours beside system-themed controls; the scoped contrast fix is in 2.4.7.

## Using the current private installer

GitHub source updates do not replace an existing installation. Existing private-preview testers open the newer installer and choose **Update I'm-accessibility**. If a TV stream is running, use **Stop TV stream** first and wait for laptop sound to return. The updater closes an idle app normally. There is no need to uninstall the previous version. Opening the same installer again offers **Open installed app**.

New users should not be directed through developer commands as an accessible product-installation flow. The source [setup guide](SETUP.md) is for developers until an accepted public installer is available.

## Remaining public-installer checks

1. Before any broader accessibility claim, finish an independent human usability review.
2. Establish publisher signing and verify the actual Internet-download/SmartScreen experience, without bypassing security prompts.
3. Host the exact matching FFmpeg source parts and rebuild appendix alongside any authorised binary; verify recipient downloads and checksums.
4. Recovery 2.4.6 already passed physical picture, TV audio, and audible laptop audio restoration after Stop. Reconnect after finding and saving the changed TV address also passed. This does not verify automatic recovery from a controlled DHCP renewal.

The original project licence and third-party notices are unchanged. No new binary publication is authorised by restoring public source access.

## Evidence

- [2.4.5 update, package hashes and preservation](PRIVATE_UPDATE_2_4_5_2026-11-11.md)
- [2.4.4 Windows VM lifecycle checks](WINDOWS_VM_UNATTENDED_2_4_4_2026-11-10.md)
- [Source delivery materials and actual NVDA observations](PRIVATE_RELEASE_KIT_AND_NVDA_2026-11-11.md)
- [FFmpeg reconstruction and licence exclusions](FFMPEG_PRIVATE_REBUILD_2026-11-10.md)
- [Earlier 2.1/2.2 physical results](TV_SELECTION_RECOVERY_2026-11-09.md)

Dated reports preserve what was known at the time. This page supersedes their historical statements about which version is current or which checks had not yet run.
