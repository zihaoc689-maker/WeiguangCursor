<p align="center"><img src="docs/media/brand.png" width="76" alt="微光图标"></p>

<h1 align="center">微光 · WeiguangCursor</h1>

<p align="center">一眼看清输入状态。中文红、英文蓝、大写锁定绿，三种颜色都由你定。</p>

<p align="center">
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor.exe"><b>下载 Windows 程序</b></a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor-1.5.0-portable.zip">便携包与中文说明</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor-1.5.0-cursors.zip">独立指针包</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor-1.5.0.mp4">36 秒宣传片</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.5.0">1.5.0 发布说明</a>
</p>

<p align="center"><img src="docs/media/cursors.gif" width="1060" alt="八款指针的箭头、忙碌动画、文本、链接、帮助、移动与缩放，依次显示三种输入状态配色"></p>

## 微光 1.5.0

把日常使用的素白箭头、墨锋忙碌动画和夜翼文本指针放在同一套方案里。每种状态都能单独调大小，动画状态还可设周期。打开 **外观 → 状态混搭**，在左下角选状态，再从顶部八张卡片里挑选外形。

[八款外形与 136 个状态](docs/media/all.png) · [下载 408 个 CUR / ANI 文件](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor-1.5.0-cursors.zip) · [更新记录](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.5.0)

![素白指针、三种输入配色与外观设置](docs/media/window.png)

## 按下滚轮，查看滚动方向

![八款中键自动滚动标记，在静止、向上和向下之间切换](docs/media/scroll.gif)

**桌面标记**　在 **外观 → 中键滚动** 点「播放演示」即可试用。打开「桌面中键标记」后，微光会在支持自动滚动的应用中标出起点和方向。可设颜色、大小、亮度、静止区、横向识别和呼吸周期。智能识别不生效时，可选按住或点按。再次点击、按 Esc 或转动滚轮即可退出标记。

[Windows 的系统指针列表](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setsystemcursor)没有统一的自动滚动角色。[Chromium 在浏览器内处理滚动状态](https://github.com/chromium/chromium/blob/main/third_party/blink/renderer/core/page/autoscroll_controller.cc)。桌面标记是鼠标可穿透的辅助图层，应用自己的图标可能仍然可见，实际滚动由应用控制。

**Chrome / Edge 网页扩展**　在普通可滚动网页中替换完整标记，并控制滚动速度。扩展独立运行，使用时建议关闭桌面标记。

1. 在中键设置里点「导出扩展」带出预览参数，或[下载默认扩展 ZIP](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/WeiguangCursor-1.5.0-scroll.zip)。解压到固定文件夹。
2. 打开 `chrome://extensions` 或 `edge://extensions`，按需开启开发者模式，选择「加载已解压的扩展程序」，选中包含 `manifest.json` 的文件夹。
3. 刷新普通网页，在空白处按中键后上下移动。离中心越远，滚动越快。用扩展弹窗调整样式和速度。链接、表单等保留原操作。内置 PDF、浏览器设置和受限制页面不适用。

扩展仅在本地保存选项，不联网，不读取输入法，也不自动同步桌面参数。中键单击波纹、转动滚轮的光效和按下滚轮后的标记有各自的开关。

<details>
<summary>查看中键设置、外形混搭和浅色界面</summary>

![中键标记与导出扩展入口](docs/media/pan.png)
![选择忙碌指针的外形、大小和周期](docs/media/mix.png)
![浅色主题下的微光设置](docs/media/light.png)

</details>

## 光效与设置

![三色拖尾、左键涟漪、中键花绽与右键流弧](docs/media/effects.gif)

| 入口 | 可调整的内容 |
| --- | --- |
| 外观 | 八套外形、三色自动切换、自定义未识别颜色、五套主题和独立场景导入导出 |
| 拖尾 | 光带、双线、星点、极光、彗星、水墨、萤火。调整三段粗细和亮度，按需开启停止时收尾、转向减弱、拖动减淡与颜色过渡 |
| 点击 | 十款样式，新增水镜、星环、引力、脉冲。左中右键、双击、长按、滚轮分别调色、调速或关闭 |
| 光晕 | 常亮或渐隐，双击 Ctrl 定位，演示时单独启用聚光、十字引导与点击强调 |
| 通用 | 开机自启动、快捷键、应用规则与排除、多屏设置、输入淡化、全屏还原、帧率和电池策略 |
| 界面 | 简洁或高级、深色或浅色、可选托盘快捷面板。Ctrl + F 搜索，Ctrl + Z / Y 撤销或重做，右击滑杆还原单项 |
| 更新 | 自动检查、下载、提醒分别开关。查看新版说明、清理缓存或回退到 1.4.0 |

1.5.0 同时包含原计划在 1.4.1 交付的改进，涉及高速拖尾绘制、精细模式切换、输入状态响应和预览刷新。新手势和桌面中键标记默认关闭。可先在左侧试用区体验，再决定是否启用。

## 使用与升级

适用 Windows 10 / 11，需要 .NET Framework 4.8 或更高版本。运行 **WeiguangCursor.exe** 或解压便携包后运行 **微光.exe**，无需管理员权限。默认 A 素白。关闭设置后在托盘运行，右击托盘选「退出并还原指针」即可恢复。

- 从 **1.4** 升级可在「更新」里检查新版，确认后重启安装。手动升级时先退出旧版，将新程序放回原路径并保留原文件名，沿用现有开机启动项。
- 设置保存在 `%LOCALAPPDATA%\WeiguangCursor`。首次保存旧配置时会保留 `settings.before-1.5.json`。主题导入会新建场景。切回原场景即可恢复原来的外观。
- 默认每天向项目的 GitHub Releases 检查正式版，校验下载后需要用户确认才安装。关闭自动检查、自动下载后仍可手动检查。检查更新不会上传配置或键入内容。
- 程序未做代码签名，可用 [SHA-256 校验表](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.5.0/SHA256SUMS.txt) 核对文件。历史版本保留在 [v1.4.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.4.0) 和 [v1.3.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.3.0)。
- 在程序目录中运行 `.\WeiguangCursor.exe --preview` 仅查看界面，不改系统指针、不写设置、不检查更新。意外中止后可用 `--restore` 还原。自绘指针的应用、部分输入法、受保护窗口和远程桌面可能限制功能。

<details>
<summary>查看更新页</summary>

![更新偏好和当前版本](docs/media/update.png)

</details>

## 文档与构建

[完整使用说明](使用说明.txt) · [源码结构、发布约定与测试](BUILD.md)

使用 C#、WPF 和 Win32 编写。在装有 Visual Studio Build Tools 的 Windows 上可运行以下命令。

```powershell
.\build.ps1 -Destination 'bin\微光.exe'
& '.\bin\微光.exe' --preview
```

**English** · A Windows cursor app with eight designs, per-role customization, input-mode colors, adaptive trails and an optional middle-click scrolling extension for Chrome and Edge. Simplified Chinese interface. [Download v1.5.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.5.0).
