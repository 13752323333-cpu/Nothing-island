# 铃兰与花楸 · 第十九版

第十九版按正面和侧面的轮廓分别调整肩背、腰身、上下臂、大腿和小腿。手掌连同指节围绕腕部转动，踝关节以下保留原有尺寸。两人的虹膜都带有深色外圈，铃兰的瞳色偏柔和的橄榄绿，花楸的偏嫩叶绿。两人的上下眼睑在外眼角共用一圈顶点，睫毛根部略深，末端过渡到栗棕色。选角、入岛和换装共用同一套角色资源。

## 查看模型

如果拿到的是完整资源包，先全部解压，再双击 `Review.html`。默认并排显示两位角色的正脸。「眼睛」使用同一机位单独渲染眼角、眼睑与虹膜，「身形」显示保留打底的全身。也可以点击「掌心」「手背」「脚背」「斜侧」「足弓」或「足底」。在任一人物的图片上左右拖动，两人同步显示实体与四边面。需要看关节过渡时，在下方打开录像，用「上一帧」「下一帧」停在相邻姿势。原图链接可单独放大查看。

要自由旋转角色，直接打开 `Viewer.html`。模型和贴图都在文件内，需要支持 WebGL 2 的浏览器。点击角色名可单人查看。选择「手部」后点「掌心」或「手背」，选择「足部」后点「足弓」或「足底」。拖动旋转，滚轮缩放，按住 Shift 拖动平移。再次点当前特写按钮回到全身。近景取自原模型的三角面。网格开关显示实时三角面，`Details.png` 显示 Blender 四边面。

| 文件 | 用途 |
| --- | --- |
| `Eyes.png` | Unity 内两人的眼部对照。待机时睁眼、半眨、闭眼与重新睁眼后的斜侧面 |
| `Details.png` | 两人的掌心、手背、指甲、脚背、足弓、足底和布线 |
| `Motion.png` 与 `Details.mp4` | Unity 角色的手脚近景。16 秒录像将同一时刻的手、全身和脚并排放置 |
| `Foundation.png` 与 `Wardrobe.png` | 身体四视图与 Unity 的打底、上装、下装和整套效果 |
| `Comparison.png` 与 `Player.png` | 肖像、线框、Unity 正面与斜侧面 |
| `Flight.png`、`Glide.mp4`、`Gestures.mp4` | 飞行角度、18 秒滑行及表情、48 秒双人待机与动作过渡 |
| `Game.png`、`GameDetail.png` 与 `Entrance.mp4` | 可选的 Windows 客户端实拍，包含选角、实际跟随视角和移动镜头拍摄的近景 |
| `Island.mp4` | 可选的局内录像，近景检查手势、脚尖、足弓和悬浮高度 |
| `Travelers.png` 与 `Travelers.blend` | 角色合影及可编辑场景 |
| `Turn.mp4` 与 `Turn.blend` | 双人转台，每秒 24 帧，输出 1–192 帧，第 193 帧是循环端点 |

每个角色文件夹中有带骨骼的完整 Blender 工程、FBX、GLB 和分视角图片。完整 FBX 和 GLB 内嵌图像。Blender 工程还保留细分、头发细丝和高精度材质。Blender 影棚和岛上的环境光会改变颜色与透明效果。`Player.png`、`Motion.png` 和三段 Unity 动作录像使用游戏的网格、骨骼、材质和动作程序，机位专为观察动作设置。

## 骨骼和服装

| 角色 | 全套基础三角面 | 独立上装 | 独立下装 |
| --- | ---: | --- | --- |
| 铃兰 Muguet | 228,500 | 象牙色花瓣上衣、金色花心 | 层叠花裙 |
| 花楸 Rowan | 183,514 | 叶领短衫、交叉系带 | 鼠尾草绿短裤 |

两人各有一副 66 骨骼骨架、7 个蒙皮对象、6 种材质。颈部以下的基础身体是连续封闭的 9,128 个四边面，保留不透明打底和赤足。掌部、虎口、指间、踝部和足弓均为连续曲面。指甲、趾甲与末节同步。四指各有三节，拇指有两节，前脚掌和五趾可以分别控制。翅膀与上下装可独立显示。

游戏从 `Assets/Resources/Travelers/<角色名>/` 加载以下文件。打包时传入 `--game` 可在本地交付包的 `Unity/Travelers/` 目录取得同一套资源。

- `Figure.fbx` 包含脸、眼、发、身体和翅膀。`Top.fbx`、`Bottom.fbx` 各含一个独立蒙皮网格和参考骨架。角色在运行时只创建一套活动骨架。
- `Face.png`、`Iris.png`、`Hair.png`、`Body.png` 和 `Wing.png` 是分离的颜色贴图。身体、上下装共用一张 4096 像素的图集。指甲和指缝分配了更多贴图空间。
- `Blink` 需要在脸和眼上同步设置。嘴角用 `Open smile`，侧视用 `Side glance`。游戏还提供 `Curious`、`Other glance` 以及铃兰的 `Gather locks`。
- 身体和合身短裤使用 `Seated hips` 修正坐姿。两款上衣使用 `Lap fold`，花裙还用 `Half fold` 处理屈膝途中的布料。起飞、收腿与着地时裙瓣随膝部抬起，换装时保持这一姿势。短裤后缝留有独立的活动余量。形态键保留在独立的服装网格中。

### 换装接口

在同一角色的参考骨架上编辑服装。上装或下装预制体只带一个名为 `Top` 或 `Bottom` 的蒙皮对象和一个材质槽。保留根骨、全部骨名与绑定矩阵。骨骼顺序可变。新衣服使用单独的 UV 时传入对应材质。`TryEquip` 先校验替换件，失败时保留当前服装。需要折叠的衣物可带上面的同名形态键。

