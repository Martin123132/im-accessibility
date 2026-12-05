# Current version and acceptance

**Recovery 2.4.6 is the current private installer candidate.** It fixes first-run focus after a manual Find TVs scan. The results list exposes the result count or error without selecting a TV; moving elsewhere during a scan keeps focus where you left it. The Windows source suite passed 279 checks with two expected live-stream skips and no failures. The candidate bundled 113 verified files. This is not a published installer or a new physical TV compatibility claim.

The prior Recovery 2.4.5 package adds in-place updating. The recorded physical picture and speaker result below is from Recovery 2.4.4. GitHub source updates do not replace an existing installation.

| Item | Latest evidence |
| --- | --- |
| Update without uninstalling | 2.4.4 to 2.4.5 passed through the normal Windows 11 VM installer UI; settings, pairing, shortcuts, uninstall registration and the idle audio task were preserved. |
| Source regression | 278 passed, 2 expected live-HLS skips, 0 failures. |
| Update guards | 18 checks, including active-session refusal, preserved settings, concurrent update refusal and rollback after both replacement stages. |
| Packaged install/uninstall | 23 guarded checks; separate real Windows 11 account also passed the ordinary update, reopen and uninstall paths. |
| LG picture and sound | Owner confirmed 2.4.4 Windows VM picture and LG-speaker sound, and subsequently reported the laptop installation working. 2.4.5 TV/audio/discovery code and runtime executables are unchanged. |
| FFmpeg provenance | The specific libzvbi/LittleCMS findings were addressed in the rebuilt runtime; pinned build evidence, notices, source archives and reconstruction instructions are retained. |
| Accessibility | Real NVDA focus/control/dialog checks were recorded. Discovery completion was not automatically announced in 2.4.4. The 2.4.6 clean app-profile retest verified actual focus handoff and an NVDA speech-log announcement. At Windows 200% scaling, Find TVs and the lower activity log received focus and the lower controls scrolled into view. Full human usability and consistent high-contrast styling remain open. |
| Public installer | Not published. Existing GitHub package releases remain drafts. Source availability is not a claim that a general installer release has passed acceptance. |

## Recovery 2.4.6 follow-up

- The normal Windows 11 installer updated 2.4.5 to 2.4.6 in a separate account, preserved saved settings, and reopened from the desktop shortcut. All 113 installed files matched the manifest. The guarded installer suite passed 24 checks, including installed-runtime fixtures.
- On the physical LG OLED55CX6LA, the old local TV address no longer reached the set. Finding, selecting and saving the TV again restored the connection. The receiver reported advancing video and the owner confirmed both the laptop desktop picture and Windows app audio on the TV. Stop completed, logged laptop audio restoration, cleared the pending audio state, and left no streaming listeners. The owner also confirmed that sound returned to the laptop after Stop. This does not imply broader TV support.

### Clean Windows 11 retest

- Installed 2.4.6 through the normal GUI into an empty app-data location in the isolated VM's existing QA Windows account. All 113 installed files verified, with no saved TV settings. This was not an independent customer or an Internet-download test.
- The clean keyboard/NVDA retest verified that Find TVs held focus before the manual scan, focus moved to the actual results, and NVDA spoke the result. A separate attempt lacking initial focus was inconclusive, not a pass.
- At verified 200% scale (192 DPI), Find TVs and the lower activity log were focusable; the window scrolled to reveal the lower controls. High contrast kept key controls focusable, but some panels and buttons retained branded colours beside system-themed controls. Full contrast and independent usability are not claimed.

## Using the current private installer

Existing private-preview testers open the newer installer and choose **Update I'm-accessibility**. If a TV stream is running, use **Stop TV stream** first and wait for laptop sound to return. The updater closes an idle app normally. There is no need to uninstall the previous version. Opening the same installer again offers **Open installed app**.

New users should not be directed through developer commands as an accessible product-installation flow. The source [setup guide](SETUP.md) is for developers until an accepted public installer is available.

## Remaining public-installer checks

1. Finish human accessibility review, including installer usability at 200% and the remaining high-contrast styling. The clean-profile NVDA discovery and 200% control-panel checks are recorded below.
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
