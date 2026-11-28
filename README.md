# 《咖啡馆的二分之一》双帧率 3D × 折纸纸偶 MV 标准化操作流程（SOP v5.4）

> 一套可复现、**零 AI 生图/生视频费用（API ¥0）**的 Unity 6 + Python 音乐短片工业化制作方案：  
> **台上 24fps 3D 少女驻唱 × 台下 12fps 一拍两折纸纸偶咖啡馆剧场 × 复古 CRT 程序化小电视 × Meta `MMS_FA` 词级强制对齐 × RTX 4060 GPU 分镜电影光影直管。**
>
> **版权边界声明**：本公开仓库包含完整 SOP 手册、工程图纸、原创 C# 搭景/纸偶/录制脚本、原创 Python 管线工具、资源溯源清单及无声/无字幕成品视觉展示；**不包含**原曲音频、歌词全文、商业 Unity 场景包二进制资产与 VRM 角色模型（详见 [THIRD_PARTY.md](THIRD_PARTY.md) 与 [docs/资源来源与获取清单.md](docs/资源来源与获取清单.md)）。

---

## 一、成品视觉展示（无字幕 · 无声动图）

> 完整带音画成片（03:30，1080p24）发布于 B 站 UP 主「理想城Ideal」（投稿后可在此补充 BV 链接）。以下全部展示均直接取自终版 v5.4 GPU 调色无字幕帧。

### 1. 双帧率与核心机关动态片段（无声 GIF）

| 24fps 3D 舞台 → 12fps 折纸偶同手势匹配叠化（`S10→S11`） | 西窗 12fps 剪纸塞纳河与发光轨道游船（`S27`） | 烛光卡座 12fps 纸偶睡颜与红日历 `JEUDI 19`（`S58`） |
| :---: | :---: | :---: |
| ![匹配叠化](showcase/clip_01_match_dissolve_24x12.gif) | ![塞纳河游船](showcase/clip_02_seine_paper_boat_12fps.gif) | ![烛光卡座](showcase/clip_03_candle_booth_12fps.gif) |

### 2. 精选高清剧照（v5.4 终版电影光影）

| S46 · 暖金烛光 3D 舞台特写（24fps） | S03 · 法式咖啡馆全景与剪纸街景（12fps） |
| :---: | :---: |
| ![S46](showcase/still_01_stage_hero.jpg) | ![S03](showcase/still_02_cafe_overview.jpg) |
| **S16 · 折纸偶与 12fps 复古 CRT 程序化小电视** | **S27 · 西窗黄昏剪纸塞纳河与发光游船** |
| ![S16](showcase/still_03_retro_crt_tv.jpg) | ![S27](showcase/still_04_seine_paper_boat.jpg) |
| **S37 · 东吧台手冲双杯与红帽好友** | **S58 · 东南卡座烛光睡颜与周四日历** |
| ![S37](showcase/still_05_barista_p3.jpg) | ![S58](showcase/still_06_booth_jeudi19.jpg) |

### 3. RTX 4060 GPU 分镜自适应光影与双半径暖光晕对比

![光影前后对比](showcase/still_07_lighting_before_after.jpg)

---

## 二、工程图纸（Blueprints）

| 图纸 | 内容说明 |
|---|---|
| [`blueprint/01_pipeline_architecture.png`](blueprint/01_pipeline_architecture.png) | **全流程 SOP 架构总图**：Phase 0–6 端到端输入/输出、脚本编排与终版 5 项硬门禁实测指标 |
| [`blueprint/02_floorplan_measured_v2.png`](blueprint/02_floorplan_measured_v2.png) | **咖啡馆实测平面与避障图纸**：真实 Collider 坐标、紧凑动线圈、悬灯调高与净距核算 |
| [`blueprint/03_dual_cadence_lighting_spec.png`](blueprint/03_dual_cadence_lighting_spec.png) | **双帧率时钟、9 机位分布与光影调色图纸**：24×12fps 全局偶帧同步机制、ST1–ST9 极坐标、URP 零闪烁根因与 10 档调色矩阵 |
| [`blueprint/04_shot_wall_20_keyshots.jpg`](blueprint/04_shot_wall_20_keyshots.jpg) | **20 镜精选全景缩略图墙**：覆盖四幕核心叙事节点、时间码与 24/12fps 节奏标注 |