```csharp
TravelerWardrobe wardrobe = spirit.Wardrobe;
bool changed = wardrobe.TryEquip(TravelerSlot.Top, newTopPrefab, newTopMaterial);
wardrobe.SetVisible(TravelerSlot.Bottom, false);
wardrobe.SetVisible(TravelerSlot.Bottom, true);
wardrobe.Restore(TravelerSlot.Top);
```

接口作用于当前角色实例。预览器的上装、下装开关供检查使用。游戏中的选择页记住角色，临时替换件不写入存档。角色选择、岛上角色与倒影共用 `TravelerRig`。地面移动持续低悬，同一条腿保持在前。转弯和加速驱动眼神、眉毛、微笑、翼振和指尖。通过 `Spirit.Cue` 可以触发侧耳、接光、舒展、逐叶、仰望和致意。

## 从主工程复现

在 `Kongling` 根目录运行以下 PowerShell 命令。需要 Blender 5.3、Python 和 Windows PowerShell。没有兼容显卡时可去掉 `--optix`。快速试形时用 `--draft --save --skip-render` 代替 `--final --glb`。重新生成会更新指定目录内同名文件。

```powershell
$out='Build/Travelers19'
$views='StudyFront,StudyTurn,StudySide,FullTurn,FullFront,FullProfile,FullBack,FullRear,BaseFront,BaseTurn,BaseProfile,BaseBack,Feet,Hand,Costume,FootSide,StudyBack'
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- "$out/Muguet" --optix --final --glb --views $views
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- "$out/Rowan" --male --optix --final --glb --views $views
$female="$out/Muguet/Muguet-Full.blend"
$male="$out/Rowan/Rowan-Full.blend"
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_details.py -- $female $male --optix
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_studio.py -- $out --optix
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_turn.py -- $out --optix --review --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_viewer.py -- $out
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- $female $male "$out/Travelers.blend" "$out/Turn.blend" --glb --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_game.py -- $out Assets/Resources/Travelers
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- "$out/Muguet/Muguet-Full.fbx" "$out/Rowan/Rowan-Full.fbx" --game=Assets/Resources/Travelers
./Blender/TravelerSheet.ps1 -Directory $out
python Blender/package_travelers.py $out --players Blender/Player --zip --game Assets/Resources/Travelers
```

## 游戏验证与录像

上述 `--game=` 校验会重新读入完整 FBX 和三份游戏分件，逐一比对顶点、面、UV、骨骼绑定、手脚权重及五张 GLB 颜色贴图。校验程序在两边的上下眼睑交会处分别检查连续性，并且对两种三角剖分各采样 101 个眨眼位置。对每个 Blender 源文件还会分别以线性蒙皮、双四元数蒙皮检查 36°、54°、60° 下的脚跟轮廓、脚尖行程和自相交。在 Unity 编辑模式的 **Kongling → Player** 菜单中继续验证。

1. **Verify both hovering travelers** 检查资源、服装替换与恢复、表情、手势中断、游泳和 30、60、120 帧下的漂浮及飞行。
2. **Sample hands and feet** 记录每人 196 个 Unity 蒙皮结果，包含绑定姿势、六种待机、转弯、飞行、挥手、坐下、游泳和剧情动作。下方验证命令会在三角面上重建接缝邻接关系，排除有意嵌入的甲面，检测躯干、四肢及手脚连续网格的自相交。
3. **Render Three Views** 输出全身、表情、手脚和换装对照图。**Render hand and foot sequence**、**Render hover sequence**、**Render gesture sequence** 分别输出 384、432 和 1,152 张画面。录像使用每秒 24 帧，分辨率为 1920 × 1080。
4. 在完成上述步骤后执行下列命令。打包脚本只读取指定文件，排除缓存、存档和原始参考图。

```powershell
$out='Build/Travelers19'
$check=(Get-ChildItem Build/Checks/Limbs-* -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- "$check/Muguet.limbs" "$check/Rowan.limbs"
$shots=Get-ChildItem Build/Photos/Travelers-* -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Rowan-GreetingHand.png') } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
./Blender/TravelerSheet.ps1 -Directory $out -FlightDirectory $shots.FullName
foreach ($pair in @(@('Details','Details'),@('Hover','Glide'),@('Gestures','Gestures'))) {
    $frames=Get-ChildItem "Build/Photos/$($pair[0])-*" -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_reel.py -- $frames.FullName "$out/$($pair[1]).mp4"
}
python Blender/package_travelers.py $out --zip --motion --game Assets/Resources/Travelers
```

可选的实机对照模式接受两套 16:9 截图。将 `Selection.png`、`OnIsland.png`、`Portrait.png`、`Skim.png`、`Knuckles.png`、`Ground.png`、`Arch.png` 分别放入 `$out/Game/Muguet` 和 `$out/Game/Rowan`，执行 `./Blender/TravelerSheet.ps1 -Directory $out -Sheet Client`。选角页和移动画面保留全幅，其他栏从中心取景。带有选角录像时可在本地归档命令中加上 `--client`。同时传入 `--motion --client` 会生成离线对照页 `Review.html` 并放入包中。另有每秒 24 帧的岛上移动实拍时，命名为 `Island.mp4`，放在输出根目录并加上 `--island`。

用 **Kongling → Build Windows** 生成 `Build/Windows/Kongling.exe`。启动后点选角色，或用左右键、A、D、Tab 切换，再按回车或空格确认。选择角色不会清除旅程进度。
