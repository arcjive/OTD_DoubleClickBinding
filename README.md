# Double Click binding for OpenTabletDriver (0.6.x)

Adds a **Double Click** binding type. Assign it to any pen button, tablet key, or the tip.

On macOS it posts a true native double-click (click-state 1 then 2, no wait between the clicks, at the
cursor's current position), so pen movement while pressing the button can't turn it into a drag.
On other platforms it sends down/up/down/up back-to-back through OTD's virtual mouse.

## Options

| Option | Default | Meaning |
|---|---|---|
| Button | Left | Left, Right or Middle |

## Build / install

Build with the included GitHub workflow (or `dotnet build -c Release`), then either drag the zip into
**Plugins > Plugin Manager** in OTD, or copy `DoubleClickBinding.dll` into
`~/Library/Application Support/OpenTabletDriver/Plugins/Double Click/` and restart OTD.
Replace the old version if you installed the earlier one.

## Use

Bindings tab > `...` next to a button > Type **Double Click** > Save & Apply.

## Troubleshooting

- Nothing happens on macOS: in `MacNative`, change `EventTap` from 0 to 1 (session tap) and rebuild.
- Check the OTD log for lines starting with "DoubleClickBinding".
