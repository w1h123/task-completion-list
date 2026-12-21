# 任务完成清单

<img src="assets/icon.png" width="88" alt="任务完成清单图标">

一个放在 Windows 桌面上的极简任务记录小工具，应用里叫「划掉」：记录接下来要做的事，标好优先级，每完成一件，就右键把它划掉。

## 下载使用

前往 **[Releases](https://github.com/w1h123/task-completion-list/releases/latest)** 下载 `HuaDiao.exe` 即可（应用内叫「划掉」）。

- 双击运行，无需安装，无需联网，不需要管理员权限。
- 适用于 Windows 10 / 11（使用系统自带的 .NET Framework 4.x）。
- 如果首次运行出现 Windows SmartScreen 提示，点击「更多信息」→「仍要运行」即可。
- 所有任务只保存在你自己的电脑上，不会上传到任何服务器。

## 功能

- 记录任务，选择 **高 / 中 / 低** 优先级，按 `Enter` 或点「添加」。
- 右键任意任务：
  - **标记为完成**：任务条会从左上到右下画上一道斜杠，然后归入已完成；
  - **恢复为未完成**：把已完成任务放回待办；
  - **优先级**：随时改成高 / 中 / 低；
  - **删除任务**：删除后 6 秒内可以点底部提示条上的「撤销」。
- 用列表上方的 **全部 / 待办 / 已完成** 切换筛选，右上角进度环显示完成进度。
- 待办按「高 → 中 → 低」排序，同优先级内新任务在前；已完成按完成时间倒序排列。
- 鼠标停在过长的标题上约半秒，会显示完整内容。
- 自动记住窗口位置，窗口大小会适应当前屏幕和缩放比例。

## 使用说明

1. 在顶部输入框写下任务，选好优先级，按 `Enter` 或点击「添加」。
2. 添加后输入框保持焦点，可以连续录入。
3. 输入框内按 `Esc` 清空正在输入的文字。使用中文输入法时，先在候选框选好字上屏再按 `Enter`；拼音拼写过程中按 `Enter` 只会关闭候选框，不会误提交。
4. 右键任务即可完成、恢复、调整优先级或删除。

## 数据保存

任务数据只保存在本机：

```text
%LOCALAPPDATA%\HuaDiao\tasks.json
```

每次添加、完成、恢复、调优先级或删除都会立即自动保存。备份时复制这个文件即可。若文件意外损坏，程序会把它改名备份为 `tasks.corrupt-日期-时间.json` 并以空列表启动。

## 从源码编译

项目只用 Windows 自带的 .NET Framework 4.x 编译器（`csc.exe`）和 WinForms，没有任何第三方依赖。在 Windows 上打开 PowerShell，进入项目目录后运行：

```powershell
.\build.ps1
```

生成结果位于 `build\划掉.exe`。源码在 `src\`，图标由 `tools\IconGen.cs` 生成并嵌入。

### 项目结构

```text
src/                 应用源码（C# / WinForms）
  Program.cs         入口与单实例控制
  MainForm.cs        主窗口交互与数据操作
  MainForm.Paint.cs  界面绘制与动画
  PlaceholderTextBox.cs  带占位提示的输入框
  TaskMenu.cs        自绘右键菜单
  Models.cs          任务模型、状态与本地存储
  Ui.cs              配色、绘图辅助与窗口圆角
assets/              图标与清单文件
tools/IconGen.cs     生成应用图标的辅助程序
build.ps1            一键编译脚本
```

## 开源协议

[MIT License](LICENSE)