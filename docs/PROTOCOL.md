# Technical notes: Hydra 10 lighting

What was observed on **one** Portronics Hydra 10. Other batches may differ.

> [!CAUTION]
> Do not send these commands to other keyboards. USB ID `258A:0049` is shared by several brands, and OpenRGB disabled support for it after similar commands [permanently broke some of them](https://gitlab.com/CalcProgrammer1/OpenRGB/-/work_items/5951).

## Finding the keyboard

| Connection | USB ID | Product name |
|---|---|---|
| USB cable | `258A:0049` | `Hydra 10` |
| 2.4 GHz receiver | `25A7:FA70` | `Hydra 10` |

Lighting was only tried over the cable, on interface `MI_01`, usage page `0xFF00`:

- **Command channel:** 6-byte feature report, ID `05`
- **Data channel:** 1032-byte feature report, ID `06`

## Reading

1. Send `05 83 B6 00 00 00` as a feature report on the command channel.
2. Get feature report `06` (1032 bytes) from the data channel.

## Writing

Send the 1032 bytes just read back to the data channel, with byte `01` changed from `83` to `03` and only the wanted values changed. Never build this packet from a template or from another keyboard's data.

## Settings layout

| Offset | Meaning |
|---|---|
| `00`-`03` | Header `06 83 B6 00` |
| `0E`-`11` | Marker `5A A5 03 03` |
| `14` | Per-key mode, going by OpenRGB's code. Always `00` here |
| `15` | Current effect, `00` (off) to `14` (20) |
| `26 + (n-1)*2` | Effect *n* colour: low 3 bits are slot 0-6, or 7 for multicolour |
| `27 + (n-1)*2` | Effect *n* level: high 4 bits speed 0-4, low 4 bits brightness 0-4 |

The app refuses to write if the header, marker, per-key mode, effect number or any level is outside these values.

## Colour table (read only)

Sending `05 88 B8 00 40 00` on the command channel and then reading report `06` returns the colours from offset `08`: 21 bytes per effect, as seven RGB values. All effects had the same seven:

`FF0000` red, `FFFF00` yellow, `00FF00` green, `00FFFF` cyan, `0000FF` blue, `FF00FF` magenta, `FFFFFF` white

The app does not send this command. Writing this table has never been tried.

## Not known

- Whether lighting commands work over the receiver or Bluetooth
- How to read the battery level over the cable or receiver
- How many times the settings memory can be rewritten
