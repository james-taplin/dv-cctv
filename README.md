# DV CCTV 0.9.3

Placeable colour and black-and-white CCTV cameras for Derail Valley. Use the same gadget placement and empty-hand removal as the Rail-Rider rack. Each lens points straight out from the mounted face and sends a local channel to DVTV.

The colour camera has a cream enamel housing, petrol-blue sunshield and a colour bar label. The black-and-white camera has a black alloy barrel, ribbed focus grip and a bronze serial plate. Both use textured lens coatings, powder coat grain and printed identification plates.

## Requirements

- Windows, Derail Valley and Unity Mod Manager 0.27.3 or newer
- Custom Item Mod 0.2.0
- DVTV 0.9.8b. Install its 0.9.0b base first, then apply the 0.9.8b patch over it so the DVTV folder contains the patched DLL and the base package's `ffmpeg.exe`.

## Test in Derail Valley

1. Install `DVCCTV-0.9.3.zip` using Unity Mod Manager. In a loaded game, open UMM, expand **DV CCTV**, and click **Add full-size DVTV set**, **Add colour camera**, or **Add black-and-white camera**. Each click adds one item if there is room in your inventory.
2. Mount the camera on a valid locomotive surface with the lens facing the view you want. Use the same placement action as the Rail-Rider rack.
3. Switch on a full-size DVTV set, copy the channel URL, then hold **MENU** for three seconds or choose **CHANNELS → PASTE LINK**. The camera needs to be mounted before tuning. Allow about 15 seconds for the first picture in this prototype.
4. Check that the picture is upright, has the expected colour or greyscale, and updates as the locomotive moves. Check whether the delay is acceptable for the intended view, then remove the camera with an empty hand and verify that the feed stops. Remount it, retune the TV if necessary, and check the camera and channel after saving and reloading.

| Camera | Channel URL |
| --- | --- |
| Colour | `udp://127.0.0.1:49176` |
| Black & white | `udp://127.0.0.1:49177` |

One camera of each type can transmit at a time. A mounted camera renders and runs FFmpeg only while at least one enabled, powered DVTV set selects its channel. Two TVs tuned to the same camera share one capture. Switching away or turning the last set off stops the feed. Tuning back starts it again, so allow time for the first picture. If the feed does not open, check the DV CCTV and DVTV logs in Unity Mod Manager.

In **DV CCTV** options, set the resolution and frame rate for each camera, then select **Apply video settings**. Colour defaults to **854×640 at 18 fps** and black and white defaults to **1066×800 at 24 fps**. Heights range from 240 to 1080, with 15, 18, 24 or 30 fps at each height. DV CCTV uses an even frame width and marks every stream for 4:3 display. The settings are saved for future sessions. Applying them restarts the active feeds whose formats changed. Retune the TV after a change so DVTV can detect the new format.

The two CCTV channels work with DVTV's **Simulate signal** setting enabled and without an aerial. DVTV uses its existing **NOT NEEDED (FILE)** signal readout for these feeds. To verify, tune each camera without an aerial, then switch to a normal broadcast channel to check that it still uses simulated reception.

## Performance checks

With both cameras mounted, compare FPS with the TV off, on each CCTV channel and on a regular broadcast. Check the DVCCTV start and stop messages in Player.log. With two sets on different CCTV channels, both feeds should run. Check the picture after a rapid retune and after reloading a save. Confirm orientation, colours, delay and FPS in game.

Capture uses asynchronous GPU readback with up to two requests outstanding per camera. The start message reports the readback mode. Unsupported devices use synchronous capture. A readback failure logs a warning and switches that camera to synchronous capture. In-game performance and tuning await testing by James.

## Inventory thumbnails in 0.9.3

The DLL embeds transparent 256 × 256 renders of both 0.9.2 models from the standalone Unity 2019.4.40f1 preview project. Custom Item Mod uses the full-colour render for the standard slot and a faded greyscale version for the dropped slot. In-game verification by James is pending. Stow both cameras and check the blue sunshield and bronze lens ring are easy to distinguish. Drop and recover each camera to check the slot appearance.

## Shop display

Both shop previews face the aisle and sit centred on the shelf with 25 mm of clearance at the front edge. The separate preview transform keeps the mounting pivot on the back plate during gameplay. Check both cameras in a shop and after mounting in Derail Valley.

## Surface finish in 0.9.2

Both cameras use finer, lower-contrast grain with the same average tint. The paint colours, labels and lens coatings are unchanged. Check the flat panels under shop lighting in game.

## Camera pickup in 0.9.1

Loose cameras now have only the world-item pickup collider. The mounted gadget has its own separate prefab. Previously the empty hand could target an unlinked gadget inside the loose camera, play the removal sound and pass a null removal result to `GadgetHandNonVR.TryGrab`. This matches the reported red highlight and exceptions. The original log is unavailable, so the count attributable to CCTV and the wider slowdown remain unconfirmed.

James's in-game check is pending. Buy one of each camera, pick each up from the counter, stow it, then drop and pick it up again. Check for immediate pickup without a red removal highlight, repeated sounds or new `TryGrab` exceptions. Mount each camera and confirm empty-hand removal still works.

## Validation

The mod compiles against the installed game and Custom Item Mod assemblies. The 0.1.0 prototype decoded moving colour frames over loopback using DVTV's FFmpeg and 0.9.8b live input flags. Two receiver connections took about 14 seconds each to decode 16 frames. That measures tuning plus the test capture. The UMM buttons, live picture delay, mounting and save/reload await James's in-game check.

The 0.1.4 models were rendered from the game's model code in a standalone Unity 2019.4.40f1 scene. The colour model uses eight material groups and 2,842 triangles, and the black-and-white model uses seven groups and 5,226 triangles. Both fit the existing mounting bounds. Lighting and placement in Derail Valley await James's in-game check.

## Build

Run `dotnet build DVCCTV.csproj -c Release -t:PackageMod`. Set `-p:DVRoot="path to Derail Valley"` for a different game installation. The build references the game's managed assemblies, Custom Item Mod and DVTV 0.9.8b. The ZIP is written to `dist/DVCCTV-0.9.3.zip`.
