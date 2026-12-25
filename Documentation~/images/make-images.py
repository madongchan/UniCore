"""PixelGrid 설명 그림의 원본입니다. SVG를 만들고 Edge로 PNG를 뽑습니다. 실행: python make-images.py"""
import pathlib, subprocess, tempfile

HERE = pathlib.Path(__file__).resolve().parent
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
FONT = "'Segoe UI','Malgun Gothic',sans-serif"

def rect(x, y, w, h, fill, extra=""):
    return f'<rect x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" fill="{fill}" {extra}/>'

def art(rows, x, y, cell, colors):
    return "".join(rect(x + i * cell, y + j * cell, cell, cell, colors[c])
                   for j, row in enumerate(rows) for i, c in enumerate(row) if c in colors)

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

render("pixel-grid.png", pixel_grid(), 1000, 620)
