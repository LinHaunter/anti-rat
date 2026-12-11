<p align="center"><img src="Assets/cat0.png" width="96"></p>
<h1 align="center">anti-rat</h1>
<p align="center">by Line · <a href="https://discord.gg/Q5NMsXMZA9">Discord</a></p>

A small Windows tool that looks for RAT builds on your PC, removes them and pulls their settings.

## Download

Grab `anti-rat.zip` from [Releases](../../releases/latest), unpack it and run `anti-rat.exe` as administrator. Keep the `Rules` folder next to it.

## What it does

- Scans running apps and every exe/scr on `C:`
- Watches for new files and shows a notification
- Delete: stops the process, removes its startup entries and tasks, then deletes the file
- Get Data: saves host, port, key and other settings to a txt file
- Add file: check a single file yourself

Looks for XWorm, AsyncRAT, DcRat, VenomRAT, Quasar, njRAT, Remcos, NanoCore, Warzone and AgentTesla. Settings can be decrypted for XWorm, AsyncRAT, DcRat and VenomRAT.

## Keep in mind

This is not an antivirus. Packed or modified builds can slip past it and a clean result doesn't mean a clean PC. It can also be wrong, so check the path before you delete. Keep Windows Defender on.

Some signatures come from [Elastic protections-artifacts](https://github.com/elastic/protections-artifacts) (Elastic License 2.0) and public malware write-ups.
