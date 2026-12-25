# Contributing

Bug reports, corrected effect names and code are welcome.

## Reporting

[Open an issue](../../issues/new/choose) and pick the form that fits. Check screenshots for private information, and never include passwords or your saved rules file.

## Changing code

1. Build with `build.ps1` and test with `test.ps1`. Add `-Keys` if you changed key rules; it simulates key presses, so do not type while it runs.
2. The compiler included with Windows supports C# 5 only: no `$"..."`, `?.` or `=>` members.
3. Keep pull requests small and say what you tested on a real keyboard, if anything.

## Rules for code that talks to the keyboard

A mistake here can permanently break someone's keyboard.

- Never remove or weaken the name check, the format checks or the read-back.
- Always start from the settings just read from that keyboard. Never write a template.
- Never write anything without the user choosing it.
- Tests must use the simulated keyboard, never write to a real one.
- A new command, field or keyboard model needs an issue first, with evidence from a real device. Another keyboard with the same USB ID is not evidence.

By contributing, you agree that your work is shared under the [MIT License](LICENSE).
