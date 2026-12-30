"""Build the offline comparison from two IslandOpticsReview runs. Standard library only."""
import argparse
import csv
import json
import math
import re
import shutil
import struct
from pathlib import Path
from statistics import median


# Display order also selects the first view for each effect.
SCENES = [
    ("林间体积光", [
        ("canopy8", "林缘 · 迎光", "顺着树冠右缘往左下看，阳光透过枝叶，在靠近草地时逐渐隐去。"),
        ("canopy1", "树下 · 侧光", "比较枝干和光照交界，注意树荫下保留的暗部。"),
        ("canopy3", "林间 · 树隙", "光束经过树冠的空隙，沿途的枝叶和树干会遮住一部分光。"),
        ("grove", "雾杉岛 · 林地", "看林下薄雾的明暗变化。近处的树干会挡住后方的光。"),
    ]),
    ("材质细节", [
        ("belt", "工匠 · 皮带和铜扣", "将分界线移过铜扣和钳口，比较黄铜、钢和皮革反光的宽度。"),
        ("stone", "溪岸 · 苔石", "看左侧石块的孔隙、苔藓和背光面的颗粒。"),
        ("boots", "工匠 · 皮靴", "靴面、褶皱和绑带使用随形变移动的皮纹。"),
        ("maker", "工匠 · 围裙", "比较围裙、工具、铆钉与普通布料表面的光泽。"),
        ("door", "屋前 · 木作", "比较木板上沿木纹方向变化的高光和金属配件的反光。"),
    ]),
    ("水面倒影", [
        ("isle1", "白桦岛 · 水车", "沿水车辐条向下看。水中倒影与岸上的轮缘对齐，波纹会拉弯倒影。"),
        ("arch", "雾杉岛 · 桥下", "桥洞中能看见屋檐和树影，浅水处仍能透见河床。"),
        ("isle2", "榕树岛 · 近岸", "对照远岸的植被轮廓和水面随波纹扭曲的倒影。"),
        ("cove", "藏潮岛 · 苇间潭", "观察天光和芦苇在水面上的倒影。"),
    ]),
    ("空气透视", [
        ("valley", "雾杉岛 · 山谷", "比较近处屋顶、中景林地与远方山脊，越远的树色越接近天光。"),
        ("flight", "云上 · 俯瞰", "观察远处岛屿和近处草坡的对比度，天空本身保持原有的颜色。"),
        ("hills", "山坡 · 林梢", "注意林梢间隙中的远树，近景枝叶仍然清晰。"),
    ]),
    ("人像景深", [
        ("eyes", "铃兰 · 眼部特写", "看虹膜上的高光和身后草木的边缘。焦平面跟随双眼，前后景分别虚化。"),
        ("rowan", "花楸 · 眼部特写", "比较双眼、前伸的手和更远的树林，留意轮廓处的虚化过渡。"),
        ("talk", "村民 · 初次交谈", "使用游戏的对话镜头，背景略微虚化，眼神和表情保持清楚。"),
        ("talkclose", "村民 · 近景交谈", "对话切到近景时，焦平面随双眼靠近，背景虚化随之增大。"),
        ("orbit", "漫游 · 正面", "使用漫游的常规镜头距离，正面停留时只加轻微虚化。"),
        ("rear", "漫游 · 背面", "背对镜头时景深自动关闭。左右两幅应当同样清晰。"),
        ("duel", "战斗 · 对焦保护", "用同一特写检查战斗禁用逻辑。开启设置也不会触发人像虚化。"),
    ]),
]


def png_size(path):
    with path.open("rb") as file:
        header = file.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n" or header[12:16] != b"IHDR":
        raise ValueError(f"Not a PNG file: {path}")
    return struct.unpack(">II", header[16:])


