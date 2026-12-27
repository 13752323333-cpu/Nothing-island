# 空灵岛 · 村民

| 模型 | 村民 | 岛屿 | 职业与随身物件 |
| --- | --- | --- | --- |
| [01](01-MossKeeper.glb) | 苔青 | 雾杉岛 | 守苔人，提灯 |
| [02](02-Bookbinder.glb) | 沈简 | 白桦岛 | 装帧师，细圆眼镜和纸卷 |
| [03](03-Boatman.glb) | 陶伯 | 榕树岛 | 老船夫，斗笠和船桨 |
| [04](04-Florist.glb) | 阿棠 | 樱雨岛 | 花匠，花篮 |
| [05](05-BellCaster.glb) | 洪九 | 红杉岛 | 铸铃匠，铸锤 |
| [06](06-Stargazer.glb) | 陆婆婆 | 枯海岛 | 观星人，月牙星簪和浑仪 |
| [07](07-Carpenter.glb) | 闻榫 | 藏潮岛 | 木匠，铜钥匙和木笔 |

GLB 保留绑定姿势、骨架、顶点色和各自的 512 × 512 面部贴图。眼睑带有「闭眼」形态键，嘴唇带有「开口」「圆唇」「微笑」。走路、招手、对话和昼夜光照由 Unity 运行时控制。通用查看器的材质和灯光会与游戏画面有差异。

## 从主工程生成

在工程根目录用 Unity 批处理分别调用 `VillagerExport.Models` 和 `VillagerTurnarounds.Capture`。前者生成绑定数据和面部贴图，后者拍摄同机位全身与面部视图，输出均在 `Build/Villagers`。

```powershell
blender -b --factory-startup --python-exit-code 1 -P Blender/villagers.py -- Build/Villagers
blender -b --factory-startup --python-exit-code 1 -P Blender/villagers.py -- Build/Villagers --verify
& ./Blender/VillagerSheet.ps1
```

`Models` 下按编号输出 GLB 和已内嵌贴图的 Blender 文件。验证时重新导入每个 GLB，核对骨架、权重、颜色、面部材质、表情和尺寸。更新此目录时将 GLB 按表中编号对应到文件名。

如已有上一次的拍摄目录 `Build/Before`，执行 `python Blender/villager_faces.py Build/Before Build/Villagers`，即可在本地打开生成的「面部叠图.html」。拖动肖像比较前后，按数字键 1–7 切换村民。附加 `--portraits` 和按 01 至 07 排列的七张高清单人图路径，可在正面按眼位等比叠加样图。也可用 `--reference` 提供总图，配合 `--portraits` 提供 02 至 07 的六张单人图。含参考图的对照页仅供本地查看。
