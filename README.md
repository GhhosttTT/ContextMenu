**简体中文** | **[English](README-en.md)**

# Windows 右键管理（本地改进版）

这是一个 Windows 右键菜单管理工具，用于查看、启用、禁用和定位文件、文件夹、桌面、新建、发送到、打开方式、ShellEx 等右键菜单项目。

## 项目来源与致谢

本项目基于 [BluePointLilac/ContextMenuManager](https://github.com/BluePointLilac/ContextMenuManager) 开源项目进行本地改进。

原项目作者、版权和 MIT License 归原作者所有。本仓库保留原项目的代码结构、资源和功能基础，并在此基础上进行界面、稳定性和菜单识别方面的调整。

原项目链接：

- [GitHub](https://github.com/BluePointLilac/ContextMenuManager)
- [Gitee](https://gitee.com/BluePointLilac/ContextMenuManager)

## 本地改进内容

### 界面与交互

- 重新整理主窗口视觉层次，采用深色顶部工具栏、浅色侧栏、白色列表和低饱和蓝色选中态。
- 侧栏选中项改为统一绘制和圆角高亮，修复快速切换时旧菜单名称和旧蓝色选中块残留的问题。
- 修复首次启动时右侧菜单列表已经加载但内容区域不可见的问题。
- 增加系统、软件、未知三种来源徽标，并覆盖普通 Shell 菜单和 ShellEx 菜单。
- 系统菜单固定排在列表底部，软件菜单排在前面，降低误修改 Windows 内置项目的风险。

### 菜单来源识别

- 优先检查菜单命令、图标和关联文件的实际路径。
- 识别 Windows、System32、Explorer、CommandStore 等系统来源。
- 识别 Program Files、AppData 以及常见软件标识。
- 增加 WPS、Kingsoft、WinRAR、7-Zip、OneDrive、Notepad++、Adobe、Foxit 等常见软件名称识别。
- 对证据不足的项目保留“未知”，避免强行误判。

### 稳定性与安全性

- 网络请求限制为 HTTPS，并增加超时、失败清理和临时文件原子替换。
- XML 字典解析禁用 DTD 和外部实体，降低 XXE 风险。
- 补充注册表路径校验、权限句柄释放、Shell/PIDL 资源释放和临时文件清理。
- 改善异步窗口销毁、重复点击、配置并发读写和程序退出异常处理。
- 列表事件解绑、图标资源释放和空集合索引保护得到补充。

### 测试与验证

- 新增 `tools/smoke-test.ps1`：检查构建、启动、单实例和资源加载。
- 新增 `tools/layout-test.ps1`：检查主窗口尺寸、布局关系和侧栏切换绘制。
- 新增 `tools/regression-test.ps1`：串联启动、布局、隔离注册表、网络输入和配置写入测试。

## 主要功能

- 启用或禁用文件、文件夹、新建、发送到、打开方式、文件类型、ShellEx、IE 和 WinX 菜单。
- 修改菜单文本、图标、菜单位置和部分显示条件。
- 查看菜单对应的注册表位置、文件位置和命令。
- 导出或删除菜单注册表项目。
- 添加自定义菜单项目和命令。
- 区分 Windows 系统菜单、第三方软件菜单和暂时无法确认来源的菜单。

## 构建与运行

使用 Visual Studio 2015+ 或对应版本的 Build Tools 打开 `ContextMenuManager.sln`，选择 Debug 或 Release 编译。

Release 输出位于：

`ContextMenuManager/bin/Release/ContextMenuManager.exe`

项目使用 .NET Framework，具体运行版本以项目配置和目标 Windows 环境为准。

## 注意事项

- 程序会读写注册表和系统菜单配置，建议操作前创建还原点或导出相关注册表项目。
- 不建议同时使用多个右键菜单管理工具。
- 不熟悉注册表时，建议只使用启用/禁用开关，谨慎使用永久删除和详细编辑。
- “系统 / 软件 / 未知”是基于注册表、命令、文件路径和名称的判断结果，特殊菜单仍可能需要人工确认。
- 某些菜单修改需要刷新或重启 Windows 文件资源管理器后才能生效。

## 原项目资源与版权

原项目使用 MIT License，详见 [LICENSE](LICENSE)。原项目中的图标、语言资源和其他第三方资源继续遵循其各自的授权和署名要求。

本地改进记录见 [OPTIMIZATION-AUDIT.md](OPTIMIZATION-AUDIT.md)。
