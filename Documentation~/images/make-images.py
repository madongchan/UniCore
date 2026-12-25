"""배너와 PixelGrid 설명 그림의 원본입니다. SVG를 만들고 Edge로 PNG를 뽑습니다. 실행: python make-images.py"""
import pathlib, subprocess, tempfile

HERE = pathlib.Path(__file__).resolve().parent
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
FONT = "'Segoe UI','Malgun Gothic',sans-serif"

def rect(x, y, w, h, fill, extra=""):
    return f'<rect x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" fill="{fill}" {extra}/>'

def art(rows, x, y, cell, colors):
    return "".join(rect(x + i * cell, y + j * cell, cell, cell, colors[c])
                   for j, row in enumerate(rows) for i, c in enumerate(row) if c in colors)

# 배너: 다섯 조각이 맞물립니다. 조각 그림은 8x8 도트로 직접 그렸습니다.
GLYPHS = {
    "save":  ["XXXXXXX.", "X.XXX.XX", "X.XXX.XX", "X.....XX", "XXXXXXXX", "X......X", "X......X", "XXXXXXXX"],
    "time":  ["XXXXXXXX", ".X....X.", "..XXXX..", "...XX...", "...XX...", "..X..X..", ".X.XX.X.", "XXXXXXXX"],
    "screen":["XXX..XXX", "X......X", "X......X", "...XX...", "...XX...", "X......X", "X......X", "XXX..XXX"],
    "ui":    ["XXXXXXXX", "X....X.X", "XXXXXXXX", "X......X", "X.XXXX.X", "X.XXXX.X", "X......X", "XXXXXXXX"],
    "sound": ["...XXXXX", "...XXXXX", "...X...X", "...X...X", "...X...X", ".XXX.XXX", "XXXX.XXX", ".XX....."],
}

def piece(x, y, color, left, right, glyph, label, s=132):
    r = 17
    d = f"M{x},{y} H{x+s} "
    if right:  # 1: 튀어나옴, -1: 들어감
        d += f"V{y+s/2-r} h{right*r} v{2*r} h{-right*r} "
    d += f"V{y+s} H{x} "
    if left:
        d += f"V{y+s/2+r} h{-left*r} v{-2*r} h{left*r} "
    d += "Z"
    return (f'<path d="{d}" fill="{color}"/>' + art(GLYPHS[glyph], x + s/2 - 28, y + 26, 7, {"X": "#fff"})
            + f'<text x="{x+s/2}" y="{y+s-16}" text-anchor="middle" font-size="28" font-weight="700" fill="#fff">{label}</text>')

def banner(dark):
    bg, ink, sub, dot = (("#10141f", "#f4f1ea", "#b9c0d0", "#232a3b") if dark
                         else ("#f7f4ee", "#161b29", "#4a5266", "#e2ddd0"))
    body = rect(0, 0, 1280, 360, bg)
    body += "".join(rect(x, y, 4, 4, dot) for x in range(14, 1280, 28) for y in range(14, 360, 28))
    body += rect(56, 68, 608, 222, bg)
    body += f'<text x="68" y="174" font-size="128" font-weight="800" letter-spacing="-3" fill="{ink}">UniCore</text>'
    body += f'<text x="74" y="236" font-size="38" font-weight="700" fill="{ink}">모바일 게임마다 다시 만드는 것들</text>'
    body += f'<text x="74" y="280" font-size="32" fill="{sub}">Unity 6000.3+ 패키지</text>'
    # 위 줄 셋, 아래 줄 둘. 마지막 조각은 맞물리기 직전입니다.
    body += piece(752, 40, "#e0563f", 0, 1, "save", "저장")
    body += piece(884, 40, "#c98a14", -1, 1, "time", "시간")
    body += piece(1016, 40, "#2f8f5b", -1, 0, "screen", "화면")
    body += piece(818, 172, "#2f6fde", 0, 1, "ui", "UI")
    body += '<g transform="rotate(7 1080 250)">' + piece(1014, 184, "#7a55c7", -1, 0, "sound", "소리") + "</g>"
    for i, (x, y) in enumerate([(970, 322), (986, 334), (1176, 180), (1192, 164)]):
        body += rect(x, y, 8, 8, "#7a55c7", f'opacity="{0.9 - 0.15 * i:g}"')
    return body

