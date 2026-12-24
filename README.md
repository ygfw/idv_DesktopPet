# idv_DesktopPet

一个可以换模型的桌面宠物。拖动、点击打招呼、抚摸、待机动作、待办提醒和闲聊都在程序里。

仓库中的 DesktopPet 为通用版源码，Release 提供独立的分享版安装包。换模型时请只放入你有权使用的模型。

## 最新分享版 1.8.33

[下载 Windows 安装包（卢卡、赫南多和艾格）](https://github.com/ygfw/idv_DesktopPet/raw/refs/heads/main/Release/LucaPet-Share-1.8.33-Setup.exe)

- 在聊天里输入「明天我要提交报告，让小王提供材料」，可在本机拆成个人待办和协作追踪，核对后一起保存。追踪默认每天提醒，不会给对方发消息。
- 在沉浸主菜单按 F8 或点击人物可切换三种配色。优化了桌宠跟随鼠标转头时的动作过渡。
- 在右键菜单里切换到沉浸菜单，即可看到星空主题。角色会呼吸、轻轻歪头和眨眼，行星与四角星随背景漂移。动画使用程序内分层绘制。
- 沉浸菜单的七个功能页在同一窗口中切换，可用滚轮或方向键选择，按 Enter 确认、Esc 返回。点击右上角全屏按钮或按 F11 可切换全屏和窗口模式。
- 卢卡的六个个性动作按模型臂长计算肘部位置，手腕可独立转动，拍照道具跟随双手。
- 卢卡欢呼时先单手小跳，再双手举高起跳，落地后转身直臂摆动。
- 右键「动作 → 个性动作」可播放欢呼、起舞、拍照、飞吻、呼喊和跳跃。拍照仅展示动画，不截屏。
- 在「动作」菜单顶部可播放角色专属待机。卢卡端详掌心，赫南多抚胸行礼，艾格轻扶帽檐。开启自主行为后，角色在空闲时也会自行播放。
- 右键「动作」可选择待机时环顾、轻摆双臂、点头同意、摇头婉拒和欠身致意。手动动作支持四档速度，本次运行有效。
- 摸头结束后小跳，落地后弯肘摆胯三轮，配合爱心特效。哭泣时低头轻颤，双手自然垂下，自动恢复待机。
- 艾格「交响挽歌」增加持板站姿和专属待机「浮空谢幕」。摘帽后的发顶为重建效果。卢卡「放映厅」暂未包含独立紫光特效。
- 共 15 套外观。右键打开「切换角色与皮肤」，可选择卢卡的「放映厅」「赛车机师」、赫南多的「破晓」和艾格的「交响挽歌」。
- 右键打开工作回顾，按日或周汇总当前保存的完成记录和成果，支持复制、编辑和导出 Markdown。到期的跟踪项可以稍后 10 分钟提醒。完成人工编辑后请先导出。报告不包含附件字段。新功能无需联网。
- 支持跨天待办、成果记录、工作跟踪和「我自己」快捷选择。
- 分享版使用独立目录 LucaPetShare18，不会自动导入其他版本的待办或密钥。更新本系列前请先退出。
- DeepSeek 需要自行配置密钥。AI 对话和任务助手会向 DeepSeek 发送相关输入，自动互动可选，可能产生费用。
- 安装包未签名。SHA-256 为 `3E3D6321A0FBA875EA9465BB188C37F0803E051B5CD0DD71DBBD3BE0ADFB267F`。

## 历史安装包

| 文件 | 说明 |
|---|---|
| [Hernando-1.7.1-Setup.exe](Release/Hernando-1.7.1-Setup.exe) | 赫南多 1.7.1 |
| [LucaPet-Share-1.7.1-Setup.exe](Release/LucaPet-Share-1.7.1-Setup.exe) | 卢卡分享版 1.7.1 |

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
