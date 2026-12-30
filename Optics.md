# 空灵岛的光影和渲染检查

在岛上按 Esc 进入「设置」→「画面效果」。五项效果可以单独切换，也可一次开启或关闭。开关保存在本机的 `isle.optics`，不改游戏进度。「显示帧率」只对当次游戏生效，每半秒用实际帧间隔更新 FPS 和每帧毫秒数。用 H 隐藏界面或拍照时隐藏计数。切换设置后，建议回到同一位置、同一朝向观察数秒。

## 各项适用范围

| 选项 | 观察位置 | 工作方式和限制 |
| --- | --- | --- |
| 林间体积光 | 从林缘朝阳光看，比较树冠和屋檐下方 | 在主相机的深度范围内沿视线采样太阳阴影、树冠透光和空气密度，距离越远贡献越小。高画质每条视线 38 步，较低画质 22 步，再按深度边缘还原。飞出林区或没有合适的主光与阴影时停用，保留原有环境光。 |
| 材质细节 | 村民的铜扣、工具、靴子、屋前的木板与岸边苔石 | 程序生成带多级纹理的法线斜率、颗粒和磨损图。用 GGX、Smith 和 Schlick 计算金属和非金属的不同反光，与原有手绘明暗融合。环境光取近似的天空和地面颜色。远处逐步淡出细节。 |
| 水面倒影 | 白桦岛水车、雾杉岛桥下、苇间潭 | 每帧最多选一个近处能看见的水平面，用镜像相机斜裁剪，同高溪流与湖面共享画面。纹理随波纹和游泳尾迹扭曲。视角稳定时复用上一帧并重投影，快速转身时立即重绘。普通水面限制远端物体，省去第二份主光阴影，未覆盖瀑布或海底。关闭该项仍保留樱雨岛和枯海岛的剧情镜面。 |
| 空气透视 | 从山谷和高空比较近树、远岛和山脊 | 根据视线长度与沿途高度估计空气厚度。前 15 米不叠加新远雾，之后逐渐减低对比度和饱和度。各岛保留原来的雾色，远处偏蓝灰。 |
| 人像景深 | 正面停留、近看精灵、与村民交谈 | 用双眼中点沿镜头前方的深度定位焦平面。按焦距、光圈和像距算弥散圈，用 36 个圆形光圈采样点分开处理前景与背景。自然跟随已有镜头，不调整相机距离。背面跟随、战斗、飞行、水下和大部分特殊镜头停用。 |

最低预设保留空气透视，低预设还可显示材质细节，中档起允许其余三项。体积光和景深依赖深度、半精度渲染目标与着色器支持。体积光还依赖实时阴影。遇到水边卡顿可先关闭「水面倒影」。需要恢复原有画面时按「全部关闭」，「恢复默认设置」会重新允许五项效果。

## 复拍

在 Unity 6000.7.0f1 的内置渲染管线中测试。项目使用 Gamma 色彩空间，材质反射项先在线性空间计算。使用空闲的项目副本，在项目根目录执行以下 PowerShell 命令。需要真实图形设备，不能传 `-nographics`。

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"
$proof = @("-batchmode", "-quit", "-projectPath", (Get-Location).Path, "-force-d3d11",
           "-executeMethod", "IslandOpticsReview.Run", "-lensWidth", "1920",
           "-lensAA", "4", "-lensQuality", "5", "-lensCheck", "1")
