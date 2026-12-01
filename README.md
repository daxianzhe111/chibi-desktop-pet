# chibi-desktop-pet

一个适用于 Windows 的小型桌面宠物。使用 C# 和 WPF 绘制透明窗口，支持鼠标视线跟随、眨眼、点击跳跃和爱心、拖动、皮肤切换与独立命名。

切换到不喜欢的自定义皮肤后，右键选择“删除当前自定义皮肤…”并确认，即可移除。删除后自动切回默认皮肤；内置皮肤不能删除。删除的文件会保留在本机 `skins/.deleted` 备份目录，不会再次出现在皮肤列表中。

每个皮肤的名字会分别保存。名字标签从皮肤提取主题颜色。仓库内的蓝色、紫色和橙色示例宠物由代码绘制。

![三款原创示例宠物](docs/preview.png)

可选的本地 AI 功能将导入图片重绘成 Q 版动漫形象，再进行人物分割和双眼定位。重绘会调整部分造型和服装细节，界面提供强度调节、原图导入和眼睛位置校准。

基础桌宠需要 Windows 10 或 Windows 11、.NET Framework 4.8。编译使用 Windows 自带的 C# 编译器。

在项目目录打开 PowerShell，运行以下命令。

```powershell
.\Build.ps1
.\dist\ChibiDesktopPet.exe
```

右键桌宠可以选择皮肤、修改当前皮肤的名字、调整大小、打开自定义皮肤窗口或退出。左键点击触发跳跃和爱心，按住左键拖动位置。可为生成的可执行文件创建 Windows 桌面快捷方式。

本地 AI 功能需要另行安装 Python 3.14，以及支持 CUDA 12.8 的 NVIDIA 显卡和驱动。已验证的硬件为 8 GB 显存的 RTX 5060 Laptop GPU。安装模型及运行库约占 8 GB 磁盘空间，生成时会临时占用较多内存和显存。

先完成编译，然后在项目目录运行以下命令。

```powershell
.\scripts\Setup-AI.ps1
```

安装脚本在 dist 目录创建独立的 Python 环境，从 PyTorch 官方源安装显卡运行库，并从模型发布者的 Hugging Face 仓库下载权重。模型通过 models/SOURCES.json 中的 SHA-256 校验后才会安装到最终位置。已有校验通过的文件可直接复用。

安装完成后，从右键菜单打开“自定义皮肤”，选择或拖入图片。默认保留原图，只抠图和定位眼睛。可手动开启 Q 版重绘，默认强度 0.30；低强度更接近原图，但无法保证角色完全一致。点击“保存并使用”将皮肤加入菜单。

模型加载启用了离线选项，图像在本机处理。生成皮肤无需 API Key，也没有在线 token 计费。安装阶段需要网络，模型文件首次下载可能较慢。

皮肤图片、名字和运行环境保存在 dist 下。该目录已由 .gitignore 排除。发布自己的衍生项目时，请检查素材授权和待提交文件。

Python 依赖清单采用 Diffusers 0.43.0 和 Transformers 5.24.1。它们替代了原型阶段的旧版本依赖。依赖版本仍需跟随上游安全公告维护。权重文件校验说明文件与预期版本一致，完整的软件安全仍依赖运行库、系统和输入文件的安全性。

项目源码与代码绘制的示例宠物采用 MIT 许可证。第三方模型与库分别遵循发布者自己的许可证，相关声明放在 licenses 目录。模型权重通过安装脚本获取。

