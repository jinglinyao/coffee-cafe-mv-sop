# AI Agent 复现指南（Machine-Executable Replication Guide）

> 写给 Antigravity / Claude Code / Cursor / Trae 等可执行终端与编辑器命令的智能体（人类创作者照此顺序执行同样适用）。

---

## 0. 环境与前置检查（开工前必须全部确认）

1. **软件版本**：
   - Unity `6000.3.28f1`（URP `17.3.0`，包配置见 `unity/Packages/manifest.json`）
   - Python `3.11+`（Windows 下统一带 `-X utf8` 或设 `PYTHONUTF8=1`）
   - `ffmpeg`（带 `libx264`、`libass`、`aac`）
   - CUDA GPU（推荐 ≥ 8 GB VRAM，用于 `MMS_FA` 强制对齐与 `build_master_v5_4.py` 电影调色；无 GPU 可退回 CPU，耗时约增 4–6 倍）
2. **安装 Python 依赖**：
   ```bash
   pip install -r requirements.txt
   ```
3. **用户必须自备的外部文件（本仓库不分发）**：
   - `audio/song.wav`：48 kHz 立体声无损原曲（由用户自备合法音频转码）
   - `work/audio/lyrics_input.json`：用户自备歌词与中文译文（结构：`{"lines": [{"id": 1, "t_start": ..., "t_end": ..., "fr": "...", "zh_fix": "..."}]}`）
   - 基础咖啡馆 Unity 场景与 1 个 VRM 1.0 人形角色模型（详见 `docs/资源来源与获取清单.md`）
4. **设置根目录变量**（脚本默认自动定位到仓库根目录，也可显式指定）：
   ```bash
   export COFFEE_MV_ROOT="$(pwd)"
   export PYTHONUTF8=1
   ```

---

## 1. 一键到成片的标准执行序列（Step 1 → Step 8）

```bash
# Step 1: 音频分轨（生成 vocals.wav）
demucs -n htdemucs --two-stems=vocals -o audio/sep audio/song.wav

# Step 2: Meta MMS_FA 词级强制对齐（输出 work/audio/lyrics_aligned_v3_mms.json）
python -X utf8 tools/align_lyrics_mms_v3.py

# Step 3: 自动拉取 Poly Haven CC0 12模型 + 3套 PBR 材质并转 URP 贴图
python -X utf8 tools/fetch_phase2_assets.py

# Step 4: 生成法式黑板/日历/海报/窗外剪纸贴图 + 12fps 复古 CRT 小电视四套频道帧
python -X utf8 tools/gen_v5_textures.py
python -X utf8 tools/gen_tv_frames_v5.py

# Step 5: 烘焙 3D 角色手 K 动作与表情 + 四幕 60 镜纸偶/机位/光影数据
python -X utf8 tools/key_lin_full_v5.py
python -X utf8 tools/gen_act1_v5.py
python -X utf8 tools/gen_act2_v5.py
python -X utf8 tools/gen_act3_v5.py
python -X utf8 tools/gen_act4_v5.py

# Step 6: Unity 搭景、建折纸偶与分幕 Play Mode 无损抓帧（1080p24 MSAA 8x）
# 在 Unity 编辑器中：
#   6a. 确认 Project Settings -> Graphics 使用 Assets/CoffeeMV/Settings/CoffeeMV_V5_RPAsset.asset（MSAA=8, AdditionalLights=8）
#   6b. 菜单/CLI 调用 CoffeeMvSceneV5Builder 构建独立场景 CoffeeShop_MV_v5.unity
#   6c. 菜单/CLI 调用 CoffeeStillRendererV5 出构图静帧核查遮挡与留白
#   6d. 通过 CoffeePlayRecorderV5 分 4 幕（act1..act4）进 Play Mode 渲染至 work/v5/full/act*/frames_1080p/

# Step 7: GPU 分镜自适应光影 + 双半径暖光晕 + 精剪去重影 + ASS 卡拉OK字幕 + 封装母版
python -X utf8 tools/build_master_v5_4.py
# 产出：deliver/coffee_mv_v5_master.mp4 + work/v5/full/full_v5_qa.json

# Step 8: 基于无字幕调色原帧生成 B 站 16:9 & 4:3 双尺寸封面与 240px 缩略图验证
python -X utf8 tools/make_publish_covers_v5.py
```

---

## 2. 给 Agent 的硬性验收清单（每步不得跳过）

| 检查项 | 验收命令 / 证据位置 | 通过红线 |
|---|---|---|
| 词级对齐质量 | `work/audio/lyrics_aligned_v3_mms.json` | `token_mismatches == 0` 且 `silent_starts == 0` |
| URP 8x MSAA 生效 | Unity Console / `render_v5_done.txt` | 必须出现 `urp_msaa=8 rt_aa=8 cam_allowMSAA=True` |
| 12fps 偶奇帧同步 | `work/v5/full/act*/qa.json` | `odd_even_bad_pairs == 0` 且 A-B-A 闪烁 `== 0.0 px` |
| 物理穿模与速度 | `PenetrationScan` + `physics_audit` | 躯干/裙摆/桌面穿模 `0.00 mm`，腕速 `≤ 0.8 m/s`，步速 `≤ 1.2 m/s` |
| 音画同步与响度 | `work/v5/full/full_v5_qa.json` | `av_sync_lag_ms == 0.0`（`corr >= 0.999`），连续 `<-40 dB` = `0 s` |
| 高光与盲审 | 终版 MP4 解码 18 帧抽检 | `RGB >= 252` 占比 `0%`，独立盲审【必须改】= `0` |
| 开源公开前审计 | `python -X utf8 tools/security_and_lyric_audit.py` | `errors=0`（零隐私、零歌词全文、零付费二进制、零超限文件） |

---

## 3. 机器可读流水线摘要（YAML）

```yaml
pipeline: coffee_cafe_dual_cadence_mv
version: "5.4"
resolution: [1920, 1080]
fps: 24
dual_cadence:
  stage_3d_fps: 24
  interior_puppet_fps: 12
  sync_rule: global_even_frame_hold
stages:
  - id: audio_align
    tools: [demucs, tools/align_lyrics_mms_v3.py]
    gate: { token_mismatches: 0, silent_starts: 0 }
  - id: assets_and_textures
    tools: [tools/fetch_phase2_assets.py, tools/gen_v5_textures.py, tools/gen_tv_frames_v5.py]
    gate: { api_cost_cny: 0 }
  - id: motion_and_shots
    tools: [tools/key_lin_full_v5.py, tools/gen_act1_v5.py, tools/gen_act2_v5.py, tools/gen_act3_v5.py, tools/gen_act4_v5.py]
    gate: { max_wrist_mps: 0.8, max_offscreen_walk_mps: 1.2 }
  - id: unity_render
    scripts: [CoffeeMvSceneV5Builder.cs, CoffeePaperPuppetV5Builder.cs, CoffeePilotDriverV5.cs, CoffeePlayRecorderV5.cs]
    gate: { urp_msaa: 8, additional_lights_per_object: 8, odd_even_bad_pairs: 0 }
  - id: master_post_and_encode
    tools: [tools/build_master_v5_4.py]
    gate: { av_sync_lag_ms: 0.0, rgb_ge_252_pct: 0.0, silent_gaps_below_m40db: 0 }
  - id: publish_covers
    tools: [tools/make_publish_covers_v5.py]
    gate: { aspect_ratios: ["16:9", "4:3"], badge_overlap: false }
```
