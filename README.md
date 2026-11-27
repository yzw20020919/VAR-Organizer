# VAR Organizer · VAR 包整理工具

一款离线 Windows 工具，用于按内容分类 Virt-A-Mate 的 VAR 包，以及规范文件名。  
An offline Windows utility for sorting Virt-A-Mate VAR packages by content and normalizing their filenames.

## 中文

### 来源与原版工具箱现状

VAR Organizer 的两个功能来自对 **VamToolsV1.8.8.exe（Vam工具箱）** 中「分类 Var 包」和「Var 文件名规范器」的研究。我们参考了原程序的界面文字、命名提示、包内路径及分类目录，以 C# 独立实现离线版本。混合内容包的分类结果可能与原版不同。日常整理请运行 [dist/VAR-Organizer.exe](dist/VAR-Organizer.exe)。

在本项目的测试环境中，原工具箱启动后提示「网络连接错误，部分功能不可用」，部分工具栏按钮无法点击。据使用者反馈，原服务器已停机。测试时将客户端指向本机后，监听器收到了连接，但未完成原服务协议握手。独立工具直接读取本地 VAR 文件，因此分类和规范文件名可以离线使用。原工具箱的登录、更新、远程下载及其他工具栏功能尚未在本项目中恢复。

仓库根目录的 [VamToolsV1.8.8.exe](VamToolsV1.8.8.exe) 是用于比对的原版 Windows x86 二进制，保留其原始网络地址。其 SHA-256 为 `8704d9e2683fe638914c46c2dc31550cc7127a176d108370d454009aa378d3cd`。原程序版权归其权利人所有；本仓库的独立实现与原程序分别标识。

### 使用

1. 解压发布包，双击 `dist/VAR-Organizer.exe`。右上角可切换 **简体中文 / English**。首次显示的语言取决于 Windows 的界面语言。
2. 点击 **选择目录**，选择需要整理的包目录，例如游戏目录下的 `AddonPackages`。如果 EXE 旁边已有同名目录，工具会自动填入。扫描会递归检查子目录。
3. 点击 **预览分类** 或 **预览文件名规范化**。检查表格中的原路径、目标路径及处理记录。切换语言时会保留当前预览。
4. 点击 **执行变更** 并确认，才会移动或改名。要保留操作前后的记录，请在预览后和执行后各导出一次。

### 整理规则

- **分类**读取包内文件路径和类型，例如场景、服装、毛发、插件、姿势和变形。分类目录使用固定中文名称，两种界面语言共用同一套目录。无法识别的包保留原位。
- **规范文件名**采用 `作者.包名.版本.var`。已有标准名称的包会跳过。其他包优先使用根目录 `meta.json` 的作者和包名；缺失时尝试从文件名提取。无法确定数字版本时，预览会标出建议版本 **1**。这只是建议值，不能据此判断包的真实发布版本。
- 同名冲突、Clone 副本和无法读取的包会显示原因。执行前再次检查文件大小和修改时间。分类和改名不修改包内数据。

### 导出 CSV

点击 **导出记录…**，在保存窗口的 **保存类型** 中选择 **中英双语 CSV**、**中文 CSV** 或 **English CSV**。默认的双语表将中文和英文结果分成两列，路径只记录一次。每行包含操作、阶段、源路径、目标路径和处理结果。支持预览记录及执行记录，包括跳过和失败的项目。

使用 Excel 可直接打开 UTF-8 BOM 编码的 CSV。重新扫描会替换窗口中的上一批记录。CSV 包含本机完整路径，公开分享前请检查用户名和目录名。系统返回的错误详情可能使用 Windows 自身的语言。

### 运行与编译

面向配有 **.NET Framework 4.8 或 4.8.1** 的 Windows 10/11 桌面。发布程序为 **AnyCPU**，可复制到其他符合条件的电脑，无需安装 Python、VamTools 或访问服务器。项目源码放在 `src/`。在 Windows 上运行仓库根目录的 `build.cmd`，使用系统中的 .NET Framework C# 编译器生成 `dist/VAR-Organizer.exe`。

