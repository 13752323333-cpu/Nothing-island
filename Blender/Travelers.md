# 铃兰与花楸 · 第二十八版

这一版沿用游戏中的脸型、眼距、张嘴微笑和动作节奏。外眼角的睫毛顺着眼睑向外收尖，眨眼时随眼睑弯曲。虹膜的亮色集中在下半圈。耳廓外沿不动，内侧加了五圈网格，耳甲与耳屏之间的明暗过渡更缓。

手腕到掌根逐渐展开，拇指从虎口斜出。指背保留轻微的骨节起伏，指腹和脚趾末端更圆。预留脚跟与前脚掌的接地点，抬起足弓内侧，补齐脚踝转向脚跟的曲面。每片指甲和趾甲都沿实际皮肤三角面定位，并从落点继承骨骼权重。甲面微微隆起，边缘埋入皮肤。

角色在树根桥等有接缝的地面上站定时，脚跟、大脚趾和前掌外侧共同决定脚掌朝向。再以趾垫和前掌的高度检查局部凸起。每只脚各自适应地面，站稳后锁住落点。行走、飞行和岛民原有的动作逻辑保持不变。

## 之前的表情和动作

铃兰和花楸沿用原有的 `Open smile` 表情。入场时张嘴微笑，随后嘴唇偶尔轻轻合拢，稍停再张开。两人的动作错开 0.87 秒，每 14.6 秒有一短一长两次停顿。待机和飞行共用时间轴，切换动作时保持连贯。招手和剧情表情优先，嘴型不跟随「风」的旁白。

在 Unity 里选择 `Kongling / Player / Render smile and lip contact`，可导出两位旅人 14 秒的正面和斜侧近景，保存在 `Build/Photos/Smiles-*`。镜头跟随头部，嘴型由游戏中的表情控制器驱动。动作测试会在每秒 30、60、120 帧下检查合唇、重新张开和过渡速度，核对中间姿势的面部蒙皮。

第二十六版把飞行时的摆腿周期延长到约 3.1 秒，减小身体起伏和展臂幅度。转弯时双肘保持微屈，手腕顺着前臂移动。贴地滑行时最多保留空中摆幅的 31%。

待机动作放慢，舒展时手肘低于肩。普攻时，另一只手留在身侧平衡，出手一侧的手肘带动前臂和手掌，回收时逐渐放松。攻击和技能仍按原来的时间触发。

第二十五版更新了两位旅人的飞行、待机和攻击。飞行时双腿一起前后摆动，髋部先动，膝盖、脚踝和脚尖依次跟随。后脚稍慢，两脚始终前后错开。每次摆动约 2.6 秒，高速飞行保留 87% 的摆幅，贴地滑行最多保留 36%。

待机时，肩背随呼吸舒展，手腕随重心移动。攻击会打断待机动作。普攻时一手前推，另一手向后平衡，手腕最后收回。自由施法和战斗共用施法计时，动作不再跟随冷却时间重复抬手。

在 Unity 的 `Kongling / Player / Render idle flight and attack` 中可导出两位旅人同镜头的 18 秒动作序列。前段是待机，中段从侧面看悬停和加速，末段是普攻与四种手势。序列每秒 48 帧，保存到 `Build/Photos/Motion-*`。

第二十四版保留正面五官与微笑的位置，沿两颊到下巴局部拟合曲面。只修改皮肤的前后深度，同一顶点在所有表情中得到相同的位移。校验程序在左右各两个斜侧角度检查下眼睑至下巴之间的轮廓。

第二十三版重新拟合了两人的上唇与面颊。弧线从唇峰向两侧逐渐放缓，嘴角的颜色和阴影也随之淡出。导出 Unity 分件时，沿唇角外侧的皮肤平滑法线，避免微笑时出现亮边。校验程序在默认微笑下，沿上唇两侧共八条纵线检查九个高度的深度和曲率变化。

