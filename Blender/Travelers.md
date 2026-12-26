# 铃兰与花楸

## 看模型

完整交付包里的 `Viewer.html` 可以直接在支持 WebGL 2 的浏览器中打开，不需要联网。拖动旋转，滚轮缩放。可以切换角色、查看表情、悬浮姿势和线框。`Travelers.png` 是双人悬浮定帧，`Turn.mp4` 是 8 秒双人转台。动画工程 `Turn.blend` 的第 193 帧用作循环端点，输出 1–192 帧，每秒 24 帧。

每个角色的目录都包含全身四视图、肖像对照、手足与服饰细节。打开 `Muguet-Full.blend` 或 `Rowan-Full.blend` 可编辑角色，`Travelers.blend` 中是两人飞行的合影。贴图已打包。另有带骨骼、表情和内嵌纹理的 FBX 与 GLB。高精度渲染使用 Blender 材质和细分曲面，实时展示保留基础网格，各渲染器的发丝和半透明效果有差异。

| 角色 | 基础网格三角面 | 特征 |
| --- | ---: | --- |
| 铃兰 Muguet | 197,356 | 银白长发与侧辫、象牙色花瓣、赤足 |
| 花楸 Rowan | 165,994 | 短发、叶领短衫、浅绿色短裤、赤足 |

每人一个骨架，共 48 根骨骼，包含指节、脚趾、花瓣与两对翅膀。颈部以下的四肢和躯干采用连续封闭的主体网格，衣装配色直接绘制在主体上。花瓣、叶边和褶饰与身体共用蒙皮对象，局部采用重叠的装饰曲面。面部、眼睛、头发、身体和翼面共五个蒙皮对象，六种材质。手动调表情时，请同时调节面部和眼睛的 `Blink`。嘴角用 `Open smile`，眼神用 `Side glance`。

## 在游戏中使用

进入 Meadow 场景后，先用鼠标点选角色，也可以用左右方向键、A / D 或 Tab 切换，按回车或空格确认。游戏会记住上一次确认的形象。两人共用同一份旅程进度，Esc 菜单里也能切换。联机时各自选择。角色在平地持续低悬，移动时保持同一前导腿，起步、转弯和停下会改变身体倾角、翼振、眼神、眉毛和笑意。碰撞及贴坡仍由原控制器处理，过障、坐下、游泳、剧情动作和通关后飞行各用对应姿势。

Unity 从 `Assets/Resources/Travelers` 读取专用 FBX 和五张分离的贴图。运行时模型另有 `Curious` 和 `Other glance` 表情。`TravelerImport.cs` 设置骨架和贴图导入。`TravelerRig.cs` 负责绑定、着色和表情权重。`Spirit.cs` 与 `SpiritGestures.cs` 在运行时根据速度、转向、动作和时间生成姿势。选择页使用同一套模型和动作，背景由 `Glade.png` 与 `TravelerDawn.shader` 组成。重新导出角色会保留背景图。

## 从主工程复现

下列命令均在 Kongling 根目录运行。需要 Blender 5.3，制版另需 Windows PowerShell 和 Python。请先备份手工修改。`--optix` 用于支持 OptiX 的显卡，其他设备可去掉。本例生成全套高精度画面，快速校对时可以用 `--draft --save --skip-render` 输出草稿。

```powershell
$views='FullTurn,FullFront,StudyFront,StudyTurn,StudySide,FullProfile,FullBack,FullRear,Feet,Hand,Costume,FootSide,StudyBack'
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- Build/Travelers/Muguet --optix --final --glb --views $views
blender -b --factory-startup --python-exit-code 1 -P Blender/travelers.py -- Build/Travelers/Rowan --male --optix --final --glb --views $views
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_studio.py -- Build/Travelers --optix
./Blender/TravelerSheet.ps1 -Directory Build/Travelers
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_turn.py -- Build/Travelers --optix --review --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_viewer.py -- Build/Travelers
blender -b --factory-startup --python-exit-code 1 -P Blender/verify_travelers.py -- Build/Travelers/Rowan/Rowan-Full.blend Build/Travelers/Muguet/Muguet-Full.blend Build/Travelers/Travelers.blend Build/Travelers/Turn.blend --glb --movie
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_game.py -- Build/Travelers Assets/Resources/Travelers
python Blender/package_travelers.py --players Blender/Player --zip
```

生成器不需要原始参考图。资源包只收录脚本中明确列出的文件，不包含 Unity 项目、游戏可执行文件、个人存档或参考图。若只需运行游戏，使用仓库中的 Unity 资源即可，无需生成展示包。

## 验证

- Blender 检查主体流形、动作变形、眼睑和嘴巴、骨骼与纹理，分别回读 FBX、GLB、合影、动画工程与转台视频。
- Unity 编辑模式的 **Kongling → Player → Verify both hovering travelers** 检查两套骨架、换装、表情、30 / 60 / 120 帧下的离地间隙和移动速度，并覆盖六种待机动作及其打断。
- **Kongling → Player → Render Three Views** 在独立预览场景中输出双人的正侧背、表情、坐姿和飞行截图，结果在 `Build/Photos` 中。

## 游戏动作录像

`Glide.mp4` 对照展示同一时刻的全身和表情。前 9 秒是铃兰，后 9 秒是花楸。两段均使用运行时姿势，经过待机、加速、转向和收势。预览中的两个机位用于观察动作，实际游戏使用原有跟随镜头。

在 Unity 编辑模式选 **Kongling → Player → Render hover sequence**，将生成 432 张 1920 × 1080 的双视图。执行以下命令，把 `Hover-*` 中最新的一组完整序列编码为 24 帧每秒的无声视频，再打包到本地交付文件。

```powershell
$frames = Get-ChildItem Build/Photos/Hover-* -Directory | Where-Object { (Get-ChildItem $_.FullName -Filter 'Glide*.png').Count -eq 432 } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
blender -b --factory-startup --python-exit-code 1 -P Blender/traveler_reel.py -- $frames.FullName Build/Travelers/Glide.mp4
python Blender/package_travelers.py --zip --motion
```