已在一台 Windows 11 x64 电脑上，以 32 位和 64 位进程分别测试同一发布程序集的分类、改名、语言切换和 CSV 导出。Windows 10 和独立的 32 位 Windows 安装尚未实机验证。本发布包仅提供 Windows 桌面程序。[微软系统要求](https://learn.microsoft.com/zh-cn/dotnet/framework/get-started/system-requirements)

### 开源协议

VAR Organizer 的原创源码、构建脚本、文档和本项目编译的 `dist/VAR-Organizer.exe` 采用 [MIT 许可证](LICENSE)。复制或分发全部或实质性部分时，请保留版权声明和许可声明。

根目录的 `VamToolsV1.8.8.exe` 是第三方程序，排除在本项目的 MIT 授权范围之外。其使用及再分发须遵循原权利人的授权。

## English

### Origin and status of the original toolbox

VAR Organizer draws on two features of **VamToolsV1.8.8.exe (Vam Toolbox)**: VAR package classification and filename normalization. The original program's interface text, naming prompts, archive paths and category folder names informed this independent C# implementation. Mixed-content packages may be classified differently. For everyday package management, run [dist/VAR-Organizer.exe](dist/VAR-Organizer.exe).

In the environment tested for this project, the original toolbox reported a network connection error at startup and some toolbar buttons could not be used. The user reported that the original server had shut down. After redirecting a test copy to localhost, a listener received a connection, but the original protocol handshake did not complete. VAR Organizer reads packages directly from disk and runs both operations offline. Restoring the original toolbox's sign-in, updates, remote downloads and other toolbar functions remains outside this implementation.

The repository root includes the [original VamToolsV1.8.8.exe](VamToolsV1.8.8.exe) as a reference binary. This Windows x86 copy retains its original network addresses. Its SHA-256 is `8704d9e2683fe638914c46c2dc31550cc7127a176d108370d454009aa378d3cd`. Rights in the original program belong to its respective rights holders.

### Quick start

1. Extract the release archive and open `dist/VAR-Organizer.exe`. Choose **English** or **简体中文** in the upper-right corner. The initial language follows the Windows UI language.
2. Click **Browse…** and select a package folder, such as your game's `AddonPackages`. If an `AddonPackages` folder exists beside the executable, the app fills it in automatically. Scanning includes subdirectories.
3. Choose **Preview classification** or **Preview renaming**. Review the source, destination and result for each file. Switching languages preserves the current preview.
4. Choose **Apply changes** and confirm to perform the moves or renames. Export once before applying and again afterwards to keep both records.

### Package handling

- **Classification** uses paths and file types inside each archive to identify scenes, clothing, hair, plugins, poses, morphs and other categories. Both interface languages use the same Chinese folder names on disk. Unrecognized packages stay in place.
- **Filename normalization** uses `Creator.Package.Version.var`. Existing standard names are skipped. For other names, the app reads the creator and package name from the root `meta.json`, with filename-based fallbacks. When no numeric version can be established, the preview proposes **1**. Review that proposal before applying it.
- Conflicting destinations, Clone copies and unreadable archives appear in the results. File size and modification time are checked again before applying. Moves and renames preserve archive contents.

### CSV export

Choose **Export records…** and select **Bilingual CSV**, **中文 CSV** or **English CSV** under **Save as type**. Bilingual is the default and places Chinese and English results in separate columns. Each record includes the operation, stage, source, destination and result. You can export the preview or the outcome after applying, including skipped and failed items.

CSV files use UTF-8 with a BOM for Excel. A new scan replaces the previous batch in the window. Exports contain full local paths, so review usernames and folder names before sharing a report publicly. Windows-generated error details may appear in the operating system's language.

### Requirements and build

Intended for Windows 10/11 desktops with **.NET Framework 4.8 or 4.8.1**. Copy the **AnyCPU** executable to another compatible PC to use it. Processing runs locally and requires no Python installation, VamTools installation or network service. Source files are under `src/`. Run `build.cmd` from the repository on Windows to compile `dist/VAR-Organizer.exe` with the .NET Framework C# compiler.

The same release assembly was tested in 32-bit and 64-bit processes on one Windows 11 x64 PC, covering classification, renaming, language switching and CSV export. Windows 10 and a separate 32-bit Windows installation have not been independently tested. This package ships a Windows desktop executable. [Microsoft system requirements](https://learn.microsoft.com/en-us/dotnet/framework/get-started/system-requirements)

### License

The [MIT License](LICENSE) covers VAR Organizer's original source code, build script, documentation, and compiled `dist/VAR-Organizer.exe`. Include the copyright and permission notices when copying or distributing all or substantial portions of the software.

The third-party `VamToolsV1.8.8.exe` in the repository root is excluded from this MIT grant. Its use and redistribution are subject to the original rights holder's terms.
