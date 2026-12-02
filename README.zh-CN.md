# Gallery-FTP-传输工具

[English](README.md)

一个可直接运行的 Windows 局域网文件传输工具，用于浏览、扫描和复制 Android 手机文件。设计目标是减少重复找照片、逐层点目录和反复输入路径的工作：连接手机、扫描一次、勾选文件或文件夹，然后保存到电脑。

这是一个会接触局域网地址和手机账号的工具，因此项目公开源码供检查和自行构建。软件不使用云账号，不上传文件到第三方服务，也不会把密码写入普通运行日志。

## 界面预览

| 深色主题 | 浅色主题 |
|---|---|
| ![深色界面](images/ui-dark.png) | ![浅色界面](images/ui-light.png) |

![自动化配置](images/automation-config.png)

## 运行条件

- Windows 10 或 Windows 11。
- Windows 自带的 .NET Framework 4.x。
- 手机和电脑在同一个可信 Wi-Fi。
- 手机文件管理器中已启动 FTP 远程管理。
- 知道手机 FTP 的 IP、账号和密码。

**不需要 Python。** Python 示例只用于外部自动化程序调用。

## 下载与使用

### 1. 直接下载 EXE

[下载独立 EXE](Gallery-FTP-Transfer.exe)，双击运行，不需要安装。

### 2. 下载便携包

下载 `Gallery-FTP-Transfer_v1.0.0_PUBLIC.zip`，完整解压后双击 `Gallery-FTP-Transfer.exe`。

便携包中包含使用说明、隐私说明、自动化示例和界面预览。

### 3. 附带源码的安装包

公开工具包已经附带源码，不需要再额外下载源码包。解压后既可以直接运行包内 EXE，也可以在源码目录中使用 `build.ps1` 重新编译。

构建脚本使用 Windows 自带的 .NET Framework C# 编译器，不需要额外 SDK，也不需要 Python。

## 快速使用

1. 在手机文件管理器中启动 FTP 远程管理。
2. 打开 `Gallery-FTP-Transfer.exe`。
3. 输入手机 IP、账号和密码。
4. 点击“连接并读取”。
5. 点击“开始扫描”。
6. 选择文件夹或文件。
7. 选择电脑保存目录。
8. 选择复制或移动并开始任务。

建议第一次先使用“复制”。移动操作只会在本地文件完整写入并通过大小校验后删除手机原文件。

## 使用前检查

- 手机和电脑处于同一 Wi-Fi。
- 手机远程管理页面保持运行。
- Windows 防火墙允许专用网络通信。
- 路由器未开启 AP 隔离或访客网络隔离。
- 目标文件夹存在，并有足够空间和写入权限。

自动化配置窗口中提供了本机环境检测和 FTP 端口检查。

## 安全与可信度

- FTP 本身不加密，只应在可信局域网中使用。
- 密码不会写入普通运行日志和结果 JSON。
- 主动保存自动化配置文件时，配置中可能包含密码，请自行保护。
- 项目包含源码，可以自行检查或重新构建。
- `docs/SECURITY_PRIVACY.md` 说明数据处理方式。
- `docs/VERSION_HISTORY.md` 记录发布历史和验证情况。
- `SHA256SUMS.txt` 可用于检查文件完整性。
- 当前 EXE 没有商业代码签名，如不放心可以使用源码自行构建。

## 文档

- [完整使用说明](docs/USER_GUIDE.md)
- [版本历史](docs/VERSION_HISTORY.md)
- [安全与隐私](docs/SECURITY_PRIVACY.md)
- [自动化接口](automation/README.md)
- [待办事项与成熟度差距](TODO/README.md)

版本与隐私文件统一放在 `docs/`，包根目录只保留两个 README 作为说明入口。

## 优化方向

后续重点是自动化测试、持续集成、代码签名、断点续传、断线重连、稳定接口协议、安装包、更多 Android FTP 兼容性和多语言支持。

详细优先级和成熟项目差距表见 [TODO/README.md](TODO/README.md)。

## 许可证

当前尚未指定开源许可证。公开分发前，需要由维护者补充正式许可证，详见 [docs/LICENSE_PENDING.md](docs/LICENSE_PENDING.md)。
