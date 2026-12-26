# 空灵岛 · Kongling

## 第三声

有些话没来得及说完。潮水把那一刻人们手边的东西带到雾里。一只茶杯搁在一本旧书上，一截红绳缠住了船锚。日子久了，海上长出了岛。

你在树根桥上醒来，记得雨落在手心的感觉，却想不起自己的名字。雾里有人问你，听得见吗？试着按 E 回答，听听自己发出的声音。

那阵风叫峰。它带着一封没有地址的信，信封上只画了一扇歪歪的小门。你们结伴走过群岛。峰讲起陌生人的往事，你却偶尔能猜到下一句。

岛面记得那天发生的事，水下藏着当时没说出口的话，云上飘着后来才敢做的梦。旧物可以按任意顺序倾听。看着一件旧物稍作停留，峰就会开口。按 E 可以重听。有时，隔着一片海遇见的两样东西，恰好讲完同一个人的故事。

在 Unity 版中，听完不同的故事会逐渐拼出信的来历。故事进度保存在本机，和双人共享的光种分开。Esc 菜单可以切换旁白、仅字幕或关闭。Windows 版使用本机的中文惠惠语音，无法使用时会保留字幕。

## 把雨还给海

树根桥下有几滴黑雨，正往天上落。游到深潭中央，按住 Shift 下潜。水下有七句话，每一句都断在半截。按住 Tab 查看风的手记，数字键 1 到 7 翻看各海，左右方向键回看峰的话，J 开关方向指引。

七片海可以自由探索。记得回访雾杉岛的旧门，也留心落泉岛南面的云层。详见[主线全文与游玩说明（含结局）](RainStory.md)。

## 漫游

旅程从雾杉岛开始。按住 Tab 可以查看七座岛、自己的位置和视野方向。原有六座森林岛各有三颗光种，西侧的藏潮岛没有收集要求。按 C 进入代表自由的云海，在地面的深潭中按住 Shift 进入每座岛的水下故事。详见[云海与潜水指南](CloudFlight.md)。

## 七座岛

| 岛屿 | 环境 | 岛上 | 水下 |
| --- | --- | --- | --- |
| 雾杉岛 | 笔直的杉木与湿苔，冷光穿过晨雾 | 等待 | 害怕 |
| 白桦岛 | 白色树皮、金黄落叶与浅溪 | 回忆 | 遗憾 |
| 榕树岛 | 落地的气根和温暖湿润的泥土 | 思念 | 思念 |
| 樱雨岛 | 老樱树、湿石阶和映着灰粉天空的水洼 | 告别 | 释怀 |
| 红杉岛 | 巨大树干、蕨丛与林间斜光 | 陪伴 | 期待 |
| 枯海岛 | 月下的枯树，浅水一直延伸到远处 | 自我 | 孤独 |
| 藏潮岛 | 垂柳环绕苇间潭，海草遮住一扇门 | 秘密 | 秘密 |

原有六岛的林相、声音和水中倒影在 Unity 主工程中实现。离线网页仍使用简化场景。存档保留原有的岛屿顺序和 18 个光种编号。

这是一个 PC 原型。Unity 版支持单机和双人局域网同行，另有使用简化角色和场景的浏览器单机预览。

## 群岛与细节

七座岛共用一个三维场景。原有六座岛的半径和岛心间距按 √10 倍缩放，可探索圆盘的水平面积为初版的 10 倍，精灵和草木保持原尺寸。雾杉岛半径约 79.06，岛上有溪水、三级瀑布、可穿行的树根桥和小动物。转动镜头或移动即可离开开场构图。按 R 可重置所在岛的落脚点。

远岛保留地形、建筑和简化树冠。落地后启用所在岛的草地、菌丛和动物，细节随距离切换。离岛或飞到离地 16 个单位以上时回收近景，飞近下一座岛时重新显示。基础网格仍共用同一份资源包。

## 从源码运行

使用 Unity 6000.7.0f1、内置渲染管线和传统输入接口。仓库已包含可运行的群岛、角色和森林资源。首次打开时只需添加这一个 Unity 工程。

1. 在 Unity Hub 添加仓库根目录，打开工程，等待编译完成。
2. 选择 **Kongling → Open Meadow** 打开 `Assets/Scenes/Meadow.unity`，按 Play。在运行时创建地形、角色、天空、光种和界面，编辑状态下场景只有入口对象。
3. 需要 Windows 程序时，安装 Windows Build Support (Mono)，选择 **Kongling → Build Windows**。程序位于 `Build/Windows/Kongling.exe`。分发时请保留整个 Windows 文件夹。

## 重新生成资源（可选）

