# MyCADToolBox · 我的工具箱

在独立管理器里整理个人 LSP 和常用 CAD 命令，在 AutoCAD 图纸里点按钮执行。当前试用目标为 Windows x64、.NET Framework 4.8 和 AutoCAD 2020。管理器可在 CAD 关闭时使用。

## 第一次试用

1. 将整个试用包解压到同一目录。用 AutoCAD 的 `NETLOAD` 选择 `MyCADToolBox.AutoCAD.dll`，然后输入 `MYCADTOOLBOX` 打开执行面板。插件和 LSP 遵循本机的 AutoCAD 可信加载设置。
2. 点「常用」组标题旁的 **＋**，选择 `TwoMarks.lsp`。文件中的 `MCTBMARKA` 和 `MCTBMARKB` 会排在同一个窗口。保留两个勾选，点一次 **加入「常用」**。返回图纸后，两个按钮会出现在原组。
3. 在临时图 A 先点 `MCTBMARKB`，选择 **加载并运行**。命令行显示 `MyCADToolBox B #1`，图上生成一个 `B-1` 文字。随后点 `MCTBMARKA`，同一张图可直接生成 `A-1`。样例在图纸原点附近生成文字，可用范围缩放查看。
4. 打开另一张临时图 B，首次点击仍会询问是否加载。CAD 正在取点时，工具箱会提示先完成当前操作。若首次加载后、命令发出前切图，回到 A 后可再次点击运行。

双击 `MyCADToolBox.Manager.exe` 可打开维护窗口。直接选择或拖入一个 LSP，默认仅登记到命令库。进入一个分组后导入，会直接加入该组。支持手填命令、按名称登记已安装的 CAD 命令、改按钮名与调序。已有同组按钮会保留原来的名称和位置。完成布局编辑后点「保存修改」。导入窗口的确认按钮会一次保存所选命令和当前待保存的布局。

## 文件和运行方式

- 入库只读取命令声明，保留对原文件的引用。管理器显示同名的其他来源，可继续选择无冲突的命令。
- 配置位于 `%LOCALAPPDATA%\MyCADToolBox\toolbox.json`。管理器负责写入，CAD 面板空闲时读取。每次维护只使用一个管理器，日常按一个 AutoCAD 进程、多张图纸使用。
- 文件的加载回执按图纸和文件路径保存。首次加载绑定到点击时的图纸和命令，收到成功回执后才会排队执行。关闭图纸会清除该图的加载状态。

## 本机构建

安装 .NET SDK 与 .NET Framework 4.8 开发包，用 PowerShell 在仓库根目录执行下面的构建命令。

```powershell
./scripts/Build.ps1
```

脚本默认引用本机安装的 AutoCAD 2020。也可用 `-AutoCADDir` 指向兼容的 ObjectARX 托管引用目录。输出目录为 `artifacts/AutoCAD2020`，可分发文件为 `artifacts/MyCADToolBox-AutoCAD2020.zip`。Autodesk 运行库由用户本机的 AutoCAD 提供。

以下检查在临时配置上实例化管理窗口，验证一次选择两条命令、写入、重开和重复导入。

```powershell
powershell.exe -NoProfile -STA -File ./scripts/Check-Import.ps1
```

修改宿主分发时，可用两张临时图检查首次加载、实际执行次数和切图取消。[桌面宿主复验](https://github.com/FsLightning/MyCADToolBox/blob/integration/v1/checks/Drawings/README.md)

## 开发与许可

独立实现的 PR 以 `integration/v1` 为目标。每个 LSP 的支持路径、命令图标和旧个人方案导入在第二批跟踪。[第一批任务](https://github.com/FsLightning/MyCADToolBox/issues/1) · [第二批任务](https://github.com/FsLightning/MyCADToolBox/issues/2) · [V1 规划](https://github.com/FsLightning/MyCADToolBox/blob/integration/v1/docs/v1-plan.md)

原创代码和样例按 [MIT 许可证](LICENSE) 分发。
