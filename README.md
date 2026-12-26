<p align="center"><img src="docs/media/brand.png" width="76" alt="微光图标"></p>

<h1 align="center">微光 · WeiguangCursor</h1>

<p align="center">一眼看清输入状态。中文红、英文蓝、大写锁定绿，三种颜色都由你定。</p>

<p align="center">
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/WeiguangCursor.exe"><b>下载 Windows 程序</b></a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/WeiguangCursor-1.4.0-portable.zip">便携包与中文说明</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/WeiguangCursor-1.4.0-cursors.zip">独立指针包</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/WeiguangCursor-1.4.0.mp4">48 秒宣传片</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.4.0">1.4.0 发布说明</a>
</p>

<p align="center"><img src="docs/media/cursors.gif" width="1060" alt="八款指针的箭头、忙碌动画、文本、链接、帮助、移动与缩放，依次显示三种输入状态配色"></p>

## 1.4.0 新增了什么

- **四款新外形**　纸鸢的折面、墨锋的笔尖、像素的阶梯轮廓和新芽的叶片，各有完整的 17 种指针状态。
- **三款经典外形重绘**　夜翼、露珠、弧光保留熟悉的箭头。切到文本、链接、忙碌或调整窗口大小时，仍能看到棱角、珠点和弧线。
- **自动检查和下载更新**　在「更新」页单独控制自动检查、自动下载和托盘提醒，确认后才重启安装。

[查看八款外形的全部 136 个状态](docs/media/all.png) · [下载 408 个 CUR / ANI 文件](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/WeiguangCursor-1.4.0-cursors.zip)

## 开始使用

支持 Windows 10 / 11 和 .NET Framework 4.8 或更高版本。双击下载的 **WeiguangCursor.exe**，也可以解压便携包后运行 **微光.exe**。日常使用无需安装或管理员权限。

1. 点击顶部外形卡片切换，默认使用 A 素白。在 **外观** 设置指针大小和状态色，点 **轮播** 依次预览 17 种状态。
2. 点窗口顶部的 **日常 → 试用动效**，新建一个独立示例场景。随时切回日常，原来的配置仍在。
3. 在 **拖尾** 和 **点击** 页调整效果，移入左侧试用区体验实际大小。在 **通用** 设置开机自启、快捷键和应用排除。
4. 默认关闭窗口会收至托盘。右击托盘图标，选择 **退出并还原指针** 可恢复系统指针。

![微光 1.4 的新芽指针、颜色设置和大写锁定预览](docs/media/window.png)

只看界面时，可在程序目录运行 `.\WeiguangCursor.exe --preview`。预览模式不改系统指针、不写设置，也不会检查更新。独立指针包提供三套固定配色，自动变色和桌面光效需要运行微光。

## 升级与下载

**从 1.3 升级**　请先退出旧版，再把新版 EXE 放回同一目录，保留原文件名。配置和自启动项会继续生效。[1.3.0 及其宣传片仍可下载](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.3.0)。

**从 1.4 开始**　微光运行时默认每天向本仓库查询正式版，发现新版后自动下载并核对文件。可改成每 6 小时或每周检查，也可关闭自动检查。安装需要点击「重启并更新」并确认。下载失败可重试，文件夹按钮可以打开已下载文件的位置。

<details>
<summary>查看自动更新设置</summary>

![更新页的三个开关与检查间隔](docs/media/update.png)

</details>

本机配置保存在 `%LOCALAPPDATA%\WeiguangCursor`。更新偏好使用独立的 `updates.json`，不会随场景导入导出。检查更新不上传本机配置或键入内容。当前程序未做代码签名，可用 [SHA-256 校验表](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.4.0/SHA256SUMS.txt) 核对下载文件。

## 指针与光效

![三色拖尾、左键涟漪、中键花绽与右键流弧](docs/media/effects.gif)

| 功能 | 可以调整的内容 |
| --- | --- |
| 外观 | 八款外形，17 种指针状态，原生动画和多屏缩放 |
| 输入状态 | 中文、英文、大写锁定和未识别配色，识别间隔与防闪烁 |
| 拖尾 | 光带、双线或星点，速度自适应、双色或三色渐变、流光 |
| 点击 | 六种样式，左、中、右键各自的颜色、圈数、节奏、亮度、时长、粗细和范围 |
| 按压 | 按下收缩和松开回弹各自开关，保持指针热点位置 |
| 场景 | 六个预设及自定义场景，按前台应用切换，离开后回到手动选择 |
| 日常操作 | 双击 Ctrl 定位、八项可配置的全局快捷键、全屏暂停、节能和帧率限制 |

<details>
<summary>查看场景设置</summary>

![场景预设与试用动效入口](docs/media/scenes.png)

</details>

部分输入法、受保护窗口、远程桌面和自绘光标的应用可能无法提供完整状态或接收指针替换。若意外中止后需手动还原，可运行 `.\WeiguangCursor.exe --restore`。

## 文档与构建

[完整使用说明](使用说明.txt) · [源码结构、发布约定与测试](BUILD.md)

使用 C#、WPF 和 Win32 编写。在装有 Visual Studio Build Tools 的 Windows 上可运行以下命令。

```powershell
.\build.ps1 -Destination 'bin\微光.exe'
& '.\bin\微光.exe' --preview
```

**English** · Eight Windows cursor themes with input-mode colors, adaptive trails, per-button click effects and per-app profiles. The Simplified Chinese app can check for and download stable updates. Installation requires confirmation. [Download version 1.4.0](https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.4.0).