两人的下颌从下巴底缘向耳下逐渐抬高、收窄，颈部上缘沿新的下颌曲面取样。唇角和下唇改用连续的浅弧，牙齿、舌面和口腔内壁共用一套补光参数。离线转台从 GLB 读取这些参数，转头时能看到和游戏一致的下颌反光和口腔渐变。GLB 的第一组 UV 仍用于贴图，脸部另存一组口腔数据。脸和身体的最后两组 UV 储存颈部过渡参数。Unity 分件继续用顶点颜色传递颈部参数。

第二十八版的身体也使用第二组 UV。横向分量控制手脚的明暗对比，从手腕和脚踝向前臂、小腿逐渐减弱。纵向值 2 表示皮肤区域使用的通道，3 表示甲面，只有甲面保留小范围的亮光。游戏和离线转台读取相同的数据，上下装沿用各自材质。

第二十一版调整了铃兰的发型和两人的嘴角。

铃兰的外层长发从耳后垂到肩背，侧辫绕过肩头。收翼时，内层发束从两侧翼根之间穿过。花楸沿用原来的短发。两人的上唇和下唇在嘴角平滑衔接，门牙两侧和舌面边缘向口腔内逐渐变暗。导出到 Unity 时，面部的第二组 UV 记录口腔各处的明暗和覆盖范围，第一组 UV 继续用于原有贴图。

第二十版以岛上的角色为基础，放大了眼睑开口与虹膜，重新调整了内外眼角和上眼睑的弧线。脸颊向下颌逐渐收窄。下巴底缘向后微抬，再转入颈部。颈部的上缘沿着角色实际的下颌曲面取样。游戏导出时，脸和颈部沿同一条交界线生成顶点颜色，控制下颌反光和耳根下方的阴影。转头、点头时，明暗过渡随蒙皮一起移动。嘴角的弧线沿着面颊向后收，侧面可见短唇线。两个角色默认张嘴微笑，待机时笑容随呼吸轻微变化，招手、加速和收腿休息各有不同的幅度。

两人的手掌顺着前臂自然垂下。虎口和腕部共用连续网格，四指从食指到小指依次收拢。游戏以腕部和指根的位置确定手指弯曲、张开的方向。脚踝按脚背和跟腱分配不同的骨骼权重，绷脚时保留脚跟的弧度。前脚掌、五趾和趾甲随着脚的朝向转动。

选角、入岛和换装共用同一套角色资源。肩背、腰身和腿部沿用第十九版的比例。铃兰的虹膜偏橄榄绿，花楸的偏嫩叶绿。两人的上下眼睑在外眼角共用一圈顶点，睫毛根部略深，末端过渡到栗棕色。

## 查看模型

打开 `Orbit.html#jaw` 可从略低的斜侧角度检查两人的下颌。打开 `Orbit.html#smile` 可围绕唇部旋转。打开 `Orbit.html#cheek` 可在偏转 48°、俯视 17° 时对照脸颊到下巴的曲线。这些入口都暂停自动旋转，点击复位可回到完整头像。

在本地生成的 `Overlay.html` 地址末尾加 `#hair` 可直接查看铃兰侧面的发量。`#smile` 打开正面唇形，`#mouth` 打开侧面唇形。比较嘴角和下唇时可切换「原图分辨率」，或用「高清细节」检查模型表面。

解压 `FourViews.zip` 后打开 `Views/index.html`。头部、手部和足部各有独立的横向四视图。点击任一格查看原图，滚轮放大，拖动平移，按 Esc 回到整张。点「全身正视」可在同一地面基准上比较两人的站姿。需要连续转动时打开 `Orbit.html`，可以拖动、逐步转动、切换角色和表情。浏览器需要支持 WebGL 2。

完整的 `Travelers.zip` 还包含 `Review.html` 和 `Viewer.html`。前者对照材质与布线，后者支持全身旋转、衣装分件、展翼和手足近景。影棚与岛上使用不同的光源，核对局内观感请同时查看 `Game` 文件夹和 Unity 环绕录像。

