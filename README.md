# Mic Mini · Typeless

[![下载 v1.0.0](https://img.shields.io/badge/下载-v1.0.0-08775b)](https://github.com/Starkxim/dji-mic-mini-typeless/releases/download/v1.0.0/MicMiniTypeless.exe)
![Windows x64](https://img.shields.io/badge/Windows-x64-1769aa)
[![GPL-3.0-only](https://img.shields.io/badge/license-GPL--3.0--only-565d68)](LICENSE)

用 DJI Mic Mini 发射器的**配对键**控制 Windows 上的 Typeless。短按一次开始听写，再短按一次结束，文字落在原来的输入框里。无需改动麦克风固件或 USB 驱动。

[下载 Windows 版](https://github.com/Starkxim/dji-mic-mini-typeless/releases/download/v1.0.0/MicMiniTypeless.exe) · [发行说明](https://github.com/Starkxim/dji-mic-mini-typeless/releases/tag/v1.0.0) · [English](#english)

## 快速开始

1. 将第一代 DJI Mic Mini 接收器通过 USB 接入 Windows x64 电脑，确认发射器已与接收器配对。
2. 打开 [Typeless](https://www.typeless.com/zh-cn/help/quickstart/dictate)，选择 `Wireless Mic Rx` 作为麦克风。确认「听写」快捷键为 **右 Alt**，用键盘点按一次能开始，再按一次能结束。
3. 把 `MicMiniTypeless.exe` 保存到固定目录并双击运行。任务栏通知区域会出现绿色麦克风图标，也可以在隐藏图标里找。发布的程序未做代码签名，也可自行从源码构建。
4. 将光标放进输入框。短按发射器的配对键，看到 Typeless 语音栏后再说话。说完再短按一次，等待文字出现。

**v1.0.0 仅支持单击**，两次短按请间隔至少半秒。不要长按配对键，以免进入配对模式。电源键仍然控制降噪。可以随时改用键盘右 Alt 继续操作。工具不会按回车，也不会自动发送消息。

## 托盘菜单

| 选项 | 用途 |
| --- | --- |
| 配对键控制听写 | 暂停或恢复按键映射。暂停期间 Windows 可能按原来的方式调高音量。 |
| 拦截随按键产生的音量＋ | 尝试过滤短按带来的系统音量变化。若影响日常调音量，可取消勾选。 |
| 登录时自动启动 | 可选，首次运行默认关闭。勾选后将当前程序路径写入当前用户的 Windows 登录启动项。 |
| 退出 | 立即停止映射和过滤，保留登录启动项的设置。 |

映射和音量过滤在每次启动时默认开启。要移除程序，先取消「登录时自动启动」，再退出并删除可执行文件。若需移动程序，先取消自启，再从新位置运行并重新勾选。

## 工作原理与隐私

接收器会把短按报告为 USB HID 的音量增加事件。程序通过共享只读句柄访问 `VID_2CA3&PID_4011&MI_00&Col01`，仅识别这个接收器上的 Consumer Control 用法 `0xE9`。键盘和其他设备上的音量加键不会启动听写。此版本不支持发射器直接通过蓝牙连接电脑。

程序忽略重复的按下报告，并对相邻触发做 480 毫秒去抖。确认当前会话中有 Typeless 进程运行后，程序通过 Windows `SendInput` 模拟按住右 Alt 约 120 毫秒再松开。听写状态由 Typeless 管理。

开启音量过滤时，程序会在接收器就绪且映射启用期间安装 Windows 低级键盘钩子。Windows 会把键盘事件交给钩子，过滤逻辑只处理音量加。由于系统音量键事件缺少设备标识，程序按时间与接收器的报告匹配。偶尔可能漏过一次音量变化，若同时按键盘音量加，也可能拦截那一次调节。

程序不会记录键盘输入、读取剪贴板或输入框内容，也不采集音频或访问网络。状态和计数仅保存在本次运行的内存中。录音、转写及其数据处理由 Typeless 负责。

## 排查问题

| 现象 | 建议 |
| --- | --- |
| 「短按」计数没有增加 | 检查映射是否启用、发射器是否已配对。确认按的是发射器配对键。若提示等待接收器，重新插拔 USB 接收器。 |
| 「短按」增加，「已发送」没增加 | 查看托盘中的最近一次状态。确认已打开 Typeless，松开 Ctrl、Alt、Shift、Win 和空格后再试。 |
| 「已发送」增加，听写没有开始 | 该计数只表示系统接受了模拟按键。先在普通权限的记事本中测试右 Alt，并检查 Typeless 快捷键。管理员权限窗口可能阻止模拟输入。 |
| 语音栏出现但没录到声音 | 检查 Typeless 中选择的麦克风及 Windows 麦克风权限。接收器已连接并不保证发射器在线。 |

## 从源码构建

在 Windows x64 上使用 .NET Framework 4.x 自带的 C# 编译器。在项目根目录打开 PowerShell，运行以下命令，生成的 `MicMiniTypeless.exe` 位于同一目录。

```powershell
.\Build.ps1
```

需要验证接收器描述符、按键去抖、音量匹配和右 Alt 消息格式时，先连接接收器并打开 Typeless，再运行以下命令。

```powershell
.\Build.ps1 -TestWithReceiver
```

测试使用真实接收器的描述符在内存中构造输入报告，不会向系统发送按键。完整验证仍需在空白输入框中短按两次，确认听写开始、停止并填入文字。

## 相关资料

- [DJI Mic Mini 用户手册](https://dl.djicdn.com/downloads/DJI_Mic_Mini/20241128/DJI_Mic_Mini_User_Manual1_v1.0_CHS.pdf#page=6) 介绍了发射器配对键和电源键的功能。
- [conchoecia/dji-mic-button](https://github.com/conchoecia/dji-mic-button#which-mics) 记录了第一代接收器的 USB 标识与按键用法。
- [chenleshu/dji-mic-battery-tray](https://github.com/chenleshu/dji-mic-battery-tray#连接键映射) 分享了在 Windows 上用右 Alt 触发 Typeless 的实测经验。

## English

Mic Mini · Typeless is a Windows x64 tray utility for the original DJI Mic Mini USB receiver. It maps a single tap of the transmitter’s **link button** to **Right Alt**. It never presses Enter or submits text.

1. Connect the receiver over USB and pair the transmitter. Open Typeless, select `Wireless Mic Rx`, and set Dictate to Right Alt.
2. [Download the unsigned executable](https://github.com/Starkxim/dji-mic-mini-typeless/releases/download/v1.0.0/MicMiniTypeless.exe) or build it with `.\Build.ps1`. Run the app and focus a text field.
3. Tap the link button, wait for the dictation bar, and speak. Tap again to finish. Leave at least half a second between taps.

The Chinese tray menu includes optional launch at sign-in (登录时自动启动) and a volume filter (拦截随按键产生的音量＋). The filter uses a low-level keyboard hook to match Volume Up events by timing, so it may occasionally miss or suppress a volume change. The utility reads the receiver’s HID interface in shared read-only mode. It does not log typing, capture audio, or use the network.

## 许可证 / License

本项目仅按 [GNU 通用公共许可证第 3 版](LICENSE) 授权。独立社区项目，与 DJI 和 Typeless 均无官方关联。

Licensed under the [GNU General Public License, version 3 only](LICENSE). SPDX identifier `GPL-3.0-only`.