$views = "grove,canopy1,canopy3,canopy8,belt,stone,boots,arch,isle1,isle2,cove,valley,hills,flight,eyes,rowan,talk,talkclose,orbit,duel,rear"
& $unity @proof -logFile optics-still.log -lensProof suite -lensPanel 1 -lensFrames 34 -lensRounds 14 -lensOnly $views | Out-Null
if ($LASTEXITCODE -ne 0) { throw "检查 optics-still.log" }
$stills = ((Select-String -Path optics-still.log -Pattern '\[Optics\] Folder ' | Select-Object -Last 1).Line -split 'Folder ', 2)[1]
$move = "grove,canopy8,belt,stone,isle1,arch,valley,flight,eyes,talk,orbit"
& $unity @proof -logFile optics-move.log -lensProof all -lensMotion 1 -lensContinuous 0 -lensOnly $move -lensFrames 60 -lensRounds 10 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "检查 optics-move.log" }
$sweep = ((Select-String -Path optics-move.log -Pattern '\[Optics\] Folder ' | Select-Object -Last 1).Line -split 'Folder ', 2)[1]
python Cinema/optics.py $stills --sweep $sweep
```

每次在 `Build/Optics` 下生成独立目录。对照工具只用 Python 3 标准库，复核 PNG 尺寸并逐字节复制原图。直接打开输出的 `index.html` 即可离线比较。仅有静态机位时可省略 `--sweep`。计时 CSV、相机参数、检查记录和图片放在对照页旁边，整个目录可一起移动。

- `suite` 按上表累积开关。以水车为例，两侧都允许光束与材质细节，只有右侧允许普通水面倒影。适用条件不满足时，两侧会相同。远雾与人像的先后次序也遵循上表。
- `all` 对照全部关闭和全部允许。移动测试沿同一条 0.48 米振幅的水平正弦路径重复运镜，固定 1/60 秒模拟步长，另计场景、涟漪与云层更新。截图保留路径起点。`-lensContinuous 0` 使用实际倒影更新节奏，默认值 1 在需要倒影时每帧重绘。
- 每组测量前预热，按关开、开关交替的顺序分轮。计时覆盖镜面准备、[手动渲染相机](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.Render.html)和每组末尾的一次像素回读。按组计算每帧耗时并取中位数，1000 除以毫秒数得到相机渲染折算 FPS。保存 PNG、完整玩法模拟、声音、界面和屏幕同步不在其中。最终游玩帧率还受帧率上限、供电、温度及其他负载影响。
- 只想检查时可用 `-lensRounds 0`。用 `-lensProof suite -lensOnly pool0,pool1,pool2,pool3,pool4,pool5,pool6,pool7,pool8,pool9,pool10,pool11,pool12,cove` 检查各处水面。用 `-lensAA 1` 禁用抗锯齿。预设序号为 0 到 5。
- `-lensCheck 1` 检查着色器、相机剔除方向、光源阴影、共面反射、移开镜头、潜水、云层深度交接与原有深度请求。拍 `grove` 时加一块仅投射阴影的遮挡物检验散射。拍 `eyes` 和 `rowan` 时以实际烘出的虹膜网格检查对焦误差，拍 `talk` 与 `talkclose` 时使用村民对话的实际取景与眼部锚点。拍 `rear` 和 `duel` 时检查虚化半径为零。`-lensPanel 1` 随 `grove` 输出设置页，并检查帧率计数逻辑。

## 实现位置与约束

- `Assets/Scripts/IslandGame.cs` 传递游戏状态和说话人。`IslandUI.cs` 负责本机开关和帧率计数。`IslandMirror.cs` 管理主相机上的 `IslandOptics.cs` 及镜像相机，退出时恢复剔除掩码，释放镜像纹理和相机。`CloudSea.cs` 接手升空时仍需要的深度请求。其他相机不安装镜头效果。
- `Assets/Resources/IslandLens.shader` 读取[相机深度](https://docs.unity3d.com/6000.0/Documentation/Manual/SL-CameraDepthTexture.html)与阴影图，透明材质不一定提供深度。按[光源事件](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rendering.LightEvent.html)临时[挂接命令缓冲区](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Light.AddCommandBuffer.html)，用 [OnRenderImage](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/MonoBehaviour.OnRenderImage.html) 合成光束和景深。`Spore.shader` 和 `IslandAir.cginc` 调低原有近景光束，后者也负责远雾。`Stream.shader` 读取[斜裁剪投影](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.CalculateObliqueMatrix.html)的结果。
- `Assets/Scripts/IslandReliefMap.cs` 生成四块带环绕边界的材质数据。`VillageMesh.cs`、`IslanderCloth.cs`、`IslanderMantle.cs` 标注皮革和钢并给衣片附加纹理坐标。`Islander.cs`、`TravelerRig.cs` 提供随头部移动的眼部位置。
- `Assets/Resources/Handwork.cginc` 统一处理[金属度、表面光滑度和法线细节](https://docs.unity3d.com/6000.0/Documentation/Manual/StandardShaderMaterialParameters.html)。调用点在 `Painted.shader`、`TreeStudy.cginc`、`Islanders.shader`、`Wayside.shader`、`TrailRelic.shader`。
- `Assets/Editor/IslandOpticsReview.cs` 与仅编辑器可用的 `Assets/Scripts/OpticsFixtures.cs` 负责拍摄和计时。`Cinema/optics.py` 和 `Cinema/optics.html` 生成离线对照页。新增 Unity 资源各带一份 `.meta`。工具使用临时空场景，不打开存档，结束时还原画质、抗锯齿、随机数状态和着色器编译选项。
