# idv_DesktopPet

一个可以换模型的桌面宠物。拖动、点击打招呼、抚摸、待机动作、待办提醒和闲聊都在程序里。

仓库中的 DesktopPet 为通用版源码，Release 提供独立的分享版安装包。换模型时请只放入你有权使用的模型。

## 最新分享版 1.8.5

[下载 Windows 安装包（卢卡与赫南多）](https://github.com/ygfw/idv_DesktopPet/raw/refs/heads/main/Release/LucaPet-Share-1.8.5-Setup.exe)

- 9 套外观，新增蛭、灵犀妙探和 Rice，不含两位角色的原皮，退出后重新启动可恢复上次保存的桌面位置。
- 支持跨天待办、成果记录、工作跟踪和「我自己」快捷选择。
- 分享版使用独立目录 LucaPetShare18，不会自动导入其他版本的待办或密钥。更新本系列前请先退出。
- DeepSeek 需要自行配置密钥。AI 对话和任务助手会向 DeepSeek 发送相关输入，自动互动可选，可能产生费用。
- 安装包未签名。SHA-256 为 `B5E932DBA08036E14B121323B306B704D2E3D687F0A7FEC5C1923BC7537939C0`。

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
