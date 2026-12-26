# 微光 · Windows 鼠标指针

## 运行

双击已编译的「微光.exe」，首次启动使用 A 素白。所有主题、指针绘制代码与界面资源都内置于程序。正常启动会在当前会话中替换指针，预览模式不会写入设置或更改系统指针。详细操作见「使用说明.txt」。

## 1.6 版

- 主程序仍为单文件 WPF 应用，使用 .NET Framework 自带的 UIAutomationClient。无需安装浏览器扩展、服务或额外运行时。1.6 的回退目标固定为 v1.5.0 的官方 EXE。
- `WindowDesk` 和 `DeskNavigation` 负责自适应侧栏、分组页面、快捷键与搜索。场景、规则、快捷键共用嵌入式 `PreferencesEditor`。非预览页面、窗口最小化或收进托盘时停止预览计时。拖尾和光晕的静态样例通过真实绘制代码生成并缓存。
- `BrowserUpgrade` 只在启动正式版时识别固定的本地 BrowserPreview 子目录。若旧配置尚未迁移且体验版较新，就按场景 ID 合并中键参数。首次正式保存前保留 `settings.before-1.6.json`。主题不携带浏览器接管开关。
- `WebGate` 只在用户开启并选择前台浏览器时安装鼠标过滤器。独立线程检查窗口类型，后台通过 UI Automation 预判可滚动方向和非交互控件，不读取文本。回调只使用最近的判断结果并复核窗口、坐标与修饰键。未确认时放行原始输入。
- `WebMotion` 依据位移与经过时间生成滚动量。按下时固定目标窗口和坐标，`WebMarker` 分别绘制穿透鼠标的起点与方向箭头。退出、切换窗口或禁用时清除标记并恢复指针。普通桌面辅助标记可以独立启用。传统扩展仅保留为可选兼容功能。
- 真实浏览器测试使用临时配置和关闭扩展的 Chrome 与 Edge。测试端模拟中键和移动输入，核对网页滚动位置、横向和嵌套滚动、退出后恢复、链接和表单放行。生产构建不包含测试输入入口。

### 免扩展滚动的浏览器测试

在 Windows 的源代码目录中运行。测试需要本机的 Chrome、Edge、Node.js 和 `playwright-core`，不影响主程序的构建或运行。浏览器安装位置不同时，用环境变量 `WEIGUANG_CHROME` 与 `WEIGUANG_EDGE` 指定可执行文件。测试在独立桌面使用临时配置，不会移动当前桌面的鼠标。

```powershell
.\build.ps1 -Test WebIntegrationTest
& '.\bin\WebIntegrationTest.exe' --run (Get-Command node.exe).Source
```

结果保存在 `bin/browser-test.log`。在 150% 显示缩放下验证过嵌套容器坐标。测试以模拟位置和按键驱动真实浏览器窗口及网页，不能覆盖所有硬件或页面。

## 1.5 版

1.5.0 合并了 1.4.1 的修复。保留原有的枚举顺序、颜色和用户配置。新效果使用独立字段，旧配置加载时保持关闭。首次保存旧文件会额外保留 `settings.before-1.5.json`。自动更新偏好和开机启动位置与场景数据分开。

- `Mixing` 按角色计算外形、尺寸、动画与周期。画廊、设置、Windows 指针和导出使用同一套角色数据。系统减少动画或节能暂停动画时，静态输出优先。
- `MotionOptions`、`GestureScene` 与 `ClickRaster` 处理双击、长按、滚轮和每键光效。每个手势使用独立副本，触发时保留样式与颜色。光带按曲线距离采样，头部、中段与尾部可分别调粗细和亮度。
- `Activity` 和 `SmartOptions` 按当前窗口、显示器与供电情况调整运行时快照。输入淡化参考最近输入时刻、鼠标活动及插入点，不能判断所有输入法，未读取键入内容。动态降帧和空闲缓存释放可分别配置。
- `EditHistory` 保存本次运行内的设置变动，合并连续拖动。主题文件采用独立的外观数据。输入识别、全局热键、应用和显示器规则不写入主题或扩展。
- 1.5 版的 `Maintenance` 只接受固定大小和 SHA-256 均匹配的官方 1.4.0 程序回退，确认后另存当前配置。清理缓存会跳过当前下载、回退版本、非更新文件和重解析点。

### 中键滚动

