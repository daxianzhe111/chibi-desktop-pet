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