| 文件 | 用途 |
| --- | --- |
| `Views/Front.png` | 铃兰与花楸的正投影全身照，保留不透明打底层 |
| `Views/<角色名>/Head.png` | 同一微笑表情下的正面、17° 斜侧、90° 侧面和背面 |
| `Views/<角色名>/Hand.png` | 自然垂手、手背、侧面和掌心 |
| `Views/<角色名>/Foot.png` | 双脚、斜侧、足弓和脚底 |
| `Orbit/Face.mp4`、`Orbit/Hand.mp4`、`Orbit/Foot.mp4` | Unity 逐部位环绕录像。每段 12 秒，`Orbit/All.mp4` 依次播放这三段 |
| `Glide.mp4`、`Gestures.mp4` 和 `Details.mp4` | 18 秒滑行与转头、48 秒待机与动作过渡、16 秒手脚与全身同步录像 |
| `Game/<角色名>/` 和 `Entrance.mp4` | Windows 测试客户端中的选角、跟随视角、角色近景和入岛录像 |
| `Game/<角色名>/Jaw.png` | 可选的局内下颌对照。斜侧、转向侧面、正侧和另一侧各保留原始像素 |
| `Island.mp4` | 可选的局内录像，近景检查手势、脚尖、足弓和悬浮高度 |
| `Travelers.blend` | 双人合影的可编辑场景 |
| `Turn.mp4` 与 `Turn.blend` | 双人转台，每秒 24 帧，输出 1–192 帧，第 193 帧是循环端点 |

每个角色文件夹中有带骨骼的完整 Blender 工程、FBX、GLB 和分视角图片。FBX 和 GLB 内嵌图像。Blender 工程还保留细分、头发细丝和高精度材质。四视图直接使用角色的游戏网格，每格单独渲染为 1792 × 2016，再按原像素拼接。源图存放在同一文件夹，文件名末尾标有 1 至 4。

## 骨骼和服装

| 角色 | 全套基础三角面 | 独立上装 | 独立下装 |
| --- | ---: | --- | --- |
| 铃兰 Muguet | 251,522 | 象牙色花瓣上衣、金色花心 | 层叠花裙 |
| 花楸 Rowan | 205,504 | 叶领短衫、交叉系带 | 鼠尾草绿短裤 |

两人各有一副 66 骨骼骨架、7 个蒙皮对象、6 种材质。颈部以下的基础身体是连续封闭的 9,928 个四边面，保留不透明打底和赤足。掌部、虎口、指间、踝部和足弓均为连续曲面。指甲、趾甲与末节同步。四指各有三节，拇指有两节，前脚掌和五趾可以分别控制。翅膀与上下装可独立显示。

游戏从 `Assets/Resources/Travelers/<角色名>/` 加载以下文件。打包时传入 `--game` 可在本地交付包的 `Unity/Travelers/` 目录取得同一套资源。

