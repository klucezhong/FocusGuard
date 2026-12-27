<p align="center">
  <img src="docs/images/01_main_idle.png" width="320" alt="专注守卫 FocusGuard 主界面" />
</p>

<h1 align="center">专注守卫 FocusGuard</h1>

<p align="center">
  纯净、轻量的 Windows 桌面专注拦截工具 · 手动开启专注 · 强硬半透明遮罩 · 强制冷静倒计时 · 临时放行超时回拦
</p>

<p align="center">
  <a href="https://github.com/klucezhong/FocusGuard/releases">下载免安装版 (Releases)</a> ·
  <a href="docs/专注守卫-使用说明.html">离线图文使用说明</a> ·
  <a href="https://github.com/klucezhong/FocusGuard/issues">问题反馈 (Issues)</a>
</p>

---

## 核心特性

- **桌面悬浮 & 迷你胶囊（v1.1.0 新增）**：打开默认停靠屏幕右上角（距右边与上边各 **5%**）并始终置顶；点击 **开始专注** 自动收起为极简悬浮胶囊（圆环状态灯 + 倒计时 + 展开按钮），也支持右上角一键手动收起/展开、拖动调整位置，专注完成自动展开回主窗口；设置页可一键开关 **窗口始终置顶**。
- **纯净专注时段控制**：平时不打扰，手动选择 `25 / 45 / 60 / 90` 分钟或点击大时间原地输入自定义时长，点击 **开始专注** 才启动拦截监控。
- **双维度精准匹配（无需浏览器插件）**：同时支持 **窗口标题关键词** + **进程名** 匹配，兼容浏览器标签页与独立桌面客户端。预置规则：
  - **抖音**（`抖音, douyin` / 进程 `douyin`）
  - **B站**（`哔哩哔哩, bilibili, B站` / 进程 `bilibili`）
  - **YouTube**（`youtube`）
- **强硬拦截与强制冷静**：
  - 停留在分心窗口超过宽限时间（默认 `2` 秒，可调）→ 立即弹出**覆盖所有显示器的半透明置顶遮罩** + **提示音**（支持内置音效 / 自定义 `.wav` / 静音）。
  - 强制冷静倒计时（默认 `10` 秒，可调），屏蔽 `Esc` 与 `Alt+F4`，倒计时结束前无法点击放行，但随时可点击 **返回专注（最小化此窗口）**。
- **临时放行 & 超时回拦**：倒计时结束后可临时放行（默认 `3` 分钟，可调），超时若仍在分心窗口会立刻再次拦截；主界面也支持随时 **立即恢复拦截**。
- **系统托盘常驻 & 标准配置目录**：
  - 关闭窗口默认最小化到系统托盘，托盘图标随状态变色，右键可快速控制。
  - 配置采用原子写入保存到 Windows 标准用户目录 `%APPDATA%\FocusGuard\config.json`，软件所在目录保持干净。
  - 设置页提供 **从当前窗口添加** 快速抓规则与 **打开目录** 一键直达配置。

---

## 界面预览

| 专注主界面 | 专注进行中 | 迷你悬浮胶囊 |
| :---: | :---: | :---: |
| <img src="docs/images/01_main_idle.png" width="240" alt="主界面" /> | <img src="docs/images/03_main_focusing.png" width="240" alt="专注进行中" /> | <img src="docs/images/08_mini_capsule.png" width="220" alt="迷你悬浮胶囊" /> |

| 规则列表 | 编辑规则弹窗 | 拦截参数与置顶设置 |
| :---: | :---: | :---: |
| <img src="docs/images/04_rules_top.png" width="240" alt="规则列表" /> | <img src="docs/images/06_edit_dialog.png" width="240" alt="编辑规则弹窗" /> | <img src="docs/images/05_rules_bottom.png" width="240" alt="设置页" /> |

<p align="center">
  <img src="docs/images/07_overlay_block.png" width="560" alt="全屏半透明拦截遮罩效果" /><br/>
  <sub>全屏半透明置顶拦截遮罩（支持多显示器覆盖）</sub>
</p>

---

## 下载与使用

1. 前往 [GitHub Releases](https://github.com/klucezhong/FocusGuard/releases) 下载最新版本的 **`FocusGuard.exe`**（自包含单文件版，约 72 MB，无需安装 .NET 或其他依赖）。
2. 支持 **Windows 10（64 位，1809 及以上） / Windows 11（64 位）**，双击直接运行，完全离线。
3. 首次运行如出现 Windows SmartScreen “已保护你的电脑” 提示（因开源免费项目未购买商业代码签名证书），点击 **更多信息 → 仍要运行** 即可。
4. 面向零基础用户的完整图文指南：[docs/专注守卫-使用说明.html](docs/专注守卫-使用说明.html)（所有截图均已内嵌，可离线在任意浏览器打开）。

---

## 从源码构建

### 环境要求

- Windows 10/11 (x64)
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### 常用命令

```powershell
# 开发调试构建
dotnet build FocusGuard.csproj -c Release

# 打包为免运行时自包含单文件版（输出到 release/FocusGuard.exe）
dotnet publish FocusGuard.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=none `
  -p:DebugSymbols=false `
  -o release
```

### 重新生成离线使用说明 HTML（可选）

需要 Python 3 与 Pillow（`pip install pillow`）：

```powershell
python scripts/build_manual_html.py
```

---

## 目录结构

```text
FocusGuard/
├── Assets/                  # 应用图标（app.ico）
├── Models/                  # 配置模型与持久化（AppConfig.cs）
├── Services/                # 核心监控引擎、Win32 互操作、提示音、托盘图标
├── docs/
│   ├── images/              # README 与使用说明截图
│   └── 专注守卫-使用说明.html # 单文件离线图文使用说明
├── scripts/                 # 离线说明生成脚本与截图脚本
├── release/                 # 本地发布包输出目录（已被 .gitignore 忽略）
├── App.xaml(.cs)            # 全局暗色主题样式与单实例启动
├── MainWindow.xaml(.cs)     # 主界面（专注计时 + 规则与设置）
├── MiniCapsuleWindow.xaml(.cs) # 极简悬浮迷你胶囊
├── OverlayWindow.xaml(.cs)  # 多屏置顶半透明拦截遮罩
├── RuleEditDialog.xaml(.cs) # 新增/编辑/删除规则弹窗
├── WindowPickerDialog.xaml(.cs) # 从当前窗口快速添加规则弹窗
└── FocusGuard.csproj        # .NET 10 WPF 项目文件
```

---

## 隐私说明

- 程序完全离线运行，不联网、不收集、不上传任何窗口标题、进程信息或使用记录。
- 配置文件仅保存在本机 `%APPDATA%\FocusGuard\config.json`。

---

## 问题反馈

遇到问题、报错或有功能建议，欢迎在 [GitHub Issues](https://github.com/klucezhong/FocusGuard/issues) 提交反馈。提交时如能附上 Windows 版本及截图，会更方便快速定位。

## License

本项目采用 [MIT License](LICENSE) 开源。
