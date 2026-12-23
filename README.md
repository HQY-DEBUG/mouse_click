# 钰宇鼠标连点器

Windows 中文鼠标连点软件，使用 C# / .NET 10 / Windows Forms。支持 Windows 10/11 x64，发行包自带 .NET 运行时，无需另外安装 .NET。

## 下载

当前版本为 **v1.5.2**。[GitHub Release](https://github.com/HQY-DEBUG/mouse_click/releases/tag/v1.5.2)

| 发行文件 | 用途 |
| --- | --- |
| [YuyuMouseClick-v1.5.2-win-x64-setup.exe](https://github.com/HQY-DEBUG/mouse_click/releases/download/v1.5.2/YuyuMouseClick-v1.5.2-win-x64-setup.exe) | 安装版，提供开始菜单入口、可选桌面快捷方式及 Windows 卸载入口 |
| [YuyuMouseClick-v1.5.2-win-x64-portable.zip](https://github.com/HQY-DEBUG/mouse_click/releases/download/v1.5.2/YuyuMouseClick-v1.5.2-win-x64-portable.zip) | 便携版，解压到可写目录后直接运行 |
| [SHA256SUMS.txt](https://github.com/HQY-DEBUG/mouse_click/releases/download/v1.5.2/SHA256SUMS.txt) | 下载文件的 SHA-256 校验值 |
| [release-manifest.json](https://github.com/HQY-DEBUG/mouse_click/releases/download/v1.5.2/release-manifest.json) | 版本、源码提交及发行产物信息 |

发行包尚未数字签名。Windows 可能显示未知发布者或 SmartScreen 提示，请核对下载来源及校验值。[v1.5.2 发布说明](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/docs/releases/v1.5.2.md) · [版本记录](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/CHANGELOG.md)

主界面采用石墨深色与蓝紫高亮。左侧设置点击参数，右侧编辑坐标或查看屏幕示意图，底部显示本次运行结果。数值框右侧的上下箭头可逐步调节时间、轮数和坐标。

![v1.5.0 深色主窗口中选中两个坐标](https://raw.githubusercontent.com/HQY-DEBUG/mouse_click/v1.5.0/docs/releases/images/workspace-v1.5.0.png)

若要在本机使用照片背景，可将 JPEG 文件放到 `%LOCALAPPDATA%\HQY.MouseClick\background.jpg`，重新打开程序后生效。同一 Windows 用户的安装版和便携版共用该背景文件。

## 功能

- 左键、右键、中键；单击、双击。
- 鼠标按下后保持 50 ms 再抬起，提高需要持续按住的目标程序兼容性；停止时释放已按下按钮。
- 设置点击间隔、启动延时、指定轮数或持续运行。
- 跟随鼠标、固定坐标、多坐标顺序循环。
- 在屏幕上点击选取坐标，添加任意数量的位置，调整顺序或移除。
- 全局快捷键启停、紧急停止、运行计数、自动保存设置。
- 开始连点时自动收起主窗口。托盘中的绿色播放图标表示连点中，蓝紫指针表示已停止。手动停止、紧急停止或完成指定轮数后，主窗口自动弹出。
- 关闭窗口时选择最小化到托盘或退出，可记住选择并随时在设置中修改。
- 托盘菜单支持恢复窗口、开始或停止连点、打开设置及退出程序。
- 提供 Windows x64 安装版和便携版。

多位置模式按列表顺序点击，完成整个列表计为一轮；双击计为一次动作。

## 使用

安装版运行 `YuyuMouseClick-v1.5.2-win-x64-setup.exe`，按中文向导完成安装，再从开始菜单启动。默认仅安装到当前用户的 `%LOCALAPPDATA%\Programs\YuyuMouseClick`。

两个版本的主程序启动时都默认请求管理员权限。若 Windows 显示用户账户控制提示，确认后即可启动。

便携版先完整解压 ZIP，再双击其中的 `钰宇鼠标连点器.exe`；请保留同目录的 `portable.flag`，不要直接从 ZIP 预览中启动。

1. 设置按键、单击/双击、点击间隔和启动延时，时间单位均为秒（s），支持三位小数，例如 0.5、1.25、0.001。
2. 选择点击位置模式。“固定一个位置”可在 X、Y 旁点击“选点”，再点击屏幕上的目标。“多个位置顺序循环”可在列表上方输入 X、Y 后点击“添加坐标”，或点击“屏幕点选”依次左键选取多个位置，用右键或 Esc 结束点选。两种模式都支持 F7 取点。
3. 多位置列表按从上到下的顺序执行。按住 Ctrl 点击可多选不相邻的行，按住 Shift 点击可选中一段连续的行，再点击“上移”“下移”或“移除”。移除后会选中从首个被移除位置往后的第一条剩余坐标，若已删到末尾则选中上一条。
4. 设置重复轮数；`0` 为持续运行。点击“开始连点”或按当前全局快捷键（默认 F6，可选 F8/F9/F10）启动；启动成功后主窗口自动最小化到托盘。托盘菜单启动采用相同行为。
5. 再按启停键、按 Ctrl+F8 或点击“停止”结束。停止后主窗口会自动显示，方便查看动作数和轮数。点击主窗口 × 时，默认询问“最小化到托盘”或“退出”；也可取消关闭。最小化到托盘后继续运行，退出会先停止连点。

例如列表为 `(1,1)`、`(2,3)`、`(3,4)`，轮数为 `2`，实际顺序为 `1→2→3→1→2→3`，共 6 次动作、2 轮。请用屏幕点选取得实际目标坐标。

| 操作 | 快捷键 |
| --- | --- |
| 开始 / 停止 | 默认 F6，可选择 F8、F9 或 F10 |
| 屏幕取点 | F7 |
| 紧急停止 | 固定 Ctrl+F8；被占用时禁止启动，不会自动更换快捷键 |
| 完成多点选择 | 鼠标右键 / Esc |

快捷键冲突会显示原因；Ctrl+F8 不可用时禁止启动，释放后重新选择开始/停止快捷键以重试注册。点击间隔范围 0.001～86400 s，启动延时范围 0～3600 s；超过三位小数按三位四舍五入，步进按钮每次调整 0.1 s。实际节奏受 Windows 调度影响，不承诺毫秒级实时精度。旧配置保持实际时长不变，例如原 5000 毫秒显示为 5.000 s。

单击按住 50 ms；双击由两次 50 ms 按住组成，中间释放 20 ms。**点击间隔仍是在一次动作完成后等待的时长**，不是相邻动作起点之间的总时间。例如设置 3 s，连续单击的起点间隔约为 3.05 s，双击约为 3.12 s，另有系统调度开销。停止可取消按住或等待，已按下的按钮会抬起，不补发额外单击。

启停键和 Ctrl+F8 增加按键状态检测，并与原生热键消息去重；仍须成功注册相应快捷键，不绕过占用冲突。F7 取点继续使用原生热键。

固定坐标和多点循环中，如果已点击过的坐标遇到前台或目标窗口拒绝权限查询（Windows 错误 5），连点器会显示“等待原窗口恢复”，每半秒重新检查。等待期间不点击、不计数，不设超时。原窗口和进程匹配并通过权限检查后继续，不补点。窗口已重建时，请按启停键或 Ctrl+F8 停止，重新确认坐标后启动。首次访问坐标、跟随鼠标、双击第二下遇阻或明确权限级别不符时仍会停止。

启动失败时，程序会保留或恢复主窗口并显示具体原因；例如停止热键不可用、坐标不在当前屏幕内或设置无法保存。已经进入托盘时，也可按当前全局启停快捷键启动、停止或重新开始连点，无需先恢复窗口。

关闭提示可勾选“记住我的选择（可在设置中修改）”。主窗口或托盘菜单中的“设置”提供“每次询问”“最小化到系统托盘”“直接退出”三个选项；已有配置升级后默认每次询问。最小化到托盘后，双击图标或选择菜单“显示主窗口”即可恢复；也可通过菜单开始或停止连点、打开设置、退出程序。全局启停和 **Ctrl+F8 紧急停止仍然有效**，托盘菜单“退出”会停止连点并真正结束程序。

安装版设置保存在 `%LOCALAPPDATA%\HQY.MouseClick\settings.json`，卸载保留此配置。便携版通过 EXE 同目录的 `portable.flag` 启用，设置保存在同目录下的 `data\settings.json`；移动便携版时请连同 `data` 目录一起移动。两种模式使用各自的配置，不会自动迁移或共享，也不会覆盖鼠大侠或其他连点器配置。损坏配置读取时会提示；再次保存前自动保留 `.invalid-*.bak` 备份。

## 构建与验证

环境：Windows 10/11 x64，.NET 10 SDK（`global.json` 固定基线 10.0.204，允许同主版本更新功能带）。完整发行打包还需要 Inno Setup 6.7.4。版本统一由根目录 `version.props` 中的 `Version` 管理。

```powershell
# 编译、核心测试、点选回归和输入边界测试；不产生桌面点击
powershell -ExecutionPolicy Bypass -File scripts/verify.ps1

# 在专用窗口验证真实点击和 F6/Ctrl+F8；请暂时不要操作鼠标键盘或切换窗口
powershell -ExecutionPolicy Bypass -File scripts/verify.ps1 -Desktop

# 真实窗体和 Ctrl+F8 验证托盘生命周期；使用计数替身，不产生鼠标点击
dotnet run --project tests/MouseClick.WindowsTests -c Release -- --tray-desktop

# 生成自包含单文件 EXE，输出 artifacts/windows-x64
powershell -ExecutionPolicy Bypass -File scripts/publish.ps1

# 生成正式安装版、便携 ZIP、校验文件及源码版本清单
powershell -ExecutionPolicy Bypass -File scripts/release.ps1 -IsccPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

源码分为 `src/MouseClick.Core` 与 `src/MouseClick.App`，行为测试位于 `tests`，Windows 安装脚本位于 `packaging/windows`，产物统一放在被 Git 忽略的 `artifacts`。正式发行输出到 `artifacts/releases/v1.5.2/`。同版本输出目录已存在时，可用 `-OutputRoot` 指定其他输出根目录。发行成品可从上方 Release 入口下载。[发行维护指南](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/docs/releasing.md)

v1.4.0 记录了托盘状态、停止后弹出主窗口、F8 启停和管理员启动方式，v1.3.2 记录了四窗口点击和输入兼容性的测试结果。[v1.4.0 验证记录](https://github.com/HQY-DEBUG/mouse_click/blob/main/docs/releases/validation-v1.4.0.md) · [v1.3.2 验证记录](https://github.com/HQY-DEBUG/mouse_click/blob/main/docs/releases/validation-v1.3.2.md)

托盘驻留期间，连点器会在真实桌面上点击指定位置。请保持目标窗口可见。

## 开发记录

程序图标使用选定的蓝紫双色指针：[SVG Repo 原图（CC0）](https://www.svgrepo.com/svg/184232/clicker-mouse-clicker)。原始 SVG、许可和转换记录保存在 [assets/icons](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/assets/icons/SOURCE.md)。

按小阶段验证、commit 并 push。详见 [设计](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/docs/superpowers/specs/2026-11-15-mouse-click-design.md)、[实现计划](https://github.com/HQY-DEBUG/mouse_click/blob/v1.5.2/docs/superpowers/plans/2026-11-15-mouse-click.md) 和 Git 提交历史。
