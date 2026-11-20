"""Render the native TIC-80 test framebuffer; no recreation of game graphics."""
from pathlib import Path
import re
from PIL import Image, ImageDraw
root = Path(__file__).resolve().parent
data = (root / 'reaktor-validation-output.txt').read_text(encoding='utf-8')
palette = bytes.fromhex(re.search(r'PALETTE ([0-9a-f]{96})', data)[1])
frames = list(re.finditer(r'FRAME (\w+)((?:PIX [0-9a-f]{240}){136})', data))
assert len(frames) == 6
sheet = Image.new('RGB', (1440, 1296), '#161622')
draw = ImageDraw.Draw(sheet)
for i, match in enumerate(frames):
    rows = re.findall(r'PIX ([0-9a-f]{240})', match[2])
    frame = Image.new('P', (240, 136))
    frame.putpalette(palette + bytes(768-len(palette)))
    frame.putdata([int(c, 16) for row in rows for c in row])
    frame = frame.convert('RGB')
    frame.save(root / ('preview-' + match[1] + '.png'))
    x, y = i % 2 * 720, i // 2 * 432
    draw.text((x+8, y+5), match[1], fill='white')
    sheet.paste(frame.resize((720,408), Image.Resampling.NEAREST), (x,y+24))
sheet.save(root / 'preview-native.png')
print('Rendered six native screens.')
