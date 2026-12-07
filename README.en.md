# MyCADToolBox

[简体中文](README.md) · **English**

MyCADToolBox puts native AutoCAD commands, commands from installed plug-ins, and your own AutoLISP commands in the same palette. Group them by drawing task, give each button a useful name, and arrange the buttons in the order you use them. To add several commands from one LSP file, pick the file once and select the commands you want.

The standalone manager lets you organize commands even when AutoCAD is closed. The palette runs them in the active drawing. The current trial targets **AutoCAD 2020 on 64-bit Windows with .NET Framework 4.8**.

## Try it with a sample drawing

1. Extract the entire trial ZIP into one folder. In AutoCAD, run `NETLOAD`, select `MyCADToolBox.AutoCAD.dll`, then enter `MYCADTOOLBOX` to open the palette. The plug-in and LSP files follow your AutoCAD trusted-loading settings.
2. Click **＋** beside **常用** (Favorites) and choose the included `TwoMarks.lsp`. Leave both `MCTBMARKA` and `MCTBMARKB` selected and click **加入「常用」** (Add to Favorites). Both buttons appear in the group.
3. In a scratch drawing, click `MCTBMARKB` and choose **加载并运行** (Load and run). The command line prints `MyCADToolBox B #1` and the drawing gains a `B-1` text label. Click `MCTBMARKA` to add `A-1` without another load prompt. Use Zoom Extents to see the labels near the origin.
4. Open a second drawing. Its first use of the same file prompts for confirmation again. If you switch drawings while a run is pending, click again when you return to the original drawing. If AutoCAD is waiting for a point, finish the current operation before running a toolbox command.

## Organize commands outside AutoCAD

Open `MyCADToolBox.Manager.exe` and choose or drop an LSP file. From the command library, the default is to register commands for later use. Start from a group to add them directly to that group. You can also enter a command name manually, register a command supplied by an installed plug-in, rename buttons, and change their order. Importing again preserves existing buttons and their captions.

Click **保存修改** (Save changes) after editing the layout. Confirming an import saves both the selected commands and any pending layout edits.

## Design reference

The manager draws on how 7Xin (信·CAD) organizes commands by their source plug-in. MyCADToolBox applies that idea to individual LSP files. You start from the group where the buttons belong, select a file once, and choose several commands in one pass. Loading is per file and drawing, while each button runs its own command.

7Xin also associates support directories with plug-ins. A planned update will let commands from the same LSP share that file’s support directories. [Support-directory plan](https://github.com/FeiSiPub/MyCADToolBox/issues/2)

## Files and drawing behavior

- Import reads command declarations and stores a reference to the original file. If another source already uses a command name, the manager flags the conflict and lets you add the remaining commands.
- Settings live in `%LOCALAPPDATA%\MyCADToolBox\toolbox.json`. The manager writes them and the palette refreshes when AutoCAD is idle. Use one manager at a time and one AutoCAD process, which can have several drawings open.
- The first click ties the request to the selected command and drawing. After AutoCAD confirms the load, the command runs once when that drawing is idle. Closing a drawing clears its load state.

## Build locally

Install the .NET SDK and .NET Framework 4.8 Developer Pack. From the repository root, run:

```powershell
./scripts/Build.ps1
```

The script uses the local AutoCAD 2020 installation by default. Pass `-AutoCADDir` to use a compatible ObjectARX managed reference directory. The build produces `artifacts/AutoCAD2020` and `artifacts/MyCADToolBox-AutoCAD2020.zip`. AutoCAD supplies its runtime libraries.

To check importing two commands, saving, reopening, and importing again using temporary settings, run:

```powershell
powershell.exe -NoProfile -STA -File ./scripts/Check-Import.ps1
```

For changes to command execution, use two scratch drawings to check the first load, execution count, and cancellation on drawing switch. [Desktop verification guide (Chinese)](https://github.com/FeiSiPub/MyCADToolBox/blob/main/checks/Drawings/README.md)

## Development and license

Branch from `main` and submit a pull request back to `main`. Authors may review and merge small changes. Record relevant checks for code changes and verify content and links for documentation changes. Larger changes that need to be tried together can use a temporary integration branch.

The first milestone covers the standalone manager, palette, and LSP import. The second tracks per-file support directories, command icons, and importing layouts from the earlier toolbox. [First milestone](https://github.com/FeiSiPub/MyCADToolBox/issues/1) · [Second milestone](https://github.com/FeiSiPub/MyCADToolBox/issues/2) · [V1 plan (Chinese)](https://github.com/FeiSiPub/MyCADToolBox/blob/main/docs/v1-plan.md)

The original code and samples are distributed under the [MIT License](LICENSE).
