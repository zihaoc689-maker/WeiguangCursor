<p align="center"><img src="docs/media/brand.png" width="72" alt="微光"></p>

<h1 align="center">微光 · WeiguangCursor</h1>

<p align="center">Windows 指针与光效工具。中文红、英文蓝、大写锁定绿，颜色都能自定义。</p>

<p align="center">
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.6.0/WeiguangCursor.exe"><b>下载 Windows 程序</b></a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.6.0/WeiguangCursor-1.6.0-portable.zip">便携包与中文说明</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.6.0/WeiguangCursor-1.6.0-cursors.zip">独立指针包</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.6.0">1.6.0 发布说明</a>
</p>

![微光 1.6 的设置窗口，左侧功能导航，中间八款指针，右侧实时试用](docs/media/window.png)

## 微光 1.6

在左侧选功能，在上方切换分组。调指针和光效时，右侧画布会实时预览。点画布右上角可放大，按 Esc 收起。管理场景、快捷键与更新时，整块窗口用来显示设置。

- **首次运行**　Windows 10 / 11，.NET Framework 4.8。下载单文件程序并双击运行，无需管理员权限。默认使用 A 素白，关闭窗口后在托盘运行。
- **换款与配色**　在「指针外观」选外形，点「输入配色」调整中文、英文和大写色。试用区下方的颜色切换只影响预览。
- **查找与收藏**　按 Ctrl + F 搜索。点右上方星标收藏常用页面。Ctrl + Z 撤销，Ctrl + Y 重做，按住对比键查看调整前的效果。

## 中键滚动，无需浏览器扩展

1. 打开 **中键滚动 → 滚动方式**，开启 **浏览器免扩展滚动**，选择 Chrome、Edge 或两者。若已安装旧版滚动扩展，请先停用并刷新网页。
2. 在可滚动网页的空白处稍停，按下滚轮。向上或向下移动鼠标，离中心越远滚动越快。回到静止区可停住，单击、转动滚轮或按 Esc 退出。
3. 在「标记外观」选择八种样式，单独调整颜色、大小、亮度与呼吸动画。智能、按住、点按三种触发方式和横向滚动可单独设置。

![浏览器免扩展滚动与触发方式](docs/media/pan.png)

这项功能在新配置中默认关闭。开启后，微光仅在所选浏览器位于前台时判断控件类型和可滚动方向，在符合条件的区域处理实体中键。无需修改浏览器、注入代码或读取网页正文。链接、输入框、按钮、标签栏等尽量保留原有操作。页面尚未就绪、特殊滚动容器或控件无法识别时，可能沿用浏览器原行为。

「兼容选项」里的桌面中键标记用于其他应用，只辅助显示，原图标可能同时出现。旧版扩展仍可按需导出。中键单击波纹、滚轮光效和自动滚动分别控制。

<details>
<summary>查看八款中键标记、混搭和浅色界面</summary>

![八款中键标记随方向变化](docs/media/scroll.gif)
![为忙碌状态单独选款](docs/media/mix.png)
![微光浅色界面](docs/media/light.png)

</details>

## 八款指针与鼠标光效

![八款外形和输入状态配色](docs/media/cursors.gif)

| 位置 | 可以调整 |
| --- | --- |
| 指针外观 | 八款外形、17 种状态、指针混搭、大小和动画，导入或导出主题 |
| 移动拖尾 | 光带、星点、双线、极光、彗星、水墨、萤火，支持平滑、渐隐、速度适配与三色流光 |
| 点击光效 | 十款波纹，左中右键独立参数，按压、回弹、双击、长按与滚轮反馈 |
| 光晕与定位 | 跟随光晕、连按两次 Ctrl 定位、录屏聚光、十字引导和点击强调 |
| 场景与应用 | 场景预设、应用规则、排除列表、静止隐藏、全屏保护和全局快捷键 |
| 通用设置 | 开机自启、深浅主题、托盘面板、识别间隔、多屏缩放、节能与配置导出 |
| 版本更新 | 自动检查、下载和提醒，清理缓存或回退到 1.5.0 |

[全部外形与状态](docs/media/all.png) · [拖尾与点击示例](docs/media/effects.gif) · [场景管理](docs/media/scenes.png) · [更新界面](docs/media/update.png)

## 升级与还原

- 已有 1.4 或 1.5 的用户可以在更新页检查并下载新版，确认后重启安装。手动升级请先从托盘退出旧版，用新版替换原 EXE，保留原文件名与位置。
- 设置位于 `%LOCALAPPDATA%\WeiguangCursor`。首次保存旧版配置前保留 `settings.before-1.6.json`。用过中键体验版时，首次升级会接续较新的中键设置，其他选项沿用正式版。原体验版副本保留。
- 自动检查默认每天访问项目的 GitHub Releases。检查、下载和通知可分别关闭。下载会核对文件大小、SHA-256 和程序版本，经用户确认才会安装。程序未做代码签名，可核对 [SHA-256 校验表](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.6.0/SHA256SUMS.txt)。
- 右击托盘图标，选「退出并还原指针」恢复 Windows 指针。运行 `.\WeiguangCursor.exe --preview` 可离线预览，使用 `--restore` 可请求还原。应用自绘指针、受保护窗口、部分输入法和远程桌面可能限制功能。

[使用说明](使用说明.txt) · [构建与测试](BUILD.md) · [v1.5.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.5.0) · [v1.4.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.4.0) · [v1.3.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.3.0)

**English** · A portable Windows cursor app with eight designs, input-mode colors, animated effects and optional extension-free middle-click scrolling in Chrome and Edge. Simplified Chinese interface. [Download v1.6.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.6.0).