准备 Blender 5.3 和 Node.js 22 或更高版本，确保 node 在 PATH 中。退出 Play，在 **Kongling → Generate with Blender** 中选择 `blender.exe`，或在仓库根目录运行下列命令。

```powershell
blender -b --factory-startup --python-exit-code 1 --python Blender/generate.py
```

生成脚本会重建群岛、主角及森林资源，包括 `Blender/Kongling.blend`、`Build/Lumen/Petal.blend`、`Assets/Resources` 中的 Meadow、Isles、LumenSkin、LumenMotion 和 OldElder 的网格与贴图。手工修改前请先另存副本。只在后台空白会话里运行生成脚本。

地图使用 gzip 无损压缩，Unity 加载器和离线生成工具也能读取早期的未压缩文件。雾杉岛 155 棵古树共用九套树形，每套有三级细节。树冠和枝梢分别读取 `Canopy.png` 和 `Sprigs.png`，RGB 通道依次存储叶色明暗、折面与叶脉、镂空覆盖度。它们必须按线性数据导入。只重做贴图可运行 `node Blender/bark.cjs`。

六岛分别使用自己的雾色、日光方向和透光强度。树冠镂空与软阴影叠加在林地和桥面上，风会轻轻移动地上的亮斑。贴地萤火和空中的飞虫按岛内坐标生成，只绘制附近一圈。进入深水后切换为气泡。调节地面反光与斑驳度可修改 `Painted.shader` 中的 `GroundLight`，调节萤火和斜光可修改 `WoodLife.cs` 中的 `Fireflies` 和 `Shafts`。两处的透光区域共用 8 米间距和同一组偏移参数。

白桦、榕树、老樱、红杉和枯木各有六种近景树形。树根、分枝与林下植物的网格由 `IslandWoods.cs` 与 `WoodlandForms.cs` 在启动时生成，远处改用简化树形。樱雨岛只有水中的倒影会开花。

雾杉岛远景由三维树木、天空渐变和距离雾构成。根桥和溪岸使用可选的局部纹理 `Assets/Resources/Grove/Roots.png`。场景不再投影整幅森林图或叠加镜头前的叶片。

在编辑模式打开 `Assets/Scenes/Meadow.unity`，选择 **Kongling → Check Forest**。检查会在临时场景中验证近远景网格、萤火分层、林间光束和离岛后的光照恢复，并把六座岛的画面存入 `Build/Photos/Forest-*`。

在编辑器中进入单机 Play 后，选择 **Kongling → Check Islands** 可检查岛屿间隔、面积、18 颗光种、桥面高度与近景回收。该检查不会更改存档。

## 单独预览精灵

游戏和展示模型共用 21 个关节，包含眼睛、闭眼时的眼睑和微笑三个独立控制点。Unity 从 `LumenSkin.bytes` 加载一体蒙皮和服饰。LumenIvory、LumenVeil 和 LumenFace 分别处理衣装与身体、透明叶翼和头部。面部用镜头左前上方的中性柔光，耳朵和发束保留原先的轮廓光。Opal 顶点色只保留脸颊和鼻尖的红润、金绿色虹膜和瞳孔渐变。导出到 Unity 的不透明头部用顶点 Alpha 区分面部皮肤（0）和其他部位（255）。在项目根目录运行 `blender -b Blender/Player/Petal.blend -P Blender/neutral_portraits.py -- Build/Portrait 1800` 可用白色面光源和中性灰背景渲染同帧的 0°、45° 和 90° 特写。编辑模式下选择 **Kongling → Player → Render Three Views** 可验证绑定、急停回摆、脚底漂移、起降缓冲、坐姿和动作变形，并在 `Build/Photos` 下生成正面、侧面、背面、面部、伸手、抱膝和滑翔七张正交截图，一张八帧侧面动作表，以及同帧的正面、42° 和 90° 三张头部特写。

`Blender/Player` 保存本版的 .blend 和 .glb。Unity 根据 `LumenMotion.bytes` 分别驱动 60 组发束、2 片刺绣披肩、50 片裙摆和 4 片叶翼。起坐时在两套同拓扑裙摆之间连续变形，平时只绘制一层。风力与林中安静状态同步。每束使用两个受限的阻尼弹簧，根部固定，末端响应重力、转身、气流和运动惯性。每个玩家独立模拟，传送或长时间暂停后重置。Unity 根据原有输入和动作状态控制侧头、眨眼、微笑、迈步、伸手、飞行、游泳和抱膝时的闭眼休息。角色按包含发顶在内的四头身塑形。步态由实际位移驱动，支撑脚通过两段逆向运动学贴地。起步、伸手、起飞和起坐的过渡分别为 0.18、0.21、0.22 和 0.25 秒。起跳蓄力和落地屈膝只改变渲染姿势，上下翼各自延迟弯曲。GLB 含四秒悬浮循环，Blender 另在第 105 至 112 帧保留四个步态、伸手、起飞、滑翔和抱膝姿势。

