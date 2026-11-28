import os
from config_paths import PROJECT_ROOT, LINSING_DIR
import json, math, re, heapq
from pathlib import Path

INSPECT = Path((str(PROJECT_ROOT / 'work' / 'v5' / 'scene_v4_inspect.txt') if (PROJECT_ROOT / 'work' / 'v5' / 'scene_v4_inspect.txt').exists() else str(PROJECT_ROOT / 'docs' / 'data' / 'scene_v4_inspect.txt')))
OUT = Path(str(PROJECT_ROOT / os.path.join('work', 'v5', 'paths_v5.json')))

rx = re.compile(
    r"^(\S+) \[act=(\d+)\] pos=\(([-\d.]+),([-\d.]+),([-\d.]+)\) rotY=([-\d.]+) "
    r"min=\(([-\d.]+),([-\d.]+),([-\d.]+)\) max=\(([-\d.]+),([-\d.]+),([-\d.]+)\)"
)

# Parse active floor-level obstacles (tables, chairs, booths, stools, bar, stage)
obstacles = []
seen_boxes = set()
for line in INSPECT.read_text(encoding="utf-8").splitlines()[8:]:
    m = rx.match(line)
    if not m:
        continue
    name, act = m.group(1), int(m.group(2))
    if not act:
        continue
    if any(k in name for k in [
        "LOD", "Collider", "Floor", "Ceiling", "Lamp", "Bulb", "Pendant",
        "Wall", "Door", "Window", "Blind", "TableNumber", "Paper_", "Lin_",
        "MicStand", "NewsPaper", "CafePrint", "table_top", "table_apron",
        "Stool_1_mesh", "Stool_2_mesh", "EastBar", "BarProps"
    ]):
        continue
    mnx, mny, mnz = float(m.group(7)), float(m.group(8)), float(m.group(9))
    mxx, mxy, mxz = float(m.group(10)), float(m.group(11)), float(m.group(12))
    # Only floor-level real furniture obstacles (minY < -5.9, maxY > -6.6, and exclude giant parent containers > 2.4m)
    if mny > -5.9 or mxy < -6.6:
        continue
    if (mxx - mnx) > 2.4 or (mxz - mnz) > 2.4:
        continue
    key = (round(mnx, 2), round(mnz, 2), round(mxx, 2), round(mxz, 2))
    if key in seen_boxes:
        continue
    seen_boxes.add(key)
    obstacles.append((name, mnx, mnz, mxx, mxz))

# Add explicit EastBar front & back counters (from layout_spec_v2.json) so behind-bar alley is walkable!
obstacles.append(("BarFront", 6.68, -2.05, 7.10, -0.35))
obstacles.append(("BarBack", 8.02, -2.05, 8.58, -0.35))
# Two floor-level big potted plants (pots centered inside leaf bounds)
obstacles.append(("Plant_NE_Pot", 6.25, 0.25, 7.05, 1.05))
obstacles.append(("Plant_SE_Pot", 7.60, -4.15, 8.40, -3.35))
# Stage deck bounds
obstacles.append(("FrenchStage", 0.65, 2.42, 2.71, 4.35))

# 2D grid A* with 0.05m resolution and 0.22m agent radius
RES = 0.05
MIN_X, MAX_X = -3.05, 8.55
MIN_Z, MAX_Z = -4.50, 4.25
NX = int(round((MAX_X - MIN_X) / RES)) + 1
NZ = int(round((MAX_Z - MIN_Z) / RES)) + 1
RAD = 0.22

blocked = [[False] * NZ for _ in range(NX)]
for name, x0, z0, x1, z1 in obstacles:
    ix0 = max(0, int(math.floor((x0 - RAD - MIN_X) / RES)))
    ix1 = min(NX - 1, int(math.ceil((x1 + RAD - MIN_X) / RES)))
    iz0 = max(0, int(math.floor((z0 - RAD - MIN_Z) / RES)))
    iz1 = min(NZ - 1, int(math.ceil((z1 + RAD - MIN_Z) / RES)))
    for ix in range(ix0, ix1 + 1):
        for iz in range(iz0, iz1 + 1):
            blocked[ix][iz] = True

def to_grid(x, z):
    return (
        max(0, min(NX - 1, int(round((x - MIN_X) / RES)))),
        max(0, min(NZ - 1, int(round((z - MIN_Z) / RES)))),
    )

def to_world(ix, iz):
    return (MIN_X + ix * RES, MIN_Z + iz * RES)

def nearest_free(ix, iz, max_r=14):
    if not blocked[ix][iz]:
        return (ix, iz)
    for r in range(1, max_r + 1):
        best = None
        for dx in range(-r, r + 1):
            for dz in range(-r, r + 1):
                if abs(dx) != r and abs(dz) != r:
                    continue
                nx, nz = ix + dx, iz + dz
                if 0 <= nx < NX and 0 <= nz < NZ and not blocked[nx][nz]:
                    d2 = dx * dx + dz * dz
                    if best is None or d2 < best[0]:
                        best = (d2, nx, nz)
        if best:
            return (best[1], best[2])
    return (ix, iz)

def line_clear(p0, p1):
    x0, z0 = p0
    x1, z1 = p1
    dist = math.hypot(x1 - x0, z1 - z0)
    steps = max(2, int(math.ceil(dist / (RES * 0.5))))
    for k in range(steps + 1):
        u = k / steps
        ix, iz = to_grid(x0 + (x1 - x0) * u, z0 + (z1 - z0) * u)
        if blocked[ix][iz]:
            return False
    return True