系统角色的替换范围见 [SetSystemCursor](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setsystemcursor)。[Chromium 的自动滚动控制器](https://github.com/chromium/chromium/blob/main/third_party/blink/renderer/core/page/autoscroll_controller.cc)由浏览器处理。桌面模式仅绘制鼠标穿透标记，不注入应用、不拦截原生中键操作。智能识别根据光标变化推断，按住和点按模式可手动启用。

`PanArt` 同时提供 WPF 与 SVG 路径。`ScrollPackage` 将内嵌的 `assets/scroll`、外形数据、选定颜色和参数写成 ZIP。Manifest V3 内容脚本在普通 HTTP(S) 网页运行，找到最近可滚动元素后才处理空白区的中键操作，使用本地存储保存选项。加载方法与限制见 [使用说明](使用说明.txt)。

以下是可选浏览器集成测试。使用安装了 Node.js、`playwright-core` 和配套 Chromium 的测试环境，运行时只启动临时浏览器配置和本地 HTTP 服务。指定可执行文件时，请使用允许加载未打包扩展的测试浏览器。若仅需验证页面脚本，可加 `--fixture`，此模式不验证扩展加载。

```powershell
.\build.ps1 -Test PanTest
& '.\bin\PanTest.exe'
Expand-Archive -LiteralPath 'bin\scroll.zip' -DestinationPath 'bin\web' -Force
node tests/scroll.test.cjs
```

## 1.4 版

- 形状编号从 0 开始。素白、夜翼、露珠、弧光沿用原编号，纸鸢、墨锋、像素、新芽追加在末尾。旧场景继续使用原来的形状。所有主题共用 17 个 Windows 角色、点击热点和导出通道。绘制、设置页、托盘和快捷键使用同一份列表。
- 更新偏好及上次检查时间保存在 `updates.json`，与场景数据分离。正常启动后约 15 秒判断是否到期，此后每 3 分钟核对本地时间。检查周期可选 6、24 或 168 小时，失败后约 1 小时再试。关闭自动检查会停用计时器。离线预览和恢复进程不访问更新服务。
- 仅通过 HTTPS 查询 [本仓库最新正式版](https://api.github.com/repos/zihaoc689-maker/WeiguangCursor/releases/latest)。请求不使用账号和访问令牌。客户端下载时限定项目、稳定版标签、文件名及 GitHub 资源域名。下载先写到临时文件，检查实际长度、SHA-256、产品名和文件版本，通过后移入 `Updates\vX.Y.Z`。同一文件在下次检查时可以复用。
- 「重启并更新」要求再次确认。安装前会检查本地缓存，在原目录准备文件、复核，使用 File.Replace 保留旧版本，再与新进程握手。启动交接失败会尝试回滚。交接成功后旧文件移至 `Updates\Previous`，移动失败时留在 EXE 旁。整个流程沿用原路径和权限，原目录不可写时需手动更新。
- 目前未做 Authenticode 签名。SHA-256 与程序都来自同一个 GitHub 仓库，只用于验证文件是否一致。维护者须保护仓库和发布权限。

### 发布约定

1. 同步修改 `src/Program.cs` 的 AssemblyVersion 和 AssemblyFileVersion，以及 `app.manifest` 的版本为 `X.Y.Z.0`。按下方命令编译 `bin\微光.exe`，发布时复制为 `WeiguangCursor.exe`。
2. 使用 `vX.Y.Z` 标签。先在草稿中上传程序和附件。确认 EXE 的文件名准确，大小在 32 KiB 到 32 MiB 之间，且 [GitHub 附件元数据](https://docs.github.com/en/rest/releases/assets#get-a-release-asset) 的 digest 为与本地文件一致的 sha256 值。
3. 公开为最新正式版，在 [最新发布接口](https://docs.github.com/en/rest/releases/releases#get-the-latest-release) 核实标签与附件。运行下方联网测试验证下载。保留旧版标签和附件。

## 1.3 版

- `Look` 保留 1.2 的所有外观字段，`Options` 继续在 JSON 顶层保存手动场景。加载旧配置时生成六个内置场景。首次改写旧配置前保留 settings.before-1.3.json，日常 .bak 独立轮换。命令行预览不落盘，也不注册快捷键或应用指针。
- `Options.Runtime` 根据前台进程名取得独立配置快照。排除列表优先于规则，手动场景和应用临时场景分开。配置导出包含全部场景、应用规则和快捷键，开机启动偏好仍只使用当前用户 Run 项。
- `Trail` 用时间加权速度同时控制拖尾的距离、时间、宽度和亮度。三种轨迹共用颜色表和弧长位置。渐变可用两色或三色，流光可单独开关。慢速比例均为 100% 时与基础尺寸和时长一致。
- `ButtonInk` 为每键保留独立设置。关闭覆盖只让按键重新继承共用参数。新点击保存对应按键的配置，现有波纹沿用按下时的颜色、样式和时长。
- `PressMotion` 共用一条按压与松开曲线。桌面仅更新当前受管的系统角色，缩放以 CUR 热点为原点，像素在预乘色域内插值，复原时重新载入初始资源和原生动画。修改、暂停和恢复用同一把锁串行执行。阅读模式只对普通、文本与链接角色使用透明指针。
- `ModeFilter` 在单窗口内保留最后可信模式，切换窗口和大写锁定时直接更新。组合键使用消息窗口处理 WM_HOTKEY，录入时临时释放当前实例的注册，结束后重新注册。系统占用和重复绑定分别反馈。
- `FrameClock` 使用屏幕刷新率与用户上限中的较低值，节能模式使用 30 fps。空闲释放缓存只在没有常亮光晕、波纹和拖尾等活动画面时发生。
- 在「场景与偏好」点「试用动效」创建独立的示例场景。该操作只在用户选择时执行。主窗口的重置操作限于当前场景。

## 1.2 版点击光效与图标

点击光效提供涟漪、柔光、流弧、星芒、花绽、气泡六种样式。ClickStyle 保存样式索引，ClickPace 选择自然、舒缓、轻快三种节奏，ClickFade 表示渐隐时间占总时长的百分比。旧配置缺少这些项时分别采用 0、0、85。左、中、右键的圈数保持独立。

按下鼠标时保存光效设置快照。各圈在同一个总时长内依次扩散，速度和亮度在起止处连续变化。临近的同色点击共用覆盖缓冲，避免重复叠亮。大半径粗线条按固定比例采样后双线性插值，采样网格固定在桌面坐标，细线直接使用设备像素。设置页、演示和桌面使用同一套绘制代码。

应用图标由 Brand.cs 生成，包含 16、20、24、28、32、40、48、64、96、128、256 像素共 11 档。源文件 assets/Glow.ico 已包含在内。修改图形后，先编译 IconTest 并运行 .\bin\IconTest.exe --pack，再构建主程序。只需验证时，在 IconTest 后传入要检查的 EXE 路径。

## 1.1 版拖尾

光带和双线共用一条经过平滑处理的运动轨迹。程序记录 Windows 返回的加速后屏幕坐标，保留最新位置，按时间和长度裁切历史点。三次 Hermite 曲线连接采样点并按弯曲程度细分。光带按每个像素到曲线的距离计算边缘、亮度与辉光，每个像素取最强覆盖，避免重复叠亮。双线使用弧长窗口估计方向，星点保留等距排列。

新版从旧配置读取时将缺少的 TrailSmooth 设为 80。数值为 0 时保留原始折线转折，接头仍然使用连续的亮度和粗细。鼠标消息采样与光效刷新相互独立，屏幕刷新率高于 165 Hz 时选择其整数分频。启用节能模式时桌面动画以 30 Hz 为目标。没有活动光效时停止重绘，使用普通超时等待输入。实际帧率受机器负载和显示环境影响。

## 在 Windows 上构建

项目为 C# / WPF + Win32，面向 .NET Framework 4.8。构建脚本使用 Visual Studio 或 Build Tools 自带的 Roslyn 编译器，以及系统 .NET Framework 的桌面程序集，不需要 NuGet 还原。脚本会查找 C 盘 Visual Studio 的常规安装路径。若工具位于其他盘，可改写 build.ps1 内的 $compiler 搜索路径。

在此目录的 PowerShell 运行以下命令。

```powershell
.\build.ps1 -Destination 'bin\微光.exe'
& '.\bin\微光.exe' --preview
```

应用程序无需编译器运行。发布时只需保留 EXE。资源文件 assets/Glow.ico 与 assets/Theme.xaml 由编译脚本嵌入。图形依靠本地矢量路径和 WPF 绘制。

## 工程结构

| 文件 | 职责 |
| --- | --- |
| Program.cs、Tray.cs | 单实例、窗口与托盘、登录启动、显示器变化与会话恢复 |
| Options.cs、Preferences.cs | 外观与场景数据、设置兼容、原子保存、配置备份、登录启动 |
| PreferencesWindow.cs、RuleSettings.cs、KeySettings.cs | 场景管理、应用规则、快捷键录入、输入识别与性能设置 |
| Shortcuts.cs、ModeFilter.cs | 全局组合键生效与释放、输入状态确认和保留 |
| Feedback.cs | 按压时序、缩放采样、角色切换和原指针恢复 |
| TrailSettings.cs | 基础、自适应、渐变与流光设置和对比示意 |
| Native.cs | Win32 声明、输入模式、锁定状态与屏幕环境 |
| Art.cs、ThemeRoles.cs、Collections.cs、CursorCodec.cs | 八款外形的 17 种角色，静态 CUR 与动画 ANI 编码 |
| UpdatePanel.cs、Updater.cs | 更新设置、定时检查、通知、取消与重试 |
| ReleaseFeed.cs、UpdateInstaller.cs | GitHub 正式版解析、下载校验、原路径替换与进程交接 |
| CursorService.cs、CursorBackup.cs | 后台绘制、缓存、系统指针替换、恢复和独立恢复进程 |
| Effects.cs、Overlay.cs | 桌面与预览共用的光效场景、鼠标采样、点击穿透的透明窗口 |
| ClickMotion.cs、ClickRaster.cs、ClickScale.cs | 各圈时间曲线、十种光效、分块及大半径插值 |
| ClickSettings.cs、ClickPreview.cs | 样式选择、按键数量、放大静帧与点击重播 |
| Brand.cs | 应用图标与多尺寸 ICO 打包 |
| Trail.cs、TrailRaster.cs | 轨迹历史、曲线插值、非累积辉光、抗锯齿和双线 |
| FrameClock.cs | 根据显示器刷新率调度绘制、同时等待高精度计时器和原生消息 |
| WindowDesk.cs、SettingsPanel.cs、ColorPicker.cs、Ui.cs、Preview.cs | 设置、颜色选择、效果演示、配置与指针包导出 |

## 设计与边界

- 光效层仅处理鼠标位置与按键反馈。中英文识别使用前台线程的键盘布局和可用输入法状态，查询设有超时。程序只判断大写锁定及 Ctrl 定位所需的按键状态，不记录键入内容。
- 自动模式下，大写锁定色优先，中英文切换改变指针上的颜色。无法获取可靠状态时可选手动固定配色。第三方输入法、自绘光标或独占全屏应用可能有不同表现。
- 设置位于 %LOCALAPPDATA%\WeiguangCursor。用户打开开机自启动时写入当前用户 Run 项 WeiguangCursor，命令包含 --tray。关闭时移除此值。程序不修改 Windows 保存的指针方案。
- 恢复时先重新加载 Windows 的方案，再用内存中的原始指针修正高 DPI 下的静态指针差异。如果用户更换了系统方案，以新方案为准。独立的 --watch 进程只观察对应的应用实例，主程序结束时同步退出。两个进程都被强制终止后，可用 --restore 手动恢复。
- 电脑的屏幕缩放、Windows 版本、输入法、游戏或自绘指针都可能影响最终表现。默认遵循系统减少动画设置。

## 验证

每个测试都由同一份脚本编译。没有任何测试会在正常构建或应用启动时自动运行。

```powershell
.\build.ps1 -Test CoreTest
& '.\bin\CoreTest.exe'
```

| 测试入口 | 用途 |
| --- | --- |
| ModernTest | 旧版配置逐值比对、混搭导出、主题、历史、多屏、供电与手势。可传入旧配置的副本路径 |
| LayoutTest | 深色、浅色与两档窗口尺寸的 176 次离屏布局检查，加 `--check` 跳过导出图片 |
| BrowserUpgradeTest | 旧配置、较新体验版、过期或损坏副本、备份完整性以及重复启动 |
| WebMotionTest | 免扩展滚动的方向、速度、触发、边界及输入隔离 |
| WebUiTest | 免扩展总开关、浏览器开关、正文识别、速度和外形独立设置 |
| ModernUiTest | 以隔离配置离屏测试深浅主题、预览、设置页和交互，生成示例截图 |
| MotionTest | 七款拖尾、三段曲线、停止与转向、颜色过渡和精细模式 |
| PanTest | 八种中键标记、方向、应用光标切换、取消与导出扩展，生成 bin/scroll.zip |
| MaintenanceTest | 传入 1.5.0 官方 EXE 路径可离线测试版本校验、回退备份与缓存清理，也可用 `--github` 下载旧程序测试 |
| ExperienceBench | 测量固定轨迹的渲染开销，结果不代表系统的输入延迟 |
| CollectionTest | 八款外形、三种状态色、动画帧、11 档尺寸和 408 个原生文件。传入旧配置路径可在隔离目录检查保存前后一致性 |
| FeedTest | 发布数据解析、地址验证、文件校验、取消与异常清理。附加 `--github` 可实际下载并校验最新正式版 |
| UpdateTest | 定时、开关、缓存复用、失败和重试。附加 `--github` 可在独立目录模拟较低版本，等待计时器触发真实下载和再次检查，不安装 |
| RestartTest | 使用测试程序的独立副本验证中文路径、双进程交接、篡改拒绝和失败回滚 |
| UpgradeTest | 从旧配置读取、原始文件独立备份、切换与编辑场景、按键独立参数和渲染。可传入旧 JSON 路径，只在 bin 下的副本上保存 |
| FeedbackTest | 快按、长按、多键、连续按压、单独开关、Windows 原生资源及热点坐标 |
| DesktopTest | 在测试专用的模拟桌面上驱动真实资源线程和光效线程，按压、阅读隐藏、唤回、暂停、重新启用与失败恢复。由 build.ps1 单独定义 DESKTOP_TEST，生产构建不使用模拟入口 |
| AdaptiveTest | 速度阈值、时间与长度上限、渐变、流光循环、不同 DPI 及采样频率 |
| RuntimeTest | 配置分离、输入状态去抖、短暂注册测试用组合键并检查冲突、释放及 WM_HOTKEY 消息 |
| HubTest | 内嵌场景、规则、快捷键和效果页离屏验证，可选传入旧配置副本。测试结果只写入 bin 子目录 |
| AssetsTest | 按 8 档像素尺寸验证 Windows 原生光标、点击点和动画，生成测试用 ICO 与预览图 |
| CoreTest | 颜色优先级、状态判断、配置备份、导出 51 个资源、渲染边界和透明窗口 |
| TrailTest | 高频采样、尖端定位、亮度与尾端过渡、曲线与双线、缩放比例、超大画布和绘制耗时 |
| ClickTest | 十种光效的时序与像素覆盖、缩放、开关、旧配置导入、快速连点及耗时 |
| IconTest | 比较生成的 ICO 与源码附带的资源，传入 EXE 路径时检查 Windows 提取的每档图标 |
| ClockTest | 帧调度、模拟高频消息和节能模式的计时 |
| StartupTest | 在临时隔离的注册表分支中验证开机自启动开关 |
| UiTest | 离屏渲染不同窗口尺寸，验证选项、滑块、取色器、演示、托盘及保存 |
| Stress | 动画的内存与文件加载对照、连续资源生成和句柄释放 |
| LaunchTest | 在独立测试桌面运行指定 EXE 的 --preview，附加 --paused 可测试收至托盘 |
| LiveTest | 无参数只读取当前指针。显式传入 --temporary 时会短暂替换当前会话指针，适合在独立测试环境中验证 |

在运行会创建托盘实例的测试前，请先退出微光。LiveTest 的 --temporary --switch 测试八款和排队取消。--temporary bin\微光.exe 启动临时测试实例并正常退出，最后附加 --crash 可验证主进程异常退出的恢复路径。该测试只会结束由测试本身启动的 bin 目录下的实例。

## 微软接口资料

- [全局快捷键注册](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey)
- [鼠标指针当前状态](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getcursorinfo)
- [从资源载入指针](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-createiconfromresourceex)
- [按键状态](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getkeystate)
- [系统指针替换](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setsystemcursor)
- [指针重载与系统动画设置](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-systemparametersinfow)
- [输入法默认窗口](https://learn.microsoft.com/zh-cn/windows/win32/api/imm/nf-imm-immgetdefaultimewnd)
- [透明分层窗口与鼠标穿透](https://learn.microsoft.com/zh-cn/windows/win32/winmsg/window-features)
- [消息队列与等待](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-msgwaitformultipleobjectsex)
- [可等待计时器](https://learn.microsoft.com/en-us/windows/win32/api/synchapi/nf-synchapi-createwaitabletimerexw)
- [鼠标原始输入](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getrawinputdata)
- [显示模式与刷新率](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaysettingsw)
- [用户登录启动项](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys)
