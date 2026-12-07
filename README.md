# MyCADToolBox · 我的工具箱

**简体中文** · [English](README.en.md)

MyCADToolBox 是 AutoCAD 的个人命令工具箱。你可以把常用的 AutoCAD 命令、已安装插件的命令和自己的 AutoLISP 命令放进同一组，按绘图习惯命名和排序。从组旁的「＋」选择一个 LSP 文件，即可一次添加其中的多条命令。

独立管理器负责整理命令，CAD 面板负责在当前图纸中执行。关闭 CAD 后仍可使用管理器。当前试用环境为 **Windows x64、AutoCAD 2020 和 .NET Framework 4.8**。

## 第一次试用

1. 将整个试用包解压到同一目录。用 AutoCAD 的 `NETLOAD` 选择 `MyCADToolBox.AutoCAD.dll`，然后输入 `MYCADTOOLBOX` 打开执行面板。插件和 LSP 遵循本机的 AutoCAD 可信加载设置。
2. 点「常用」组标题旁的 **＋**，选择 `TwoMarks.lsp`。文件中的 `MCTBMARKA` 和 `MCTBMARKB` 会排在同一个窗口。保留两个勾选，点一次 **加入「常用」**。返回图纸后，两个按钮会出现在原组。
3. 在临时图 A 先点 `MCTBMARKB`，选择 **加载并运行**。命令行显示 `MyCADToolBox B #1`，图上生成一个 `B-1` 文字。随后点 `MCTBMARKA`，同一张图可直接生成 `A-1`。样例在图纸原点附近生成文字，可用范围缩放查看。
4. 打开另一张临时图 B，首次点击仍会询问是否加载。CAD 正在取点时，工具箱会提示先完成当前操作。若首次加载后、命令发出前切图，回到 A 后可再次点击运行。

双击 `MyCADToolBox.Manager.exe` 可打开维护窗口。直接选择或拖入一个 LSP，默认仅登记到命令库。进入一个分组后导入，会直接加入该组。支持手填命令、按名称登记已安装的 CAD 命令、改按钮名与调序。已有同组按钮会保留原来的名称和位置。完成布局编辑后点「保存修改」。导入窗口的确认按钮会一次保存所选命令和当前待保存的布局。

## 设计思路参考

MyCADToolBox 在管理器设计上参考了信·CAD（7Xin）组织插件和命令的方式。7Xin 先选中一个插件，再查看它提供的命令。我们沿用了插件与命令的这层关系，把单个 LSP 文件作为入库单位。

在 MyCADToolBox 中，从绘图面板某个组的「＋」进入，目标组已经确定。管理器读出所选 LSP 的命令，用户一次勾选就能把它们加入原组。文件是加载单位，按钮是执行入口，所以同一文件在当前图纸加载一次后，各按钮仍可分别运行自己的命令。这些整理操作也可以在 CAD 关闭时完成。

7Xin 还把支持路径放在插件配置里。MyCADToolBox 的后续规划也把支持目录关联到来源 LSP，同一文件下的多个命令可以共用一份设置。[支持路径规划](https://github.com/FeiSiPub/MyCADToolBox/issues/2)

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

修改宿主分发时，可用两张临时图检查首次加载、实际执行次数和切图取消。[桌面宿主复验](https://github.com/FeiSiPub/MyCADToolBox/blob/main/checks/Drawings/README.md)

## 开发与许可

日常功能、修复和文档从 `main` 开短分支，完成后通过 PR 合回 `main`。小改动可由作者自审合并。代码改动在 PR 中记录相关验证，文档改动核对内容与链接。需要联合试用的较大改动可临时使用集成分支。每个 LSP 的支持路径、命令图标和旧个人方案导入在第二批跟踪。[第一批任务](https://github.com/FeiSiPub/MyCADToolBox/issues/1) · [第二批任务](https://github.com/FeiSiPub/MyCADToolBox/issues/2) · [V1 规划](https://github.com/FeiSiPub/MyCADToolBox/blob/main/docs/v1-plan.md)

原创代码和样例按 [MIT 许可证](LICENSE) 分发。
