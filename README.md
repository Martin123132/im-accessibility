# I’m-accessibility

**Use your Windows PC from the TV, with a remote you already know.** See the desktop on a bigger screen, move the pointer with a compatible LG Magic Remote, and turn control off without ending the picture. AI help is optional.

[Get started](docs/SETUP.md) · [Check your TV](docs/TV_PLATFORM_SUPPORT.md) · [See what’s verified](docs/CURRENT_STATUS.md) · [Report a setup problem](https://github.com/Martin123132/im-accessibility/issues)

## Talk to your PC from the sofa

[![Play the illustrated demo: ChatGPT Voice on a phone connects through PC Bridge to Windows; the TV view is optional.](docs/assets/talk-to-your-pc-poster.png)](docs/assets/talk-to-your-pc.mp4)

[Open the 21-second demo (MP4)](docs/assets/talk-to-your-pc.mp4) · [Download MP4](https://github.com/Martin123132/im-accessibility/raw/refs/heads/main/docs/assets/talk-to-your-pc.mp4) · [Read the demo as text](docs/VOICE_DEMO.md)

This silent animation illustrates an optional way to work with ChatGPT Voice. It requires a compatible **PC Bridge already set up and authorised** on the Windows PC; this repository does not include or configure that bridge. A TV is optional. The animation is not a live recording or evidence of support for a particular bridge setup.

## Can I try it?

**Today: a public source preview, not a public installer.** The Windows app has been privately tested with desktop picture, TV-speaker sound and Magic Remote navigation on the **LG OLED55CX6LA**. Check [current status](docs/CURRENT_STATUS.md) for the exact builds and remaining installer checks. The [source setup guide](docs/SETUP.md) runs developer checks; it does not install a ready-to-use TV app.

**Finding a TV doesn’t mean it can stream.** Find TVs can detect advertised receivers from several brands, including Samsung, Sony, Roku and Google Cast. Only the LG model above has passed the owner’s playback test. Other models need validation; detected but unsupported receivers are not offered as working connections. [See the platform matrix.](docs/TV_PLATFORM_SUPPORT.md)

## What using it looks like

![Illustrated setup flow: a Windows PC sends the desktop over the home network to a television. Mouse control starts off and is enabled from the TV only if you choose.](docs/assets/tv-control-flow.svg)

1. On the Windows PC, choose the trusted local network that your TV uses. Select **Find TVs**, choose your own compatible TV, and save it.
2. Select **Start desktop on TV**. Approve the connection on the TV if prompted. TV-speaker sound is opt-in.
3. View your desktop without allowing mouse input, or explicitly enable pointer control from the TV. The permission expires unless you renew it.
4. Select **Stop TV stream** to end the session. If TV audio was enabled, the app tries to restore laptop sound.

The TV session does not require Codex. In a separate, optional demonstration, ChatGPT staged a draft in the owner’s Codex conversation and the owner reviewed and sent it with the TV remote. That is not automatic submission, and the separately installed PC Bridge is not bundled here.

## Work on the source

[![Safe source verification](https://github.com/Martin123132/im-accessibility/actions/workflows/verify.yml/badge.svg)](https://github.com/Martin123132/im-accessibility/actions/workflows/verify.yml)

On Windows with Git and Node.js 24:

~~~powershell
git clone https://github.com/Martin123132/im-accessibility.git
cd im-accessibility
npm.cmd ci --prefix tv-reliability-v0.5/cast --ignore-scripts
npm.cmd run doctor
npm.cmd run check:source
npm.cmd test
~~~

These checks don’t pair a TV, start a stream, grant PC control or submit a Codex message. See [test coverage](docs/TESTING.md), [the design](docs/ARCHITECTURE.md), and [the release checklist](docs/V1_RELEASE_PLAN.md). If you report a discovery problem, include your TV model, Windows version and what the app showed, but leave out IP addresses, pairing data and desktop screenshots containing personal information.

Licensed under the [PolyForm Noncommercial License 1.0.0](LICENSE) with its [Required Notice](NOTICE.md). Commercial use requires a separate written licence from TWO HANDS NETWORK LTD; contact **glyn@twohandsnetwork.co.uk**. Third-party components retain their own licence terms.
