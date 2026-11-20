"""Convert native TIC-80 framebuffer dumps into a preview sheet (requires Pillow)."""
from pathlib import Path
import re
from PIL import Image
root = Path(__file__).resolve().parent
text = (root / 'native-test-output.txt').read_text(encoding='utf-8')
palette = bytes.fromhex(re.search(r'PALETTE ([0-9a-f]{96})', text)[1])
sheet = Image.new('RGB', (1440, 816))
for index, match in enumerate(re.finditer(r'FRAME (\d+)((?:PIX [0-9a-f]{240}){136})', text)):
    rows = re.findall(r'PIX ([0-9a-f]{240})', match[2])
    frame = Image.new('P', (240, 136))
    frame.putpalette(palette + bytes(768-len(palette)))
    frame.putdata([int(c, 16) for row in rows for c in row])
    sheet.paste(frame.convert('RGB').resize((720,408), Image.Resampling.NEAREST), ((index%2)*720, (index//2)*408))
assert index == 3, 'Expected four native framebuffer captures'
sheet.save(root / 'preview-native.png')
print('Wrote preview-native.png from native TIC-80 pixels and fonts.')
