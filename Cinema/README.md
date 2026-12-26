# 空灵岛 · 第三声

[播放片头](../Assets/StreamingAssets/RainPrologue.mp4) · [主线故事](../RainPitch.md)

序章长 40 秒。两声门响之后，纸船从鲸的头顶驶过。七片海把没能说完的话交给云上的雨钟。钟声停了，话洇成了墨。最后，峰请玩家去看看雾杉岛上的小兔。关于那一晚的真相留在落英海与藏潮岛。

## 在游戏里看

第一次打开游戏时自动播放。按 P 暂停或继续，按 Esc 或长按空格跳过。播完或跳过后，单人模式可在暂停菜单点「重看序章」或按 F9。联机中不暂停世界。影片内嵌简体中文字幕、风雨、敲门和钟声，无配音。

观看记录只使用本机标记 `isle.prologue.third-knock.1`，不改主线进度。设备无法保存偏好时仍会进入游戏，下次启动可能再次播放。解码失败时改用文字讲述，仍能跳过。批处理测试默认不自动播片。

## 重新生成

正常游玩直接使用仓库中的 MP4。制作时从 Unity 工程根目录运行以下命令，需要 Python 3、Chrome 或 Playwright Chromium、支持简体中文的宋体和微软雅黑。

```sh
python -m pip install playwright numpy imageio-ffmpeg
python Cinema/render.py --test
python Cinema/render.py
```

分镜绘制和字幕在 `RainPrologue.js`，音效合成和编码在 `render.py`。所有画面由代码绘制。测试模式输出八张构图预览。完整模式在 `Build/RainPrologue` 缓存 960 帧，并写入 `Assets/StreamingAssets/RainPrologue.mp4`。只调整声音或编码时可在完整渲染后使用 `--encode`。更改文案或时长时同步更新 `RainPrologue.cs` 的备用字幕和时间。

交付规格为 1280 × 720、24 fps、H.264 Constrained Baseline、BT.709、AAC 双声道 48 kHz。
