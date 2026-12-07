# 开发者复验 · AutoCAD 2020 双图纸

日常试用按项目首页操作即可。此检查用于修改加载回执或命令分发后，在真实桌面宿主重复验证原图、实际命令和切图取消。检查程序集单独构建，试用包只包含产品程序集。

1. 新建临时目录，放入两张空白图的副本 `A.dwg`、`B.dwg`，并复制项目自带的 `TwoMarks.lsp`。在同一 PowerShell 会话设置 `$env:MYCADTOOLBOX_CHECK_DIR` 为该目录，设置 `$env:MYCADTOOLBOX_CONFIG = Join-Path $env:MYCADTOOLBOX_CHECK_DIR 'toolbox.json'`。
2. 从此会话启动管理器，在「常用」组一次导入这个临时 LSP 的两条命令，保留 A、B 的识别顺序。再从此会话启动一个新的 AutoCAD 2020 进程并打开临时 A 图，B 图由检查命令打开。
3. 从项目根目录执行 `dotnet build checks/Drawings/MyCADToolBox.DrawingCheck.csproj -c Release`。在 CAD 中分别用 `NETLOAD` 加载试用包的插件与生成的检查 DLL，按本机可信加载设置处理，运行 `MYCADTOOLBOX`，再运行 `MCTBCHECKDRAWINGS`。
4. 等待命令行输出 `PASS` 或 `FAIL`。检查只在这两张临时图内生成样例文字。结束后可直接关闭并放弃修改。

检查从面板确认后的宿主入口发起请求，通过各自图纸的模型空间读取实际文字。文件选择器、首次确认框和取点手感由人工试用覆盖。
