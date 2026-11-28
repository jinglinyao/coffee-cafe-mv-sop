# 第三方资源与版权边界声明（Third-Party Assets & Copyright Notice）

本仓库仅开源作者原创的**标准化操作流程（SOP）、程序化搭景与折纸偶 C# 脚本、Python 管线工具、URP 渲染配置、实测图纸及无声/无歌词的视觉展示帧**。

以下第三方受版权或商业许可保护的资源**均不包含在本仓库中**，复现时需按 `docs/资源来源与获取清单.md` 自行获取或替换：

| 类别 | 名称 | 来源 / 权利方 | 许可与本仓库处理方式 |
|---|---|---|---|
| 原曲音频与歌词 | *Je ne sais pas choisir*（2006） | Emily Loizeau / 版权方 | **不包含**音频文件与歌词全文；用户需自备合法音频与歌词文本 |
| 基础咖啡馆室内场景 | Coffee Shop Interior（商业场景包） | Unity Asset Store（Leartes Studios 等商业包） | **不包含**商业网格、贴图与场景文件；复现者可自行购买同名场景包，或用任意写实/免费咖啡馆室内资产按 `docs/data/layout_spec_v2.json` 坐标适配 |
| 3D 演唱角色模型 | `lin.vrm`（VRM 1.0 人形模型） | VRoid Studio 自建导出（见 `lin-sing-agent`） | **不包含** `.vrm` 二进制模型；可使用 VRoid Studio 导出任意标准 VRM 1.0 角色模型 |
| 3D 静物与 PBR 材质 | 12 款模型 + 3 套 PBR 贴图（清单见 `docs/data/polyhaven_manifest.json`） | [Poly Haven](https://polyhaven.com/) | **CC0 1.0 Public Domain**；本仓库提供 `tools/fetch_phase2_assets.py` 一键在线拉取并自动转 URP 贴图，不直接囤积二进制模型 |
| 纸张与卡纸 PBR 贴图 | `Paper001` / `Paper006` / `Cardboard004` | [ambientCG](https://ambientcg.com/) | **CC0 1.0 Public Domain**；按清单从官网免费下载 |
| Unity 依赖包 | UniVRM `v0.131.4` / uLipSync `v3.1.5` / URP `17.3.0` | GitHub / Unity Package Manager | 开源/官方 UPM 包，已声明在 `unity/Packages/manifest.json` |
| 语音分轨与词级对齐模型 | Demucs (`htdemucs`) / Meta `MMS_FA` (`torchaudio`) | Meta Research / PyTorch | MIT / Apache-2.0 开源推理模型，首次运行时自动从官方缓存下载 |
| 字幕与封面字体 | Noto Serif SC / Noto Sans SC / 系统衬线与花体 | Google Fonts (OFL) / OS 内置字体 | **不包含**字体二进制文件；复现时按 `docs/资源来源与获取清单.md` 安装或替换 |
