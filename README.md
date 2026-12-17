# idv_DesktopPet

一个可以换模型的桌面宠物。拖动、点击打招呼、抚摸、待机动作、待办提醒和闲聊都在程序里。

源码在 `DesktopPet`，带角色的安装包在 `Release`。AI 功能按下方说明发送数据，默认不自动联网。换模型时请只放入你有权使用的模型。

## 1.8 工作空间预览

请先退出旧版再启动新版。沿用本机 XML，首次读取旧存档时保留 memory.xml.pre18，保存后使用版本 2。旧程序无法读取新版存档。回退前请先备份新版存档，恢复 pre18 副本会失去升级后的修改。

- 今日列表显示之前未完成的任务。历史日期按原定日期查看当前记录，不是每日快照。早 7 点到晚 11 点每天最多一次托盘汇总，专注时延后。Windows 通知设置可能影响提示。
- 点「成果」添加记录、网址或文件路径。附件不复制。AI 总结确认后发送最近十条正文，结果填入编辑框，需手动保存。
- 右键打开「工作跟踪」，按负责人和任务分别计时。点击「已跟进」重启提醒周期，「换任务」确认后归档原项。AI 填写仅发送工作内容框，确认后再开始跟踪。
- 在 DesktopPet 目录运行 ./test-workspace.ps1 验证升级、计时和日期规则。

## 开发分支的智能助手

旧安装包不含以下功能。编译新版后右键打开「智能设置」，填写 DeepSeek 密钥。密钥用 Windows 当前用户 DPAPI 保护，测试连接只请求模型列表。聊天和自动反馈使用 deepseek-flash，消耗账户额度。

- 右键「和卢卡聊天 · AI 待办」可切换模式。聊天发送本次输入和最近三轮对话，关闭窗口即清空。长期记忆只保存手动填写的文字，勾选后才随自由对话发送。清空并保存可移除当前偏好。偏好保存在本地 memory.xml，备份可能保留旧值，请勿填写敏感信息。
- 待办模式只发送本次输入和本地时间。生成步骤后点「填入待办编辑器」，核对日期、时间，最后手动保存。已有编辑内容不会被覆盖。
- 智能设置中的互动反馈和自主思考默认关闭。开启后分别最多每 45 秒和 30 分钟发送一次事件类型及六项角色数值。专注、提醒和关闭闲聊时暂停，自动请求失败保留本地行为。
- 通用版读取 IdvDesktopPet 目录。开发者可在 DesktopPet 下运行 `./build.ps1 -LucaPreview` 使用仓库外的旧版双网格 src/luca.bin，输出 build/LucaAI，沿用 LucaPreview 目录。两者的配置都位于 Windows 本地应用数据目录。

## 直接下载安装包

| 文件 | 说明 |
|---|---|
| [Hernando-1.7.1-Setup.exe](Release/Hernando-1.7.1-Setup.exe) | 赫南多 1.7.1 |
| [LucaPet-Share-1.7.1-Setup.exe](Release/LucaPet-Share-1.7.1-Setup.exe) | 卢卡分享版 1.7.1 |
| [LucaPet-Private-1.7.1-Setup.exe](Release/LucaPet-Private-1.7.1-Setup.exe) | 卢卡自用版 1.7.1 |

## 换成自己的模型

1. 准备一个带骨骼的 `.glb`。Blender 导出时选择 glTF Binary，并包含骨骼。
2. 骨骼使用 Mixamo 这一套名字即可：`Hips`、`Spine`、`Head`、`LeftArm`、`LeftForeArm`、`RightArm`、`RightForeArm`、`LeftUpLeg`、`LeftLeg`、`RightUpLeg`、`RightLeg`。手和脚可以没有，程序会让它们跟着前臂和小腿。
3. 把文件放到 `DesktopPet` 目录，然后在该目录执行：

```powershell
py -3 import_model.py 你的模型.glb
.\build.ps1
.\build\DesktopPet.exe
```

导入会覆盖 `DesktopPet\model\model.bin`。之后只要替换这个文件并重新运行 `build.ps1`，待办、闲聊、动作和抚摸都会沿用。

窗口上的名字在 `DesktopPet\src\Brand.cs` 的 `Name`。默认是「桌宠」。

## 不换模型时

`model\model.bin` 是一个方块人，用来直接看到上述功能。运行：

```powershell
cd DesktopPet
.\build.ps1
.\build\DesktopPet.exe
```

需要 Windows 自带的 .NET Framework 4。导入 glb 需要 Python 3，不需要安装其他库。

待办和闲聊存在本机 `%LOCALAPPDATA%\IdvDesktopPet\memory.xml`，不会写进仓库。
