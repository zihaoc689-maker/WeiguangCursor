<p align="center"><img src="docs/media/brand.png" width="80" alt="微光图标"></p>

<h1 align="center">微光 · WeiguangCursor</h1>

<p align="center">让 Windows 指针的颜色跟着输入状态切换，拖尾跟着手速变化。</p>

<p align="center">
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.3.0/WeiguangCursor.exe"><b>下载 Windows 程序</b></a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.3.0/WeiguangCursor-1.3.0-portable.zip">便携包与中文说明</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.3.0/WeiguangCursor-1.3.0.mp4">40 秒宣传片</a> &nbsp; · &nbsp;
  <a href="https://github.com/zihaoc689-maker/WeiguangCursor/releases/tag/v1.3.0">版本说明</a>
</p>

<p align="center"><img src="docs/media/effects.gif" width="936" alt="微光的三色自适应拖尾、左键涟漪、中键花绽与右键流弧"></p>

## 从这里开始

下载单文件程序后双击运行，或解压便携包后打开 **微光.exe**。支持 Windows 10 / 11，需要 .NET Framework 4.8 或更高版本。无需安装，日常运行无需管理员权限。

1. 在 **外观** 中选择指针和状态色。默认中文红、英文蓝、大写锁定绿。
2. 想试试上图的效果，点击窗口顶部 **日常 → 试用 1.3 动效**。程序会新建独立的示例场景，随时可以切回日常。
3. 在 **点击** 页为三个按键单独设置光效，移入左侧试用区体验实际大小。
4. 在 **通用** 中设置开机自启、快捷键和应用排除。关闭窗口默认收至系统托盘，右键托盘图标可退出并还原指针。

只想先看界面时，可以在程序目录打开 PowerShell，运行 `.\WeiguangCursor.exe --preview`。便携包内的文件名为 `微光.exe`。

## 主要功能

| 功能 | 可以调整的内容 |
| --- | --- |
| 外观 | 素白、夜翼、露珠、弧光四款外形，17 种指针状态，原生动画和多屏缩放 |
| 输入状态 | 中文、英文、大写锁定和未识别配色，识别间隔与防闪烁 |
| 拖尾 | 光带、双线或星点，速度自适应、双色或三色渐变、流光 |
| 点击 | 六种样式，左、中、右键各自的颜色、圈数、节奏、亮度、时长、粗细和范围 |
| 按压 | 按下收缩和松开回弹各自开关，保持指针热点位置 |
| 场景 | 六个预设及自定义场景，按前台应用切换，离开后回到手动选择 |
| 日常操作 | 双击 Ctrl 定位、八项可配置的全局快捷键、全屏暂停、节能和帧率限制 |

![微光 1.3 主窗口及三键光效设置](docs/media/window.png)

<details>
<summary>查看场景设置</summary>

![场景预设与试用 1.3 动效入口](docs/media/scenes.png)

</details>

## 升级与还原

- 从 1.2 升级时先退出旧版。保留原来的程序路径和文件名即可沿用自启动项。旧配置会载入「日常」，新增动效和快捷键默认关闭。
- 本机设置在 `%LOCALAPPDATA%\WeiguangCursor`。首次保存新格式时，会另存旧配置为 `settings.before-1.3.json`。开机启动只影响当前 Windows 账户。
- 暂停或退出会尝试还原原有指针。若意外中止后需要手动还原，可运行 `.\WeiguangCursor.exe --restore`。
- 部分第三方输入法、受保护窗口、远程桌面和自绘光标的应用可能无法提供完整状态或接收系统指针替换。

## 文档与构建

- [完整使用说明](使用说明.txt)
- [源码结构、构建与测试](BUILD.md)
- [下载文件校验值](https://github.com/zihaoc689-maker/WeiguangCursor/releases/download/v1.3.0/SHA256SUMS.txt)

使用 C#、WPF 和 Win32 编写。在装有 Visual Studio Build Tools 的 Windows 上可运行以下命令。

```powershell
.\build.ps1 -Destination 'bin\微光.exe'
& '.\bin\微光.exe' --preview
```

**English** · A small Windows cursor utility with input-mode colors, adaptive trails, per-button click effects and per-app profiles. The interface is in Simplified Chinese. Download the standalone executable or the portable ZIP from [Releases](https://github.com/zihaoc689-maker/WeiguangCursor/releases).

