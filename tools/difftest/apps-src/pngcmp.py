#!/usr/bin/env python3
"""usage: pngcmp.py <ref.launch.out> <mono.launch.out> [outdir]: compares 'png<TAB>name<TAB>base64' lines pixel by pixel and the other lines textually."""
import sys, base64, io, os
from PIL import Image, ImageChops
def load(p):
    d = {}; order = []
    for l in open(p, encoding='utf-8-sig', errors='replace').read().split('\n'):
        l = l.rstrip('\r')
        if l.startswith('png\t'):
            _, n, b = l.split('\t', 2); d[n] = ('png', b)
        elif '\t' in l:
            n, v = l.split('\t', 1); d[n] = ('txt', v)
        else: continue
        order.append(n)
    return d, order
r, ro = load(sys.argv[1]); m, mo = load(sys.argv[2]); out = sys.argv[3] if len(sys.argv) > 3 else None
if out: os.makedirs(out, exist_ok=True)
for n in ro + [x for x in mo if x not in r]:
    a = r.get(n); b = m.get(n)
    if a is None or b is None: print(n, 'only on', 'mono' if a is None else 'ref'); continue
    if a[0] != b[0]: print(n, 'kind differs', a[0], b[0], (a[1] if a[0]=='txt' else b[1])[:150]); continue
    if a[0] == 'txt':
        print(n, 'same' if a[1] == b[1] else 'DIFF\n   ref : %s\n   mono: %s' % (a[1][:300], b[1][:300])); continue
    ia = Image.open(io.BytesIO(base64.b64decode(a[1]))).convert('RGBA'); ib = Image.open(io.BytesIO(base64.b64decode(b[1]))).convert('RGBA')
    if ia.size != ib.size: print(n, 'size differs', ia.size, ib.size); continue
    d = ImageChops.difference(ia, ib).convert('L'); px = sum(1 for v in d.getdata() if v)
    mx = max(d.getdata())
    print(n, 'identical' if px == 0 else 'DIFF %d px (%.2f%%) max %d' % (px, 100.0 * px / (ia.size[0] * ia.size[1]), mx))
    if out:
        for t, im in (('ref', ia), ('mono', ib)): im.save(os.path.join(out, n + '.' + t + '.png'))
