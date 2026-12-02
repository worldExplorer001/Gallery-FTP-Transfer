# Gallery-FTP-传输工具

**简体中文** | [English](README.md)

一个可直接运行的 Windows 局域网文件传输工具，用于浏览、扫描、复制和移动 Android 手机文件。适合反复整理照片和视频：连接手机、扫描一次、勾选文件夹或文件，然后保存到电脑。

## 界面预览

| 深色主题                        | 浅色主题                         |
| --------------------------- | ---------------------------- |
| ![深色界面](images/ui-dark.png) | ![浅色界面](images/ui-light.png) |

![自动化配置](images/automation-config.png)


## 下载

| 发行文件 | 包含内容 | 适用场景 |
|---|---|---|
| [`Gallery-FTP-Transfer.exe`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.exe) | 单个可执行文件。 | 希望直接运行、不下载压缩包的用户。 |
| [`Gallery-FTP-Transfer.zip`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer.zip) | 与独立 EXE 相同程序的 ZIP 压缩版。 | 希望以单个压缩包下载或保存的用户。 |
| [`Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip`](https://github.com/worldExplorer001/Gallery-FTP-Transfer/releases/download/v1.0.0/Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip) | EXE、完整源码、文档、自动化示例、界面预览和校验清单。 | 推荐用于源码审查、自行构建、离线查阅文档或保存完整归档。 |

完整公开包中包含 `SHA256SUMS.txt`。在 PowerShell 中可检查已解压程序的完整性：

```powershell
Get-FileHash .\Gallery-FTP-Transfer.exe -Algorithm SHA256
```

将结果与 `SHA256SUMS.txt` 中 `Gallery-FTP-Transfer.exe` 对应的值比较。

## 项目说明

Gallery-FTP-传输工具把 Android 手机自带的 FTP 远程管理服务变成 Windows 上可浏览的媒体来源。它可以扫描常见媒体和文档，统计文件夹大小，记录扫描错误，并支持按文件或文件夹复制、移动，不需要在手机上安装额外的客户端。

软件会接触局域网地址和手机账号，因此项目公开源码供检查和自行构建。使用者可以不依赖预编译 EXE，直接审查代码或在本地重新构建。

## ⭐快速使用

1. 在手机文件管理器中打开“连接电脑”“远程管理”或 FTP，并保持该页面运行。
2. 打开 `Gallery-FTP-Transfer.exe`。
3. 输入手机 IP、端口、账号和密码。
4. 点击“连接并读取”。
5. 点击“开始扫描”。
6. 选择文件夹或文件。
7. 选择电脑保存目录。
8. 选择“复制”或“移动”，然后开始任务。

建议第一次先使用“复制”。“移动”会在本地文件写入并校验成功后删除手机原文件，本软件无法恢复这些已删除文件。

## 运行条件

- Windows 10 或 Windows 11。
- Windows 自带的 .NET Framework 4.x。
- 手机和电脑在同一个可信 Wi-Fi。
- 手机文件管理器中已启动 FTP 远程管理。
- 知道手机 FTP 的 IP 或主机名、端口、账号和密码。

**不需要 Python。** Python 示例只用于外部自动化程序调用。

## 使用前检查

- 手机和电脑处于同一个可信的专用网络。
- 在 Windows 防火墙提示中允许专用网络访问。
- 不使用访客 Wi-Fi、公共 Wi-Fi，也不使用启用了 AP 隔离或客户端隔离的网络。
- 传输期间保持手机 FTP 远程管理页面运行。
- 确认目标文件夹存在、可写，并有足够剩余空间。

自动化配置窗口中还提供本机环境检测和 FTP 端口检查。

## 功能

- 通过 Android FTP 远程管理连接手机，自动尝试端口 `2121` 和 `21`。
- 浏览手机文件夹，标记优先扫描目录，并实时扫描媒体和文档。
- 按类型、名称、扩展名、大小、修改时间或路径筛选、排序。
- 支持单文件选择、`Shift` 连选、文件夹选择和全选当前结果。
- 复制使用 `.part` 临时文件并校验长度；移动只在本地文件完整写入后删除手机原文件。
- 生成 Markdown 扫描报告和 CSV 文件清单。
- 分别显示扫描进度、文件传输进度、读取速度、综合传输速度和磁盘写入速度。
- 提供深色/浅色主题、窗口内通知和可关闭的提示音。
- 提供图形界面、命令行接口、状态 JSON 和结果 JSON 自动化能力。

## 安全与隐私

- 手机 FTP 远程管理通常不加密。只应在可信局域网中传输，不要把 FTP 端口直接暴露到公网。
- 软件不包含遥测或云端上传功能。
- 密码不会写入普通运行日志、状态 JSON 或结果 JSON。
- 主动保存自动化配置时，配置文件可能包含手机密码。请限制文件访问权限，不要提交到公开仓库。
- 复制不会删除手机文件；移动只会在本地文件完整写入且长度校验通过后删除手机原文件。
- 本地日志和扫描报告可能包含 IP、文件夹路径和文件名。公开反馈问题前请先脱敏。
- EXE 当前没有商业代码签名，Windows 可能提示“未知发布者”。可以核对校验值，或使用附带的源码自行构建。

详细说明见 [安全与隐私](docs/SECURITY_PRIVACY.md)。

## 文档

- [完整使用说明（中文）](docs/USER_GUIDE.md)
- [v1.0.0 GitHub 发行页文案](docs/RELEASE_v1.0.0.md)
- [版本历史](docs/VERSION_HISTORY.md)
- [安全与隐私](docs/SECURITY_PRIVACY.md)
- [自动化接口与示例](automation/README.md)
- [后续计划与已知差距](TODO/README.md)
- [源码构建脚本](build.ps1)

## 从源码构建

公开发行包已经包含源码。在包根目录运行：

```powershell
.\build.ps1
```

构建脚本使用 Windows 自带的 .NET Framework C# 编译器，不需要 Visual Studio、.NET SDK 或 Python。

## 许可证

Gallery-FTP-传输工具采用 [GNU General Public License v3.0](LICENSE)（`GPL-3.0-only`）许可证。

在遵守该许可证条款的前提下，你可以使用、研究、共享、修改和再分发本项目。分发修改版本时，需要履行 GPL 对源代码和许可证声明的要求。本软件不提供任何担保。