[![全流程架构图](blueprint/01_pipeline_architecture.png)](blueprint/01_pipeline_architecture.png)

[![双帧率与光影规范图纸](blueprint/03_dual_cadence_lighting_spec.png)](blueprint/03_dual_cadence_lighting_spec.png)

<details>
<summary>展开查看：实测咖啡馆平面图 + 20 镜精选缩略图墙 + B 站 16:9 / 4:3 双尺寸封面方案</summary>

![实测平面图](blueprint/02_floorplan_measured_v2.png)

![20镜缩略图墙](blueprint/04_shot_wall_20_keyshots.jpg)

![三套封面方案](showcase/still_08_covers_16x9_4x3.jpg)

</details>

---

## 三、标准化操作流程（SOP 文档索引）

| 文档 | 核心解决什么问题 |
|---|---|
| [sop/00_总控SOP与阶段门禁.md](sop/00_总控SOP与阶段门禁.md) | 5 条立项铁律、Phase 0–6 执行矩阵、RTX 4060 实测耗时与成片规格 |
| [sop/01_声学测绘与词级对齐.md](sop/01_声学测绘与词级对齐.md) | Demucs 人声分轨、3/4 拍分析、Meta `MMS_FA` 56/56 词级 CTC 对齐与防抢跑 |
| [sop/02_场景测绘与双帧率引擎.md](sop/02_场景测绘与双帧率引擎.md) | 实测 AABB 避障、24×12fps 全局偶帧时钟、URP `MSAA 8x` + `8 灯槽` 彻底消闪烁 |
| [sop/03_折纸纸偶与复古CRT电视管线.md](sop/03_折纸纸偶与复古CRT电视管线.md) | 折纸偶解析 2 骨 IK、连续两段折纸裙 0 穿模、3D 去“伪人”表情、12fps CRT 小电视 |
| [sop/04_后期电影光影与精剪封装.md](sop/04_后期电影光影与精剪封装.md) | GPU 10 档自适应电影调色、双半径暖光晕、清零 16 处重影切点、直管 CRF 14 封装 |
| [sop/05_独立盲审与全量踩坑复盘清单.md](sop/05_独立盲审与全量踩坑复盘清单.md) | 独立盲审方法论 + **28 个真实工程大坑**（现象 → 根因 → 永久修法）与已知残余边界 |
| [sop/AGENT_REPLICATION_GUIDE.md](sop/AGENT_REPLICATION_GUIDE.md) | 写给 AI Agent（Antigravity / Claude / Cursor / Trae）的机器可执行复现命令与 YAML 清单 |

---

## 四、仓库目录结构与核心实测指标

```text
.
├── sop/                           # 7 份核心标准化操作流程与 AI Agent 复现指南
├── blueprint/                     # 4 张高分辨率工程图纸（架构、平面图、双帧率/光影、20 镜图墙）
├── showcase/                      # 8 张无字幕终版剧照/对比图 + 3 段无声 GIF 展示片段
├── docs/                          # 资源来源与获取清单、场景动线实测表、60 镜脱敏分镜表、JSON 规格数据
├── unity/                         # 仅含原创 C# 脚本（搭景/纸偶/驱动/录制）与 URP MSAA 8x 渲染配置
└── tools/                         # 路径可配置的完整 Python 工具链 + 公开前隐私/歌词自动审计器
```