角色的长发、侧辫、花饰、披肩、靴子、袖子和叶脉由 `Blender/bells.py` 生成。袖子与短靴共用手臂和腿的骨骼。展示图用以下命令生成，最后一个参数也可改成 `face`、`body`、`back`、`walk`、`reach`、`fly` 或 `rest`。树枝、萤火虫、指尖姿势和搭在膝上的裙摆只在展示时生成，不写回模型或 Unity 场景。

```sh
blender -b Blender/Player/Petal.blend --python-exit-code 1 --python Blender/bell_portrait.py -- Build/Bells 1800 forest
```

在工程根目录运行以下命令，在 Build/Lumen 生成角色文件和展示图。打开 Petal.blend 并按空格，可查看从悬停到贴地滑行再减速的四秒循环。第二条命令将这个循环导出到 Petal.glb。

```powershell
blender -b --factory-startup --python-exit-code 1 --python Blender/portrait.py -- Build/Lumen sheet
blender -b Build/Lumen/Petal.blend --python-exit-code 1 --python Blender/interchange.py
```

## 浏览器单人预览

先完成模型生成，再使用 Python 3 运行以下命令。生成的单文件包含全部几何数据，可用支持 WebGL 2 和 DecompressionStream 的桌面浏览器离线打开。

```powershell
python Preview/build.py
```

双击根目录生成的 `Kongling-Forest.html`。预览版与 Unity 版分别存档，预览版使用简化着色，不包含手绘纹理、联机和游戏内拍照。

## 操作

| 输入 | 动作 |
| --- | --- |
| WASD | 相对镜头贴地飞行，松开后原地悬停 |
| 鼠标拖动或方向键 | 转动镜头 |
| 鼠标滚轮 | 拉近或拉远 |
| 按住空格，松开 | 上升，然后滑翔 |
| Shift | 快速下降，贴近水面时可下潜。松开慢慢浮起，空格加速上浮 |
| V | 切换远眺视角 |
| E | 摇铃问候 |
| F | 坐下或起身 |
| R | 回到最近落脚的岛 |
| F8 | Unity 无界面拍照，编辑器保存在 Build/Photos，Windows 版保存在游戏持久化目录的 Photos 文件夹 |
| H / Tab | 隐藏界面 / 按住查看所在区域的地图与操作 |
| Esc | 菜单、声音、返回起点和 Unity 联机 |

每座岛有三颗光种，靠近即可拾取并保存。飞出边界或落入低云会被送回最近一次落地的岛。

## 双人局域网

双方使用同一版 Unity 游戏。房主按 Esc 创建双人房间，旅伴输入菜单显示的局域网 IPv4 地址并加入。本机双开可用 127.0.0.1。房主使用 UDP 42186，默认单机时不监听端口。

移动、飞行、坐下和铃声会同步。两人的光种进度会取并集，写入双方本地存档。访客掉线后回到单机，房主继续等待。只在可信的本地网络使用，原型没有账号验证、公网匹配或中继服务。

## 工程结构

- `Blender/create.py` 构造基础网格、建筑和植被，并导出带顶点颜色的网格。
- `Blender/faerie.py` 提供基础曲面工具与群岛的简化角色。`Blender/petal.py` 创建游戏主角、花瓣裙和透明叶翼，`Blender/petal_rig.py` 处理蒙皮、骨骼和动态分组。
- `Blender/portrait.py` 生成独立角色及 4 秒贴地飞行循环。第 105 至 112 帧另存八个展示姿势。`Blender/interchange.py` 导出带循环动画的 GLB。
- `Blender/woodland.py` 创建林下小动物、古树和菌丛。
- `Blender/brook.py` 创建树根桥、藤蔓、水面、睡莲和瀑布。
- `Assets/Scripts/IslandDetail.cs` 根据落地点回收和复用近景对象。
- `Assets/Scripts/WoodLife.cs` 驱动小动物、萤火和林间光束。
- `Blender/world.py` 生成六座岛的地表、植被、云层、建筑位置和光种坐标。
- `Assets/Scripts/Meadow.cs` 读取资源，创建场景并驱动风车、飞鸟与角色动画。
- `Assets/Scripts/IslandGame.cs` 管理控制、镜头、收集、存档、环境声与菜单。
- `Assets/Scripts/BreezeRoom.cs` 实现双人房间和状态同步。
- `Preview/` 提供 WebGL 2 预览源码与离线打包脚本。
