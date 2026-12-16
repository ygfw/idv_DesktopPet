# -*- coding: utf-8 -*-
"""把带骨骼的 glb 转成桌宠读取的 model.bin。不依赖第三方库。"""
import json, struct, sys, zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "model" / "model.bin"
BONES = 100
REQUIRED = (11, 15, 19, 20, 46, 47, 76, 77, 81, 82)
NAMES = {
    11: "Hips", 12: "Spine", 15: "Head",
    19: "LeftArm", 20: "LeftForeArm", 21: "LeftHand",
    46: "RightArm", 47: "RightForeArm", 48: "RightHand",
    76: "LeftUpLeg", 77: "LeftLeg", 78: "LeftFoot",
    81: "RightUpLeg", 82: "RightLeg", 83: "RightFoot",
}

def alias(bone, *names):
    return {n: bone for n in names}

ALIASES = {}
for item in (
    alias(11, "hips", "pelvis", "hip"),
    alias(12, "spine", "spine1", "spine01", "spine2", "spine02", "chest", "upperchest", "neck"),
    alias(15, "head"),
    alias(19, "leftarm", "leftupperarm", "lupperarm", "upperarml", "arml"),
    alias(20, "leftforearm", "leftlowerarm", "lforearm", "forearml", "lowerarml"),
    alias(21, "lefthand", "lhand", "handl"),
    alias(46, "rightarm", "rightupperarm", "rupperarm", "upperarmr", "armr"),
    alias(47, "rightforearm", "rightlowerarm", "rforearm", "forearmr", "lowerarmr"),
    alias(48, "righthand", "rhand", "handr"),
    alias(76, "leftupleg", "leftthigh", "lthigh", "thighl", "uplegl", "leftupperleg"),
    alias(77, "leftleg", "leftcalf", "lcalf", "calfl", "lowerlegl", "leftlowerleg"),
    alias(78, "leftfoot", "lfoot", "footl"),
    alias(81, "rightupleg", "rightthigh", "rthigh", "thighr", "uplegr", "rightupperleg"),
    alias(82, "rightleg", "rightcalf", "rcalf", "calfr", "lowerlegr", "rightlowerleg"),
    alias(83, "rightfoot", "rfoot", "footr"),
):
    ALIASES.update(item)
PRIORITY = {
    12: ["spine2", "spine02", "chest", "upperchest", "spine1", "spine01", "spine", "neck"],
}

def parents_of():
    p = [-1] * BONES
    p[12] = 11
    p[15] = 12
    p[19] = 12
    p[20] = 19
    p[21] = 20
    p[46] = 12
    p[47] = 46
    p[48] = 47
    p[76] = 11
    p[77] = 76
    p[78] = 77
    p[81] = 11
    p[82] = 81
    p[83] = 82
    return p

def solid_png(rgb):
    r, g, b = [max(0, min(255, int(c * 255))) for c in rgb[:3]]
    raw = b"".join(b"\x00" + bytes((r, g, b)) * 4 for _ in range(4))
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    ihdr = struct.pack(">IIBBBBB", 4, 4, 8, 2, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b"")

def write_bin(path, joints, verts, materials):
    path.parent.mkdir(parents=True, exist_ok=True)
    out = bytearray()
    def i32(v):
        out.extend(struct.pack("<i", int(v)))
    def f32(v):
        out.extend(struct.pack("<f", float(v)))
    tree = parents_of()
    i32(BONES)
    for i in range(BONES):
        i32(tree[i])
        x, y, z = joints.get(i, (0.0, 0.0, 0.0))
        f32(x); f32(y); f32(z)
    i32(len(verts))
    for x, y, z, u, v, weights in verts:
        f32(x); f32(y); f32(z); f32(u); f32(v)
        i32(len(weights))
        for bone, weight in weights.items():
            i32(bone); f32(weight)
    i32(len(materials))
    for png, indices in materials:
        i32(len(png)); out.extend(png)
        i32(len(indices))
        for index in indices:
            i32(index)
    path.write_bytes(out)
    print("wrote", path, "verts", len(verts), "materials", len(materials))