- `Figure.fbx` 包含脸、眼、发、身体和翅膀。`Top.fbx`、`Bottom.fbx` 各含一个独立蒙皮网格和参考骨架。角色在运行时只创建一套活动骨架。
- `Face.png`、`Iris.png`、`Hair.png`、`Body.png` 和 `Wing.png` 是分离的颜色贴图。身体、上下装共用一张 4096 像素的图集。指甲和指缝分配了更多贴图空间。
- `Blink` 需要在脸和眼上同步设置。嘴角用 `Open smile`，默认值为 0.94（Unity 使用 94），调到 0 可观察闭唇状态，侧视用 `Side glance`。游戏还提供 `Curious`、`Other glance` 以及铃兰的 `Gather locks`。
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
$out='Build/Travelers28'
$views='StudyFront,StudyTurn,StudySide,FullTurn,FullFront,FullProfile,FullBack,FullRear,BaseFront,BaseTurn,BaseProfile,BaseBack,Feet,Hand,Costume,FootSide,StudyBack'
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- "$out/Muguet" --optix --final --glb --views $views
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- "$out/Rowan" --male --optix --final --glb --views $views
$female="$out/Muguet/Muguet-Full.blend"
$male="$out/Rowan/Rowan-Full.blend"
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_details.py -- $female $male --optix
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_studio.py -- $out --optix
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_turn.py -- $out --optix --review --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_viewer.py -- $out
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_viewer.py -- $out --orbits
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_views.py -- $out --optix
./Blender/TravelerViews.ps1 -Directory $out
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- $female $male "$out/Travelers.blend" "$out/Turn.blend" --glb --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_game.py -- $out Assets/Resources/Travelers
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- "$out/Muguet/Muguet-Full.fbx" "$out/Rowan/Rowan-Full.fbx" --game=Assets/Resources/Travelers
python Blender/package_travelers.py $out --players Blender/Player
```

### 局内侧脸

在同一帧固定角色姿势，在角色根节点前方取水平转角 37°、61°、90°、−90°，相机从水平线上方 4° 俯拍，以头部骨骼向上 0.112 米为中心，距离 1.41 米，垂直视场角 18°。将 1920 × 1080 的客户端画面依次保存为 `Game/<角色名>/ExpressionSide.png`、`JawTurn.png`、`JawProfile.png`、`JawFar.png`，另存 4° 近正面为 `Expression.png`。运行 `./Blender/TravelerViews.ps1 -Directory $out -Part Jaw`，两人各生成一张局内四视图。每格取原画面正中的 1388 × 1080 区域，左右各裁去 266 像素。使用 `--client --motion --four-views --zip` 打包时，如果生成了侧脸对照，两个角色都需提供完整的一组。完整包的 `Review.html` 可以分别打开「铃兰侧脸」和「花楸侧脸」。

### 本地叠图

使用私有的 1344 × 756 双人三视图原稿与上述六张头部渲染做对照。执行下列命令时，`$reference` 为本地原稿 PNG 的路径。工具使用同一套正交相机标尺，以正面耳尖间距定标，平移对齐眼线和面部中线，侧面按鼻尖定位。合成页的「叠图」「分界」「轮廓」都不做局部形变。切换到「原图分辨率」可以在相同的采样精度下比较眼角与唇线。在页面地址后加 `#jaw` 可直接打开花楸的侧面下颌叠图，同时看到耳根、下巴和颈部。`#eyes` 和 `#mouth` 分别放大双眼和唇形。模型默认保持游戏中的张嘴微笑。正侧视角另存同机位的 `HeadRest.png`，选择「闭唇对照」即可用同一种表情检查侧面原稿。该选项只影响对照页，四视图和玩家默认表情保持原样。

```powershell
unity run . -- -force-d3d11 -executeMethod TravelerReel.Profiles
$gameViews=(Get-ChildItem Build/Photos -Directory -Filter 'Profiles-*' | Sort-Object Name -Descending | Select-Object -First 1).FullName
./Blender/TravelerOverlay.ps1 -Root $out -Reference $reference -GameViews $gameViews -Output "$out/Overlay.html"
```

Unity 以同样的正交相机直接渲染初始状态的游戏角色，保留实际材质。选择「建模 × Unity」可以逐像素对照两种渲染。省略 `-GameViews` 可以只加载原稿和建模视图。页面内嵌了参考图，仅供本地校对。它不进入游戏、公开仓库或资产包。

## 游戏验证与录像

在 `Kongling → Player → Check grounded motion` 中可复测落脚。测试会把两位旅人放在平面与斜面的接缝上，读取蒙皮后的左右前脚掌，逐点测量到地面的距离。`Check repeated stops and reversals` 还会在不同帧率下回放连续急停与转向。

