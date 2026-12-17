# NaiwaPet · 奶蛙桌宠

Windows 桌宠实验。双击正在散步的桌宠，它会追逐真实的桌面图标，回到地堡后逐个吸入，鼓起肚子，再把图标逐个排回屏幕左侧。平时可以看它跳跃、飞行、奔跑和爬行。

**本仓库提供程序源码和程序绘制的绿色示例角色。** 演示视频中的奶蛙图集、笑声和壁纸未随仓库分发。默认构建使用示例图和提示音。自备素材请看 [素材说明](assets/README.md)。

## 本地构建

使用 Windows 10/11 x64 和 .NET Framework 4.x。下载源码 ZIP 并解压，在包含 build.ps1 的目录打开 PowerShell，执行

```powershell
.\build.ps1
```

构建脚本调用系统自带的 64 位 C# 编译器，输出到 bin 目录。两个程序请放在一起。

- **NaiwaPet-Jump.exe** 启动日常桌宠。双击触发吃图标，右键打开菜单。动画中可按 Esc 取消。
- **Naiwa-Desktop.exe** 启动录屏演示。会临时更换壁纸并将部分图标移出可见区域，正常结束时尝试还原。若演示中断，请重新运行该程序检查恢复情况。

## 使用前请留意

程序通过 Windows Explorer 调整图标坐标，不移动图标对应的磁盘文件。日常模式完成后会改变排列。建议先截屏记录原布局，在单显示器上关闭桌面的自动排列图标后试用。运行时请勿切换分辨率或重启资源管理器。

布局记录保存在 `%LOCALAPPDATA%` 下的 IconParade.layout、NaiwaRealDemo.layout 和 NaiwaRecordingTour.layout 等文件中，可能含有个人文件路径。请勿公开这些文件。录屏前也请检查桌面文件名。

## 致谢与许可

[演示创意参考](https://www.bilibili.com/video/BV1rPUNzREKW/) · [奶蛙素材参考](https://github.com/lin-alg/NaiLoong)

本仓库的代码和示例生成器采用 [MIT 许可证](LICENSE)。自行添加的素材请遵守各自的授权条件。