def box(center, size, bone):
    cx, cy, cz = center
    sx, sy, sz = size
    corners = []
    for z in (-1, 1):
        for y in (-1, 1):
            for x in (-1, 1):
                corners.append((cx + x * sx, cy + y * sy, cz + z * sz))
    base = None
    quads = [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    return corners, quads, bone

def placeholder():
    joints = {
        11: (0, 5.8, 0), 12: (0, 7.6, 0), 15: (0, 9.5, 0),
        19: (-1.35, 8.3, 0), 20: (-1.35, 6.6, 0), 21: (-1.35, 5.3, 0),
        46: (1.35, 8.3, 0), 47: (1.35, 6.6, 0), 48: (1.35, 5.3, 0),
        76: (-0.42, 5.5, 0), 77: (-0.42, 3.0, 0), 78: (-0.42, 0.35, 0),
        81: (0.42, 5.5, 0), 82: (0.42, 3.0, 0), 83: (0.42, 0.35, 0),
    }
    parts = [
        ((0, 7.3, 0), (0.7, 0.95, 0.38), 12),
        ((0, 5.7, 0), (0.62, 0.42, 0.38), 11),
        ((0, 9.7, 0), (0.48, 0.48, 0.48), 15),
        ((-1.35, 7.45, 0), (0.22, 0.7, 0.22), 19),
        ((-1.35, 5.95, 0), (0.18, 0.55, 0.18), 20),
        ((1.35, 7.45, 0), (0.22, 0.7, 0.22), 46),
        ((1.35, 5.95, 0), (0.18, 0.55, 0.18), 47),
        ((-0.42, 4.25, 0), (0.24, 0.95, 0.24), 76),
        ((-0.42, 1.7, 0), (0.2, 1.05, 0.2), 77),
        ((0.42, 4.25, 0), (0.24, 0.95, 0.24), 81),
        ((0.42, 1.7, 0), (0.2, 1.05, 0.2), 82),
    ]
    verts, indices = [], []
    for center, size, bone in parts:
        corners, quads, bone = box(center, size, bone)
        base = len(verts)
        for x, y, z in corners:
            verts.append((x, y, z, 0.0, 0.0, {bone: 1.0}))
        for a, b, c, d in quads:
            indices.extend((base+a, base+b, base+c, base+a, base+c, base+d))
    write_bin(OUT, joints, verts, [(solid_png((0.93, 0.78, 0.67)), indices)])

def read_glb(path):
    data = Path(path).read_bytes()
    if data[:4] != b"glTF":
        raise SystemExit("请提供 .glb 文件")
    offset, js, blob = 12, None, b""
    while offset + 8 <= len(data):
        length, kind = struct.unpack_from("<II", data, offset)
        chunk = data[offset+8:offset+8+length]
        offset += 8 + length
        if kind == 0x4E4F534A:
            js = json.loads(chunk)
        elif kind == 0x004E4942:
            blob = chunk
    if js is None:
        raise SystemExit("glb 里没有网格数据")
    return js, blob

def mat_mul(a, b):
    c = [0.0] * 16
    for col in range(4):
        for row in range(4):
            c[col*4+row] = sum(a[k*4+row] * b[col*4+k] for k in range(4))
    return c

def mat_from_node(node):
    if "matrix" in node:
        return [float(v) for v in node["matrix"]]
    t = node.get("translation", [0, 0, 0])
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    s = node.get("scale", [1, 1, 1])
    xx, yy, zz = x*x, y*y, z*z
    xy, xz, yz = x*y, x*z, y*z
    wx, wy, wz = w*x, w*y, w*z
    r = [
        1-2*(yy+zz), 2*(xy+wz), 2*(xz-wy), 0,
        2*(xy-wz), 1-2*(xx+zz), 2*(yz+wx), 0,
        2*(xz+wy), 2*(yz-wx), 1-2*(xx+yy), 0,
        0, 0, 0, 1,
    ]
    scale = [s[0],0,0,0, 0,s[1],0,0, 0,0,s[2],0, 0,0,0,1]
    rs = mat_mul(r, scale)
    tr = [1,0,0,0, 0,1,0,0, 0,0,1,0, t[0],t[1],t[2],1]
    return mat_mul(tr, rs)

def transform_point(m, p):
    x, y, z = p
    return (
        m[0]*x + m[4]*y + m[8]*z + m[12],
        m[1]*x + m[5]*y + m[9]*z + m[13],
        m[2]*x + m[6]*y + m[10]*z + m[14],
    )

def invert(m):
    a = [[m[c*4+r] for c in range(4)] for r in range(4)]
    inv = [[1.0 if r==c else 0.0 for c in range(4)] for r in range(4)]
    for col in range(4):
        pivot = max(range(col, 4), key=lambda r: abs(a[r][col]))
        if abs(a[pivot][col]) < 1e-12:
            raise SystemExit("骨骼矩阵无法求逆")
        a[col], a[pivot] = a[pivot], a[col]
        inv[col], inv[pivot] = inv[pivot], inv[col]
        div = a[col][col]
        for c in range(4):
            a[col][c] /= div
            inv[col][c] /= div
        for r in range(4):
            if r == col:
                continue
            factor = a[r][col]
            for c in range(4):
                a[r][c] -= factor * a[col][c]
                inv[r][c] -= factor * inv[col][c]
    out = [0.0] * 16
    for r in range(4):
        for c in range(4):
            out[c*4+r] = inv[r][c]
    return out

def accessor(js, blob, index):
    acc = js["accessors"][index]
    view = js["bufferViews"][acc["bufferView"]]
    start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
    count = acc["count"]
    kind = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[acc["type"]]
    fmt = {5120: "b", 5121: "B", 5122: "h", 5123: "H", 5125: "I", 5126: "f"}[acc["componentType"]]
    width = struct.calcsize("<" + fmt)
    stride = view.get("byteStride", width * kind)
    rows = []
    for i in range(count):
        vals = struct.unpack_from("<" + fmt * kind, blob, start + i * stride)
        rows.append(vals if kind > 1 else vals[0])
    return rows

def bone_name(raw):
    name = raw.replace("\\", "/").split("/")[-1].split("|")[-1].split(":")[-1]
    if "__" in name:
        name = name.split("__")[-1]
    name = name.lower()
    for prefix in ("mixamorig", "bip001", "bip01", "j_bip_c_", "j_bip_"):
        if name.startswith(prefix):
            name = name[len(prefix):]
    return "".join(ch for ch in name if ch.isalnum())

def world_matrices(nodes):
    parent = {child: i for i, node in enumerate(nodes) for child in node.get("children", [])}
    cache = {}
    def walk(i):
        if i not in cache:
            local = mat_from_node(nodes[i])
            cache[i] = local if i not in parent else mat_mul(walk(parent[i]), local)
        return cache[i]
    return [walk(i) for i in range(len(nodes))]

def image_bytes(js, blob, material):
    pbr = material.get("pbrMetallicRoughness", {})
    factor = pbr.get("baseColorFactor", [0.86, 0.78, 0.72, 1])
    tex = pbr.get("baseColorTexture")
    if not tex:
        return solid_png(factor)
    image = js["images"][js["textures"][tex["index"]]["source"]]
    if "bufferView" in image:
        view = js["bufferViews"][image["bufferView"]]
        start = view.get("byteOffset", 0)
        raw = blob[start:start+view["byteLength"]]
        if raw.startswith(b"\x89PNG\r\n\x1a\n") or raw.startswith(b"\xff\xd8"):
            return raw
    return solid_png(factor)

def convert(path):
    js, blob = read_glb(path)
    nodes = js["nodes"]
    worlds = world_matrices(nodes)
    best = {}
    seen = []
    for i, node in enumerate(nodes):
        key = bone_name(node.get("name", ""))
        bone = ALIASES.get(key)
        seen.append((node.get("name", ""), key, bone))
        if bone is None:
            continue
        order = PRIORITY.get(bone, []).index(key) if key in PRIORITY.get(bone, []) else 50
        if bone not in best or order < best[bone][0]:
            best[bone] = (order, i)
    bone_of = {node_index: bone for bone, (order, node_index) in best.items()}
    found = set(best)
    missing = [NAMES[i] for i in REQUIRED if i not in found]
    if missing:
        print("模型里看到的骨骼：")
        for original, key, bone in seen:
            if original:
                print(" ", original, "->", NAMES.get(bone, "未使用"))
        raise SystemExit("缺少这些骨骼：" + "、".join(missing))
    joints = {}
    for skin_index, skin in enumerate(js.get("skins", [])):
        users = [n for n, node in enumerate(nodes) if node.get("skin") == skin_index]
        mesh_world = worlds[users[0]] if users else [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1]
        if "inverseBindMatrices" not in skin:
            continue
        for node_index, ibm in zip(skin["joints"], accessor(js, blob, skin["inverseBindMatrices"])):
            bone = bone_of.get(node_index)
            if bone is None:
                continue
            inv = invert(ibm)
            joints[bone] = transform_point(mesh_world, (inv[12], inv[13], inv[14]))
    for node_index, bone in bone_of.items():
        joints.setdefault(bone, transform_point(worlds[node_index], (0, 0, 0)))
    if 12 not in joints:
        joints[12] = joints[11]
    node_bone = {node_index: bone for node_index, bone in bone_of.items()}
    verts, materials = [], []
    for node_index, node in enumerate(nodes):
        if "mesh" not in node:
            continue
        mesh = js["meshes"][node["mesh"]]
        skin = js["skins"][node["skin"]] if "skin" in node else None
        joint_nodes = skin["joints"] if skin else []
        for prim in mesh["primitives"]:
            if prim.get("mode", 4) != 4:
                raise SystemExit("只支持三角面模型")
            attr = prim["attributes"]
            if "POSITION" not in attr:
                continue
            pos = accessor(js, blob, attr["POSITION"])
            uv = accessor(js, blob, attr["TEXCOORD_0"]) if "TEXCOORD_0" in attr else [(0, 0)] * len(pos)
            if "JOINTS_0" in attr and "WEIGHTS_0" in attr:
                js_i = accessor(js, blob, attr["JOINTS_0"])
                ws = accessor(js, blob, attr["WEIGHTS_0"])
            else:
                js_i = [(0, 0, 0, 0)] * len(pos)
                ws = [(1, 0, 0, 0)] * len(pos)
                joint_nodes = []
            base = len(verts)
            for p, t, joint, weight in zip(pos, uv, js_i, ws):
                point = transform_point(worlds[node_index], p[:3])
                influences = {}
                if joint_nodes:
                    for j, w in zip(joint, weight):
                        if w <= 1e-4:
                            continue
                        bone = node_bone.get(joint_nodes[int(j)], 12)
                        influences[bone] = influences.get(bone, 0) + float(w)
                if not influences:
                    influences[12] = 1.0
                total = sum(influences.values())
                influences = {k: v / total for k, v in influences.items()}
                u = float(t[0]) % 1
                v = float(t[1]) % 1
                verts.append((point[0], point[1], point[2], u, v, influences))
            if "indices" in prim:
                raw = accessor(js, blob, prim["indices"])
            else:
                raw = list(range(len(pos)))
            indices = [base + int(i) for i in raw]
            material = js["materials"][prim["material"]] if "material" in prim else {}
            materials.append((image_bytes(js, blob, material), indices))
    if not verts:
        raise SystemExit("glb 里没有可用的网格")
    xs = [v[0] for v in verts]
    ys = [v[1] for v in verts]
    zs = [v[2] for v in verts]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    minz, maxz = min(zs), max(zs)
    height = max(maxy - miny, 1e-6)
    scale = 11.0 / height
    cx, cz = (minx + maxx) / 2, (minz + maxz) / 2
    def fit_point(p):
        return ((-p[0] + cx) * scale, (p[1] - miny) * scale + 0.35, (-p[2] + cz) * scale)
    fitted = [(fit_point(v[:3])[0], fit_point(v[:3])[1], fit_point(v[:3])[2], v[3], v[4], v[5]) for v in verts]
    fitted_joints = {bone: fit_point(p) for bone, p in joints.items()}
    write_bin(OUT, fitted_joints, fitted, materials)
    print("mapped", ", ".join(NAMES[i] for i in sorted(found)))

def main():
    if len(sys.argv) == 2 and sys.argv[1] == "--placeholder":
        placeholder()
        return
    if len(sys.argv) != 2:
        raise SystemExit("用法: py -3 import_model.py 模型.glb")
    convert(sys.argv[1])

if __name__ == "__main__":
    main()