def collect(folder, sweep):
    lines = (folder / "review.txt").read_text(encoding="utf-8-sig").splitlines()[1:]
    if not lines or lines[-1] != "Finished":
        raise ValueError(f"Capture incomplete in {folder}")
    info = lines[0].split(" | ")
    if len(info) != 11 or info[7] != ("all" if sweep else "suite") or info[9] != f"motion {sweep}":
        raise ValueError("Expected -lensProof suite, optionally followed by -lensProof all -lensMotion 1")
    size = tuple(map(int, info[3].split("x")))
    blocks = {}
    with (folder / "timings.csv").open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            key = row["scene"]
            mode = row["mode"]
            if not re.fullmatch("[a-z0-9]+", key) or mode not in ("off", "on"):
                raise ValueError(row)
            index = int(row["round"])
            ms = float(row["ms_per_frame"])
            frames = int(row["frames"])
            block = blocks.setdefault(key, {}).setdefault(index, {})
            if mode in block or not math.isfinite(ms) or ms <= 0 or frames <= 0:
                raise ValueError(row)
            block[mode] = (ms, frames)
    images, items = [], []
    for number, (effect, views) in enumerate(SCENES, 1):
        for key, name, note in views:
            if key not in blocks:
                continue
            rounds = blocks.pop(key)
            ordered = [rounds[i] for i in range(len(rounds))]
            counts = {value[mode][1] for value in ordered for mode in ("off", "on")}
            if len(counts) != 1:
                raise ValueError(f"Mismatched frame counts for {key}")
            stats = {}
            for mode in ("off", "on"):
                values = [value[mode][0] for value in ordered]
                stats[mode] = [median(values), min(values), max(values)]
                image = folder / f"{key}-{mode}.png"
                if png_size(image) != size:
                    raise ValueError(f"Wrong dimensions for {image}")
                images.append(image)
            delta = [value["on"][0] - value["off"][0] for value in ordered]
            items.append(dict(key=key, name=name, effect=effect, stage=number, note=note,
                              rounds=len(rounds), frames=counts.pop(), paired=median(delta),
                              slower=sum(d > 0 for d in delta), **stats))
    if blocks or not items:
        raise ValueError(f"Missing samples or unlabelled scenes: {list(blocks)}")
    if not sweep and (folder / "settings.png").is_file():
        images.append(folder / "settings.png")
    return dict(info=info, items=items, panel=any(p.name == "settings.png" for p in images)), images, lines


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("suite", type=Path)
    args.add_argument("--sweep", type=Path)
    args.add_argument("--output", type=Path)
    opt = args.parse_args()
    out = opt.output or Path("Build/Optics") / ("review-" + opt.suite.name)
    sources = {"stills": opt.suite}
    if opt.sweep:
        sources["sweep"] = opt.sweep
    runs = {name: collect(folder, name == "sweep") for name, folder in sources.items()}
    if opt.sweep and runs["sweep"][0]["info"][:7] != runs["stills"][0]["info"][:7]:
        raise ValueError("Capture hardware or graphics settings differ")
    payload = json.dumps({name: values[0] for name, values in runs.items()},
                         ensure_ascii=False, allow_nan=False).replace("<", r"\u003c")
    template = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
    if template.count("@CAPTURES@") != 1:
        raise ValueError("Unexpected comparison template")
    out.mkdir(parents=True, exist_ok=False)
    with (out / "summary.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["run", "scene", "rounds", "frames_per_block", "off_ms", "on_ms",
                         "off_render_fps", "on_render_fps", "paired_delta_ms", "slower_rounds"])
        for name, (data, images, lines) in runs.items():
            root = out / name
            root.mkdir()
            for image in images:
                shutil.copyfile(image, root / image.name)
            shutil.copyfile(sources[name] / "timings.csv", root / "timings.csv")
            (root / "review.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
            for row in data["items"]:
                a, b = row["off"][0], row["on"][0]
                writer.writerow([name, row["key"], row["rounds"], row["frames"], round(a, 5),
                                 round(b, 5), round(1000/a, 2), round(1000/b, 2),
                                 round(row["paired"], 5), row["slower"]])
    (out / "index.html").write_text(template.replace("@CAPTURES@", payload), encoding="utf-8")
    print(out.resolve() / "index.html")


if __name__ == "__main__":
    main()