# PixelGrid 설명: 16x16 버섯을 점 샘플링으로 2.5배, 2배 키운 화면 픽셀을 다시 크게 보여 줍니다.
MUSHROOM = [
    "................", ".....KKKKKK.....", "...KKRRRRRRKK...", "..KRRWWRRRRRRK..",
    ".KRRWWWWRRRWWRK.", ".KRRRWWRRRRWWRK.", "KRRRRRRRRRRRRRRK", "KRWWRRRRWWRRRRRK",
    "KRWWRRRRWWRRWRRK", ".KKKKKKKKKKKKKK.", "...KSSSSSSSSK...", "...KSKSSSSKSK...",
    "...KSKSSSSKSK...", "...KSSSSSSSSK...", "....KSSSSSSK....", ".....KKKKKK.....",
]
COLORS = {"K": "#2b1d2e", "R": "#e0563f", "W": "#fff4e0", "S": "#f1c99a"}

def scaled(scale, x, y, view):
    size = int(16 * scale)
    screen = ["".join(MUSHROOM[int((j + 0.5) / scale)][int((i + 0.5) / scale)] for i in range(size)) for j in range(size)]
    out = art(screen, x, y, view, COLORS)
    # 게임 도트 경계
    edges = [0] + [i for i in range(1, size) if int((i + 0.5) / scale) != int((i - 0.5) / scale)] + [size]
    for e in edges:
        out += rect(x + e * view - 0.5, y, 1, size * view, "#8b93a7", 'opacity="0.55"')
        out += rect(x, y + e * view - 0.5, size * view, 1, "#8b93a7", 'opacity="0.55"')
    return out, [b - a for a, b in zip(edges, edges[1:])]

def pixel_grid():
    body = rect(0, 0, 1000, 620, "#f7f4ee")
    for cx, scale, view, title, note, color in [
            (250, 2.5, 10, "2.5배", "도트 한 칸이 2px 또는 3px", "#b23a26"),
            (750, 2, 12, "2배 (정수)", "도트 한 칸이 모두 2px", "#1f7a49")]:
        width = int(16 * scale) * view
        x, y = cx - width / 2, 96 + (392 - width) / 2
        picture, widths = scaled(scale, x, y, view)
        assert set(widths) == ({2, 3} if scale == 2.5 else {2})
        body += f'<text x="{cx}" y="62" text-anchor="middle" font-size="40" font-weight="800" fill="{color}">{title}</text>'
        body += picture
        body += f'<text x="{cx}" y="536" text-anchor="middle" font-size="30" font-weight="700" fill="#161b29">{note}</text>'
    body += rect(499, 40, 2, 510, "#d8d2c3")
    body += '<text x="500" y="592" text-anchor="middle" font-size="24" fill="#4a5266">PixelGrid.Fit은 늘 정수 배율을 고릅니다</text>'
    return body

def render(png_name, body, w, h):
    with tempfile.TemporaryDirectory() as folder:
        html = pathlib.Path(folder) / "page.html"
        html.write_text(f'<!doctype html><meta charset="utf-8"><style>html,body{{margin:0;overflow:hidden}}svg{{display:block}}</style>\n'
                    f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" shape-rendering="crispEdges" font-family="{FONT}">{body}</svg>\n',
                    encoding="utf-8", newline="\n")
        subprocess.run([EDGE, "--headless", "--disable-gpu", f"--user-data-dir={folder}/profile", "--hide-scrollbars",
                        "--force-device-scale-factor=2", f"--window-size={w},{h}",
                        f"--screenshot={HERE / png_name}", html.as_uri()], check=True, capture_output=True)

render("banner-light.png", banner(False), 1280, 360)
render("banner-dark.png", banner(True), 1280, 360)
render("pixel-grid.png", pixel_grid(), 1000, 620)