| 验收维度 | v5.4 终版单母版实测值 |
|---|---|
| 规格与体积 | `1920×1080 @ 24fps` · `libx264 CRF 14` · AAC 256k · `210.458 s`（5,051 帧） · `160.01 MB` |
| 制作与 API 成本 | **¥0**（全程本地 GPU/Unity 离线完成，零 AI 生图、零 AI 生视频） |
| 音画同步与响度 | `av_sync_lag_ms = 0.0`（互相关 `corr = 0.99989`），连续 `< -40 dB` 静音洞 = **0 秒** |
| 抗锯齿与双帧率 | `urp_msaa = 8 / rt_aa = 8`，12fps 偶奇帧坏对 **`0 / 1,507`**，A-B-A 细线闪烁 **`0.0 px`** |
| 物理穿模与高光 | 3D 躯干/双臂与纸偶坐姿穿桌/穿垫均 **`0.00 mm`**；全片 `RGB ≥ 252` 死白溢出 **`0%`** |
| 盲审验收 | 终版 MP4 解码 18 帧独立盲审后期层 **0【必须改】** |

---

## 五、快速复现（支持零商业资产独立跑通）

完整步骤见 [sop/AGENT_REPLICATION_GUIDE.md](sop/AGENT_REPLICATION_GUIDE.md) 与 [docs/资源来源与获取清单.md](docs/资源来源与获取清单.md)：

```bash
pip install -r requirements.txt
python -X utf8 tools/setup_linsing_bridge.py --clone   # 同步开源 SingDriver / MicStand 到 unity/Assets/MV/
python -X utf8 tools/smoke_test_pipeline.py            # 零版权素材一键端到端验证 Python 全管线（8/8 步）

python -X utf8 tools/fetch_phase2_assets.py            # 一键拉取 Poly Haven CC0 12模型 + 3套 PBR 材质
python -X utf8 tools/gen_v5_textures.py                # 生成法式黑板/日历/海报/窗外剪纸贴图
python -X utf8 tools/gen_tv_frames_v5.py               # 生成 12fps 复古 CRT 小电视四套频道帧
# 自备 audio/song.wav 与 work/audio/lyrics_input.json（模板见 docs/data/lyrics_input.example.json）后：
python -X utf8 tools/align_lyrics_mms_v3.py            # Meta MMS_FA 词级强制对齐
python -X utf8 tools/make_face_full_v4.py && python -X utf8 tools/key_lin_full_v5.py
python -X utf8 tools/gen_act1_v5.py && python -X utf8 tools/gen_act2_v5.py && python -X utf8 tools/gen_act3_v5.py && python -X utf8 tools/gen_act4_v5.py
# Unity 6000.3.28f1 打开 unity/，点菜单 CoffeeMV -> 1. One-Click Build Full V5 Scene（无商业包自动建免费白模外壳）
# 渲完四幕 1080p PNG 后：
python -X utf8 tools/build_master_v5_4.py              # GPU 电影调色 + 暖光晕 + 精剪 + 封装母版
```

> **复现边界说明**：本仓库已通过独立临时目录自动化 Python 全管线烟雾测试（`smoke_test_pipeline.py`）；未购商业咖啡馆包时，`CoffeeStandaloneCafeShellBuilder.cs` 可自动搭建同坐标免费程序化咖啡馆外壳跑通全流程（墙面软装精细度低于原片商业包）。上传或二次开源前请跑 `python -X utf8 tools/security_and_lyric_audit.py` 确认零隐私、零歌词、零超限文件。

---

## 六、许可协议

- 全部原创代码（`tools/`、`unity/Assets/CoffeeMV/**/*.cs`）：**MIT License**，见 [LICENSE](LICENSE)。
- 全部原创文档、SOP 手册、图纸与展示图（`sop/`、`docs/`、`blueprint/`、`showcase/`）：**CC BY 4.0**，见 [LICENSE-ASSETS.md](LICENSE-ASSETS.md)。
- 第三方资产与音乐版权归属见 [THIRD_PARTY.md](THIRD_PARTY.md)。
