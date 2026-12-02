# 自动化接口

该目录用于维护 Gallery-FTP-传输工具的外部自动化接口和示例。接口保持向后兼容，后续可在此目录继续增加新平台示例。

## 运行方式

无人值守任务：

```powershell
.\Gallery-FTP-Transfer.exe `
  --automation `
  --host 192.168.1.100 `
  --port auto `
  --user demo `
  --password "demo-password" `
  --destination "D:\PhoneBackup" `
  --operation copy `
  --folders "/DCIM,/Download" `
  --types "图片,视频,音频" `
  --result-json "D:\PhoneBackup\galleryftp-result.json" `
  --status-json "D:\PhoneBackup\galleryftp-status.json" `
  --report-dir "D:\PhoneBackup\扫描报告" `
  --silent
```

如果希望处理全部类型和全部文件夹，可省略 `--folders` 和 `--types`。

移动必须在本地文件写入并校验成功后才会删除手机文件，同时需要显式传入：

```text
--yes
```

## 预填图形界面

```powershell
.\Gallery-FTP-Transfer.exe `
  --prefill `
  --host 192.168.1.100 `
  --user demo `
  --password "demo-password" `
  --destination "D:\PhoneBackup" `
  --operation copy `
  --folders "/DCIM/Camera" `
  --silent
```

增加 `--auto` 可自动连接和扫描，但移动操作仍保留人工确认。

## 参数

| 参数 | 说明 |
|---|---|
| `--host` | 手机 IP 或 FTP 地址，必填 |
| `--port` | 端口，默认 `auto` |
| `--user` | FTP 账号 |
| `--password` | FTP 密码 |
| `--destination` | 本地保存位置，必填 |
| `--operation` | `copy` 或 `move` |
| `--folders` | 逗号分隔的手机文件夹 |
| `--types` | 逗号分隔的文件类型 |
| `--result-json` | 最终结果 JSON |
| `--status-json` | 实时进度 JSON |
| `--report-dir` | 扫描报告目录 |
| `--overwrite` | 同名文件覆盖 |
| `--skip` | 同名文件跳过 |
| `--auto-rename` | 同名文件自动重命名，默认 |
| `--silent` | 静音 |
| `--yes` | 确认自动移动 |

## 状态 JSON

```json
{
  "state": "正在传输",
  "current": 3,
  "total": 20,
  "folders": 18,
  "bytes": 1048576,
  "readSpeed": 12582912,
  "transferSpeed": 10485760,
  "writeSpeed": 52428800,
  "currentItem": "IMG_0003.jpg",
  "updatedAt": "2026-12-02T12:00:00+08:00"
}
```

速度单位：字节/秒。

## 结果 JSON

主要字段：

- `ok`
- `host`
- `port`
- `device`
- `android`
- `folders`
- `scanned`
- `selected`
- `success`
- `skipped`
- `failed`
- `deleted`
- `bytes`
- `readSpeed`
- `transferSpeed`
- `writeSpeed`
- `errors`
- `scanErrors`
- `connectionLost`
- `report`
- `destination`

## 退出代码

| 代码 | 含义 |
|---:|---|
| `0` | 成功 |
| `2` | 参数错误 |
| `3` | 连接、登录或扫描失败 |
| `5` | 部分传输失败、删除失败或连接中断 |

## 示例

- `examples/AutomationExample.ps1`
- `examples/AutomationExample.py`

Python 示例只使用标准库，不需要 pip 安装额外依赖。

## 安全

- 状态和结果 JSON 不包含密码。
- 命令行密码可能出现在进程列表和脚本历史中。
- 在共享电脑上调用时，应使用权限受限的专用账户和受保护脚本。