本地 Q 版重绘使用 FlatpieceCore A1400，人物分割使用 Anime Segmentation，双眼定位使用 Anime Eye Detection。来源、文件名与校验值记录在模型清单。[FlatpieceCore](https://huggingface.co/konapieces/FlatpieceCore) · [Anime Segmentation](https://huggingface.co/skytnt/anime-seg) · [Anime Eye Detection](https://huggingface.co/deepghs/anime_eye_detection)

源码目录为 src，Build.ps1 负责基础桌宠编译，scripts/Setup-AI.ps1 负责可选 AI 环境安装，scripts/download_models.py 负责模型下载与校验。


## 在软件中使用 GPT 生成皮肤

右键桌宠 → 自定义皮肤 → 将“生成方式”改为“GPT 生成” → 填写自己的 OpenAI API Key → 选择图片、原图完整程度和画质 → 点击“GPT 生成（上传图片并计费）”。生成完成后预览，必要时手动校准双眼，最后点击“保存并使用”。选择图片、修改设置和预览不会自动调用付费 API；再次点击生成会发起新的计费请求。

图片和补充描述会发送到官方 `https://api.openai.com/v1/images/edits`。默认图像模型为 `gpt-image-2.5-sunburst`，可选择 `gpt-image-2.5-flare` 或 `gpt-image-1.5`，默认标准画质，每次请求一张透明背景 PNG。`gpt-image-1.5` 使用高输入保真度。真实访问权限和价格以 OpenAI 控制台为准；ChatGPT 订阅和 API 单独计费。程序没有内置共享 Key，也不读取聊天登录状态。

默认仅在当前窗口使用 Key；勾选“在本机加密保存 API Key”后，使用 Windows DPAPI 当前用户加密，保存于 `%LOCALAPPDATA%/ChibiDesktopPet/gpt-settings.xml`。取消勾选并保存设置可移除保存的密钥。Key 通过子进程环境传递，不放在命令行、皮肤或项目文件中。加密用于本机保存，不能防止同一用户权限下的恶意程序读取。

GPT 模式不运行本地扩散模型，不需要 CUDA 或下载 IP-Adapter。生成后自动保留原始结果到程序旁的 `generated/`；该目录由 Git 排除。眼睛识别仍在本地进行；模型缺失或识别失败时可以手动校准。请求错误、超时均不自动重试，以免重复计费。网络中断或关闭窗口时，服务器可能仍处理请求并计费；先检查 API 控制台，再决定是否重新生成。

已有完整 AI 环境的用户无需重新安装。仅使用 GPT 的新用户可安装较小的本地识别环境：

```powershell
.\Build.ps1
.\scripts\Setup-GPT.ps1
.\dist\ChibiDesktopPet.exe
```

该安装只包含图像处理和 ONNX 运行库，并默认下载约 44 MB 的眼睛模型；不下载本地重绘权重。可使用 `-SkipEyeModel` 跳过下载并手动定位眼睛。

实现依据：[OpenAI 图像生成说明](https://developers.openai.com/api/docs/guides/image-generation)、[图像编辑接口](https://developers.openai.com/api/reference/python/resources/images/methods/edit)。模拟请求、错误处理和结果保留测试：`dist/ai-runtime/Scripts/python.exe tests/test_gpt.py`。开发环境没有使用真实 API Key 发起付费请求，因此真实账号权限、联网和生成效果需由用户首次调用确认。

## 本地人物补全与参考图约束（实验功能）

在自定义皮肤窗口先选择原图完整程度：“完整人物”不补全，“半身人物”补下半身，“只有头像”补身体。当前仅支持向下补全，不修复缺失头顶或左右身体。可以填写缺失服装的英文描述。补全阶段只生成下方遮罩区域，已有上方区域会从输入画布复制回来；边界附近会融合。第二步可选择转换 Q 版，参考图约束通过 IP-Adapter Plus 引导角色特征，不能保证服装、脸和体型完全一致。缺失部分本来不可见，只能推测。

原有模型用于局部补绘，不是专门训练的扩图模型；复杂姿势、头像转全身仍可能出现接缝、比例或肢体问题。点击“查看第一步补全结果”可检查转 Q 版前的中间结果。生成结果由图像检查器检查，失败时不会保存为皮肤。

参考图功能需另行安装约 2.63 GB 权重。运行基础 AI 安装后，在自定义皮肤窗口点击“安装参考图组件”，联网下载官方发布的 Safetensors 文件并校验 SHA-256。也可以运行：

```powershell
.\dist\ai-runtime\Scripts\python.exe .\dist\setup_reference.py
```

完成后勾选“参考原角色”并点击“重新智能识别”。也可以关闭参考图约束，单独尝试现有模型的补全。8 GB 显存设备会在提取参考特征后释放视觉编码器，补全和 Q 版转换按顺序执行。模型未下载时，程序会提示缺少组件；不会静默降级为无参考生成。

IP-Adapter 源自 [Tencent AI Lab 的 IP-Adapter](https://github.com/tencent-ailab/IP-Adapter)，发布权重来自 [h94/IP-Adapter](https://huggingface.co/h94/IP-Adapter)，采用 Apache-2.0。额外文件清单在 `models/REFERENCE-SOURCES.json`。联网权限受限的环境需要由用户在本机运行安装入口。尚未在本环境验证参考图权重的完整推理效果。本机无参考的补全测试跑到图像检查阶段，但测试样例未通过检查，尚无验证成功的补全成品，应视为实验功能。