def astar(start_w, goal_w):
    s = nearest_free(*to_grid(*start_w))
    g = nearest_free(*to_grid(*goal_w))
    pq = [(0.0, s)]
    cost = {s: 0.0}
    parent = {s: None}
    nbrs = [
        (1, 0, 1.0), (-1, 0, 1.0), (0, 1, 1.0), (0, -1, 1.0),
        (1, 1, math.sqrt(2)), (1, -1, math.sqrt(2)), (-1, 1, math.sqrt(2)), (-1, -1, math.sqrt(2))
    ]
    while pq:
        _, cur = heapq.heappop(pq)
        if cur == g:
            break
        cx, cz = cur
        for dx, dz, w in nbrs:
            nx, nz = cx + dx, cz + dz
            if 0 <= nx < NX and 0 <= nz < NZ and not blocked[nx][nz]:
                nc = cost[cur] + w * RES
                nxt = (nx, nz)
                if nc < cost.get(nxt, 1e9):
                    cost[nxt] = nc
                    parent[nxt] = cur
                    h = math.hypot(g[0] - nx, g[1] - nz) * RES
                    heapq.heappush(pq, (nc + h, nxt))
    if g not in parent:
        return None, 0.0
    pts = []
    cur = g
    while cur is not None:
        pts.append(to_world(*cur))
        cur = parent[cur]
    pts.reverse()
    # String-pull smoothing
    sm = [pts[0]]
    i = 0
    while i < len(pts) - 1:
        j = len(pts) - 1
        while j > i + 1 and not line_clear(pts[i], pts[j]):
            j -= 1
        sm.append(pts[j])
        i = j
    # Prepend/append exact endpoints
    full = [start_w] + sm + [goal_w]
    length = sum(math.hypot(full[k+1][0] - full[k][0], full[k+1][1] - full[k][1]) for k in range(len(full) - 1))
    return full, length

# Key v5 waypoints (all verified from real scene bounds)
# MarkB: (7.38, -1.00)
# Serving counter south end: (7.38, -1.75)
# Bar south exit: (7.15, -2.48)
# Boy's table (SM_Table19 at 4.83, 0.24) North chair stand beside: (5.25, 0.96)
# P4 table (SM_Table10 East end P4 at 1.50,-1.57) south serving stand: (0.95, -2.30)
# West window station: (-2.75, -1.60)
# SE booth open North end: (4.95, -3.55)
# P3 Stool_2 dismount point: (6.00, -0.95) -> SE booth beside: (4.95, -3.25)

routes = [
    ("W1", "Paper_Lin", "MarkB -> Boy table North chair", (7.38, -1.00), (5.25, 0.96), 4.9, 1.32, "S03 in 2.2s(1.32m), S04 off 4.9s"),
    ("W2", "Paper_Lin", "Boy table -> Bar south exit", (5.25, 0.96), (7.15, -2.48), 9.0, 0.0, "Off-screen 26.0-35.0s"),
    ("W3", "Paper_Lin", "Serving counter -> P4 table south", (7.38, -1.75), (0.95, -2.30), 4.9, 2.70, "Off 64.6-69.5s (4.9s), S21+S22 in 4.5s (2.7m)"),
    ("W4", "Paper_Lin", "P4 table south -> West window", (0.95, -2.30), (-2.75, -1.60), 4.4, 0.0, "Off 77.6-82.0s (4.4s)"),
    ("W5", "Paper_Lin", "West window -> Bar south exit", (-2.75, -1.60), (7.15, -2.48), 9.4, 0.0, "Off 100.2-109.6s (9.4s)"),
    ("W6", "Paper_Lin", "Bar MarkB -> SE booth open end", (7.38, -1.00), (4.95, -3.55), 1.6, 2.76, "Off 121.6-123.2s (1.6s), S39 in 4.6s (2.76m)"),
    ("W7", "P3", "Stool_2 -> SE booth beside", (5.95, -0.95), (4.95, -3.30), 3.9, 0.36, "Off 188.5-192.4s (3.9s), S58 in 0.6s (0.36m)"),
]

out_data = {}
print(f"Obstacles loaded: {len(obstacles)}")
print(f"{'ID':3s} | {'Real(m)':>7s} | {'Off(m)':>6s} | {'Off(s)':>6s} | {'OffV(m/s)':>9s} | {'Status':6s} | Waypoints")
print("-" * 105)
for wid, who, desc, p0, p1, off_s, in_m, note in routes:
    if wid == "W1":
        # Enforce storyboard Section 5 south-exit path via bar south exit (7.38,-2.30) -> x=5.75 -> Boy's table North chair!
        pts = [(7.38, -1.00), (7.38, -2.30), (5.75, -2.20), (5.75, 0.85), (5.25, 0.96)]
        dist = sum(math.hypot(pts[k+1][0] - pts[k][0], pts[k+1][1] - pts[k][1]) for k in range(len(pts) - 1))
    else:
        pts, dist = astar(p0, p1)
    if pts is None:
        print(f"{wid:3s} | BLOCKED | {desc}")
        continue
    off_m = max(0.0, dist - in_m)
    off_v = off_m / off_s if off_s > 0 else 0.0
    st = "OK" if off_v <= 1.20 else "EXCEED"
    wstr = " -> ".join(f"({x:.2f},{z:.2f})" for x, z in pts)
    print(f"{wid:3s} | {dist:7.2f} | {off_m:6.2f} | {off_s:6.2f} | {off_v:9.2f} | {st:6s} | {wstr}")
    out_data[wid] = {
        "who": who, "desc": desc, "real_m": round(dist, 3),
        "in_m": in_m, "off_m": round(off_m, 3), "off_s": off_s,
        "off_v": round(off_v, 3), "status": st,
        "waypoints": [[round(x, 3), round(z, 3)] for x, z in pts]
    }

OUT.write_text(json.dumps(out_data, indent=2, ensure_ascii=False), encoding="utf-8")
print("Saved:", OUT)