上述 `--game=` 校验会重新读入完整 FBX 和三份游戏分件，逐一比对顶点、面、UV、骨骼绑定、手脚权重及五张 GLB 颜色贴图。脸型测试在闭嘴、半笑、默认微笑和全笑四个位置对比 15 个横截面，检查脸颊到下巴的宽度差和弧线。侧面用鼻尖定位，再沿下颌底缘测量 12 个纵截面的高度，检查下巴后方到颈部的走向。继续向耳下取 8 个截面，检查底缘升高幅度和两侧收窄比例。默认微笑另外检查 20 个高度上的侧面嘴唇轮廓。从闭唇到全笑等距抽取 21 种状态，在每种状态下测量上唇到下巴的轮廓，检查嘴角转折。校验程序在两边的上下眼睑交会处分别检查连续性，并且对两种三角剖分各采样 101 个眨眼位置。每个眨眼位置还会检查睫毛是否保持接触、相邻睫毛是否交叉。耳廓和耳屏各自用四种对角线分法检测自相交。校验程序还会沿正面视线检查转动时的瞳孔、虹膜与眼白的遮挡关系，以及闭眼时是否还露出眼白、虹膜或高光。对每个 Blender 源文件还会分别以线性蒙皮、双四元数蒙皮检查 36°、54°、60° 下的脚跟轮廓、脚尖行程和自相交。在 Unity 编辑模式的 **Kongling → Player** 菜单中继续验证。

1. **Verify both hovering travelers** 检查资源、服装替换与恢复、表情、手势中断、游泳和每秒 30、60、120 帧下的漂浮及飞行。另以每秒 60 帧检查肘部弯曲、手腕折角、展臂范围和关节转速。转头时逐点比较头部骨骼与表情叠加的预期位置和实际蒙皮结果，检查脸部是否发生额外拉伸。
2. **Sample hands and feet** 记录每人 252 个 Unity 蒙皮结果，包含绑定姿势、六种待机、转弯、飞行、挥手、坐下、游泳和剧情动作，以及悬停和飞行时的普攻与六种施法手势。验证命令在三角面上重建接缝邻接关系，检测躯干、四肢及手脚连续网格的自相交。每帧还单独检查 20 片甲面与皮肤是否保持接触。源模型另测量每片甲的边缘、中心高度和内外朝向。
3. **Render face hand and foot orbits** 分别输出面部、手部和足部的环绕帧，每段 288 帧。**Render hand and foot sequence**、**Render hover sequence**、**Render gesture sequence** 分别输出 384、432 和 1,152 张画面。录像使用每秒 24 帧，分辨率为 1920 × 1080。
4. 在完成上述步骤后执行下列命令。打包脚本只读取指定文件，排除缓存、存档和原始参考图。

```powershell
$out='Build/Travelers28'
$check=(Get-ChildItem Build/Checks/Limbs-* -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- "$check/Muguet.limbs" "$check/Rowan.limbs"
$orbit=Get-ChildItem Build/Photos/Orbit-* -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Foot/Orbit0288.png') } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
foreach ($name in 'Face','Hand','Foot') {
    blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_reel.py -- "$($orbit.FullName)/$name" "$out/Orbit/$name.mp4"
}
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_reel.py -- $orbit.FullName "$out/Orbit/All.mp4"
python Blender/package_travelers.py $out --four-views
foreach ($pair in @(@('Details','Details'),@('Hover','Glide'),@('Gestures','Gestures'))) {
    $frames=Get-ChildItem "Build/Photos/$($pair[0])-*" -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_reel.py -- $frames.FullName "$out/$($pair[1]).mp4"
}
python Blender/package_travelers.py $out --zip --four-views --motion --game Assets/Resources/Travelers
```

加入实机对照时，将 `Selection.png`、`OnIsland.png`、`Portrait.png`、`Skim.png`、`Knuckles.png`、`Ground.png`、`Arch.png` 分别放入 `$out/Game/Muguet` 和 `$out/Game/Rowan`。选角录像命名为 `Entrance.mp4`，放在输出根目录。在归档命令中保留 `--motion --four-views` 并加上 `--client` 会生成离线对照页 `Review.html`。另有每秒 24 帧的岛上移动实拍时，命名为 `Island.mp4`，放在输出根目录并加上 `--island`。

用 **Kongling → Build Windows** 生成 `Build/Windows/Kongling.exe`。启动后点选角色，或用左右键、A、D、Tab 切换，再按回车或空格确认。选择角色不会清除旅程进度。
