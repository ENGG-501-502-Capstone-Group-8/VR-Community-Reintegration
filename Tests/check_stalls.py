"""Validate the actual packed meshes, UVs and Unity-facing sign winding without Unity."""
from pathlib import Path
import gzip
import io
import struct

src = Path(__file__).resolve().parents[1] / 'Files/Assets/Scripts/Market/Resources/CivicStalls.bytes'
data = io.BytesIO(gzip.decompress(src.read_bytes()))

def read(fmt):
    return struct.unpack('<' + fmt, data.read(struct.calcsize('<' + fmt)))

png = data.read(read('i')[0])
assert png.startswith(b'\x89PNG')
assert struct.unpack('>II', png[16:24]) == (2048, 2048)
total = 0
for model in range(18):
    verts = triangles = signs = 0
    for face in range(read('i')[0]):
        n, = read('B')
        assert 3 <= n <= 16
        verts += n
        triangles += n-2
        xyz = []
        uv = []
        for i in range(n):
            x,y,z,u,v = read('hhhHH')
            assert abs(x) < 22000 and abs(y) < 32000 and abs(z) < 15000
            xyz.append((x,y,-z))
            uv.append((u,v))
        if len(set(uv)) > 1:
            assert n == 4 and xyz[0][0] < xyz[1][0] and xyz[1][1] < xyz[2][1]
            assert uv[0][0] < uv[1][0] and uv[1][1] < uv[2][1]
            if xyz[0][1] > 25000:
                assert model < 4 and xyz[0][2] == -9900
                assert int((1 - uv[2][1]/65535)*2048/200) == model
                signs += 1
        for i in range(2,n):
            a,b,c = xyz[0],xyz[i],xyz[i-1]
            ab = [j-k for j,k in zip(b,a)]
            ac = [j-k for j,k in zip(c,a)]
            assert any(ab[j]*ac[j-1] != ab[j-1]*ac[j] for j in range(3)), (model,face)
    assert 0 < verts < 65536 and signs == (1 if model < 4 else 0)
    if model < 4:
        total += triangles
    print(model,verts,triangles)
assert not data.read()
print('Four stalls:',total,'triangles. Eight hand props and six park models. Layout checks passed.')
