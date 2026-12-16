# idv_DesktopPet

一个可以换模型的桌面宠物。拖动、点击打招呼、抚摸、待机动作、待办提醒和闲聊都在程序里。

这个仓库只有代码和一个方块占位模型。角色模型、贴图、安装包和本机记忆都不在这里。请只放入你有权使用的模型。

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
