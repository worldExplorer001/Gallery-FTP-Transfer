## v1.0.0

> Gallery-FTP-传输工具是一个可直接运行的 Windows 局域网文件传输工具，用于浏览、扫描和复制 Android 手机文件。

[简体中文说明](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/README.zh-CN.md) | [English README](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/README.md)

<details open>
<summary><strong> ✨ 首次公开发布 </strong></summary>

- 通过 Android FTP 远程管理连接手机。
- 自动尝试端口 `2121` 和 `21`。
- 读取手机顶层文件夹，支持手动标记优先扫描目录。
- 实时扫描图片、视频、音频、文档、压缩包和安装包。
- 文件夹详情显示路径、媒体数、媒体大小、总大小和读取状态。
- 文件结果支持按类型、名称、扩展名、大小、修改时间和路径排序。
- 支持文件夹筛选、搜索、动态类型筛选、`Shift` 连选和全选当前结果。
- 扫描过程中可以选择文件夹或文件并立即复制或移动。
- 支持刷新当前文件夹和手机顶层目录。
- 复制使用 `.part` 临时文件，并在长度校验后完成。
- 移动仅在本地文件完整写入后删除手机原文件。
- 提供扫描错误、断线警告、日志、Markdown 报告和 CSV 清单。
- 默认深色主题，支持浅色主题和完整窗口主题切换。
- 普通通知在窗口内自适应显示，5 秒后自动消失。
- 警告和错误通知保留到用户关闭。
- 扫描进度、传输进度、读取速度、综合传输速度和写入速度分别显示。
- 提供可视化自动化配置、命令行接口、状态 JSON 和结果 JSON。

</details>

<details>
<summary><strong> 🐞 修复问题 </strong></summary>

- 这是首次公开发布，暂无此前正式版本可对比的修复项。

</details>

<details>
<summary><strong> 🚀 优化改进 </strong></summary>

- 提供深色和浅色两套完整窗口主题。
- 将扫描进度、文件传输进度、FTP 读取速度、综合传输速度和磁盘写入速度分开显示。
- 为复制过程增加 `.part` 临时文件和长度校验，降低未完成文件被误认为正式文件的风险。
- 将移动操作的手机端删除步骤放在本地文件完整写入之后。
- 提供扫描报告、CSV 清单、错误列表、状态 JSON 和结果 JSON，便于排查与自动化。
- 提供中文使用说明、安全与隐私说明、自动化接口说明和版本历史。

</details>

<details>
<summary><strong> ✅ 验证结果 </strong></summary>

- 6008 个模拟媒体文件的完整界面扫描、排序和报告生成约 8.8 秒。
- 8 个混合类型文件复制 8/8 成功。
- 扫描中勾选 `/Download` 并立即复制 3/3 成功。
- 自动化按文件类型筛选、复制、移动、状态输出和结果输出通过。

</details>

## 下载地址

### Windows 10 / 11（无需安装）

程序为 `AnyCPU` 便携应用，需要 Windows 自带的 .NET Framework 4.x。当前发行包均不需要 Python，也没有传统安装程序。

#### 推荐版本

- [独立 EXE（推荐，直接运行）](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.exe) | [ZIP 压缩版](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.zip)

#### 完整公开包

- [EXE + 源码 + 文档 + 自动化示例 + 校验清单](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip)

### 版本与下载入口

| 版本 | 状态 | 入口 |
|---|---|---|
| `v1.0.0` | 当前最新稳定版 | [发行页](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/tag/v1.0.0) · [独立 EXE](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.exe) · [完整公开包](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip) |
| 历史版本 | 所有已发布版本 | [全部 Releases](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases) |
| 版本说明 | 功能和验证记录 | [VERSION_HISTORY.md](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/docs/VERSION_HISTORY.md) |

<details>
<summary><strong> 🔐 SHA-256 校验值 </strong></summary>

```text
A5669580D26D95AE89F079384A381BAADCAF24BEF2EF069D20CEA38B4BF9F136  Gallery-FTP-Transfer.exe
969A86085D46AB3CFBE4CEB70F1D406E00B6EDC0058DF5992DDB09D98D3C64BE  Gallery-FTP-Transfer.zip
8A5378F3EDC37BCB1C7C073D52E180C62E05779A2A6349D56AB63CC811678E90  Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip
```

</details>

## 快速使用

1. 在手机文件管理器中打开“连接电脑”“远程管理”或 FTP，并保持该页面运行。
2. 打开 `Gallery-FTP-Transfer.exe`。
3. 输入手机 IP、端口、账号和密码。
4. 点击“连接并读取”。
5. 点击“开始扫描”。
6. 选择文件夹或文件，然后选择电脑保存目录。
7. 选择“复制”或“移动”，然后开始任务。

建议第一次先使用“复制”。移动操作会在本地文件完整写入并校验成功后删除手机原文件。

## FAQ

### 应该下载哪个文件？

- 只需要直接运行：下载 `Gallery-FTP-Transfer.exe`。
- 希望以压缩包保存：下载 `Gallery-FTP-Transfer.zip`，解压后运行 EXE。
- 需要源码审查、自行构建或离线文档：下载 `Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip`。

### 为什么提示“未知发布者”？

当前 EXE 没有商业代码签名，Windows SmartScreen 可能显示未知发布者提示。可以核对本页的 SHA-256，或使用完整公开包中的源码自行构建。

### 是否需要 Python？

不需要。Python 示例只用于外部自动化程序调用。

### 复制和移动有什么区别？

复制不会删除手机文件。移动只会在电脑端文件完整写入并通过长度校验后删除手机原文件，删除后本软件无法恢复。

### 连接失败怎么办？

- 确认手机和电脑位于同一可信 Wi-Fi。
- 确认手机 FTP 远程管理页面仍在运行。
- 确认 Windows 防火墙允许专用网络访问。
- 确认路由器未启用 AP 隔离或客户端隔离。
- 检查 IP、端口、账号和密码。

## 文档与安全

- [完整使用说明](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/docs/USER_GUIDE.md)
- [安全与隐私](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/docs/SECURITY_PRIVACY.md)
- [自动化接口](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/automation/README.md)
- [源码构建脚本](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/build.ps1)

手机 FTP 远程管理通常不加密，只应在可信局域网中使用。不要将 FTP 端口直接暴露到公网，也不要在公共 Wi-Fi 中传输私密文件。

## 许可证

本项目采用 [GNU General Public License v3.0](https://github.com/worldExplorer001/Gallery-FTP-Transfer/blob/main/LICENSE)（`GPL-3.0-only`）许可证。

Created at Wed Dec 2 12:11 CST 2026.
