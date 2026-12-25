# 空灵岛 · Kongling

一只寄送光种的兔子、一架叶片风筝和六座浮岛。沿着风车旁的小径出发，飞到高处的日晷台，也可以在落樱汀坐下听风。没有战斗、体力倒计时或坠落惩罚。

这是一个 PC 原型。Unity 版支持单机和双人局域网同行，另有使用相同模型的浏览器单机预览。

## 从源码运行

使用 Unity 6000.7.0f1 和 Blender 5.3。Unity 使用内置渲染管线和传统输入接口。仓库仅包含源码、配置和美术生成脚本，首次使用需生成资源。

1. 在 Unity Hub 添加仓库根目录，打开工程，等待编译完成。
2. 在顶部菜单点击 **Kongling → Generate with Blender**，选择 Blender 安装目录下的 `blender.exe`。等待 Console 提示生成完成。
3. 选择 **Kongling → Open Meadow** 打开 `Assets/Scenes/Meadow.unity`，按 Play。在运行时创建地形、角色、天空、光种和界面，编辑状态下场景只有入口对象。
4. 需要 Windows 程序时，安装 Windows Build Support (Mono)，选择 **Kongling → Build Windows**。程序位于 `Build/Windows/Kongling.exe`。分发时请保留整个 Windows 文件夹。

也可在工程根目录用命令行生成模型。如果 Blender 没有加入 PATH，请将 blender 换成安装路径。

```powershell
blender -b --factory-startup --python-exit-code 1 --python Blender/create.py
```

运行脚本会重写 `Blender/Meadow.blend`、`Assets/Resources/Meadow.bytes` 和 `Assets/Resources/Isles.json`。手工修改前请先另存副本。只在后台空白会话里运行生成脚本。

## 浏览器单人预览

先完成模型生成，再使用 Python 3 运行以下命令。生成的单文件包含全部几何数据，可用支持 WebGL 2 和 DecompressionStream 的桌面浏览器离线打开。

```powershell
python Preview/build.py
```

双击根目录生成的 `Kongling.html`。预览版与 Unity 版分别存档，界面和光照略有差异。

## 操作

| 输入 | 动作 |
| --- | --- |
| WASD | 相对镜头移动 |
| 鼠标拖动或方向键 | 转动镜头 |
| 鼠标滚轮 | 拉近或拉远 |
| 按住空格，松开 | 上升，然后滑翔 |
| Shift | 快速下降 |
| E | 摇铃问候 |
| F | 坐下或起身 |
| R | 回到最近落脚的岛 |
| H / Tab | 隐藏界面 / 查看操作 |
| Esc | 菜单、声音、返回起点和 Unity 联机 |

每座岛有三颗光种，靠近即可拾取并保存。飞出边界或落入低云会被送回最近一次落地的岛。

## 双人局域网

双方使用同一版 Unity 游戏。房主按 Esc 创建双人房间，旅伴输入菜单显示的局域网 IPv4 地址并加入。本机双开可用 127.0.0.1。房主使用 UDP 42186，默认单机时不监听端口。

移动、飞行、坐下和铃声会同步。两人的光种进度会取并集，写入双方本地存档。访客掉线后回到单机，房主继续等待。只在可信的本地网络使用，原型没有账号验证、公网匹配或中继服务。

## 工程结构

- `Blender/create.py` 构造角色、建筑、树木和风筝，并导出带顶点颜色的网格。
- `Blender/world.py` 生成六座岛的地表、植被、云层、建筑位置和光种坐标。
- `Assets/Scripts/Meadow.cs` 读取资源，创建场景并驱动风车、飞鸟与角色动画。
- `Assets/Scripts/IslandGame.cs` 管理控制、镜头、收集、存档、环境声与菜单。
- `Assets/Scripts/BreezeRoom.cs` 实现双人房间和状态同步。
- `Preview/` 提供 WebGL 2 预览源码与离线打包脚本。
