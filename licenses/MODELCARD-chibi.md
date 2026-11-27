---
license: creativeml-openrail-m
language:
- ja
- en
library_name: diffusers
tags:
- art
- artwork
- girl
- stable-diffusion
---

# ▼ モデルの詳細 (Model Details)
<details>
<summary>FlatpieceCore_A1400</summary>
<div>

![](images/A1400/logo.png)

# ▼ 本モデルの概要 (Overview of this model)

本モデルは<a href="https://huggingface.co/spaces/CompVis/stable-diffusion-license" target="_blank">CreativeML OpenRAIL-M</a>ライセンスの訓練モデル、SD1.5追加学習モデルのみを使用したマージモデルになります。<br>
アニメ塗りのようなタッチと、はっきりとした輪郭線が特徴的なモデルです。<br>
特に、ちびキャラ系の描写を得意としています。<br>
クオリティ系のLoRAやLyCORISを使用せずとも、ある程度精細な表現ができるよう調整しています。<br>

This model will be a merged model, using only the training model and SD1.5 additional learning model from the CreativeML OpenRAIL-M license.<br>
The model is marked by a touch of anime-like paint and clear outlines.<br>
This model is good at chibi character type rendering.<br>
Adjustments are made to achieve a certain degree of detailed expression without the use of quality systems LoRA or LyCORIS.<br>


# ▼ 推奨設定 (Recommended settings)

- Sampler: DPM++ 2M Karras
- Step: 35 - 40
- CFG scale: 10 - 11
- Denoising strength: 0.55 - 0.6
- Clip skip: 2
- Hires upscale: 2
- Hires steps: 15 - 20
- Hires upscaler: R-ESRGAN 4x+ Anime6B
- VAE: <a href="https://huggingface.co/konapieces/LastpieceCore/blob/main/vae/lastpiece.vae.brightness.safetensors" target="_blank">lastpiece.vae.brightness</a>

# ▼ 推奨プロンプト (Recommended prompts)
- 複雑なクオリティプロンプトは推奨しません。<br>
(e.g.) best quality, masterpiece, 8k wallpaper ... etc<br>

- Complex quality prompts are not recommended!<br>
(e.g.) best quality, masterpiece, 8k wallpaper ... etc<br>

# ▼ 出力サンプル (Sample)

[Prompt]<br>

```
1 girl,solo,orange eyes,happy,silver hair, long hair, bangs,
hair_ornament, puffy_sleeves, shirt, short_sleeves, suspenders
```

[Negative prompt]<br>
```
EasyNegativeV2,(worst quality:1.5),(low quality:1.5),(normal quality:1.5)
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1400/sample1.png" width="512">
<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1400/sample2.png" width="512">

----
# ▼ マージ使用モデル (Base model)

LastpieceCore_S1018 (konapieces) - https://huggingface.co/konapieces/LastpieceCore<br>
SDHK v3.0 / v4.0 (hakoniwa) - https://civitai.com/models/82813/sdhk<br>
LittleStepMix_A (sazyou-roukaku) - https://huggingface.co/sazyou-roukaku/LittleStepMix<br>
flat2 / bigeye2 (2vXpSwA7) - https://huggingface.co/2vXpSwA7/iroiro-lora/tree/main/release<br>

</div>
</details>

<details>
<summary>FlatpieceCore_A1653/A1653r2</summary>
<div>

![](images/A1653/logo.png)

# ▼ 本モデルの概要 (Overview of this model)

本モデルは<a href="https://huggingface.co/spaces/CompVis/stable-diffusion-license" target="_blank">CreativeML OpenRAIL-M</a>ライセンスの訓練モデル、SD1.5追加学習モデルのみを使用したマージモデルになります。<br>
A1400の出力で、ラフ線描写が目立っており、キャラクターの際立ちやシャープさが発揮できないのが大きな欠点でした。<br>
そちらを微調整し、出力の安定さを向上させたモデルになります。<br>
また、本モデルは指の崩壊の大幅な低減も実現しており、非常に安定性の高いモデルとなっております。<br>
<br>
A1400と同様に、全体的にベタ塗り風な感じがあるフラット調で、輪郭線ははっきり、くっきりと描画されます。<br>
まさにアニメスタイル！を目指したモデルです。<br>
<br>
"A1400" output had a noticeable rough line depiction, and a major drawback was that the characters did not stand out or show sharpness.<br>
This model has been fine-tuned to improve the stability of the output. <br>
This model also achieves a significant reduction in finger collapse, making it a very stable model.<br>
<br>
It has a flat tone with an overall solid coloring style, and outlines are drawn clearly and sharpness.<br>
This model pursues an anime style.<br>


# ▼ 推奨設定 (Recommended settings)

- Sampler: DPM++ 2M Karras
- Step: 30 - 35
- CFG scale: 9.0 - 11.0
- Denoising strength: 0.55 - 0.6
- Clip skip: 2
- Hires upscale: 2
- Hires steps: 15 - 18
- Hires upscaler: R-ESRGAN 4x+ Anime6B
- ENSD (Eta noise seed delta): 31337
- VAE: <a href="https://huggingface.co/konapieces/LastpieceCore/blob/main/vae/lastpiece.vae.brightness.safetensors" target="_blank">lastpiece.vae.brightness</a>
- Embeddings: EasyNegativeV2 , negative_hand
- Extensions : FreeU, Tiled VAE, Tiled Diffusion

# ▼ 出力サンプル (Sample)

[Prompt]<br>

```
kawaii,cute,1 girl, solo,cranberry hair, pixie cut, bangs, hair ornament,red eyes,
point finger,close view, from adove,serious,Oversized cardigan with patch pockets and a hood,
large breasts,
BREAK
simple background
```

[Negative prompt]<br>
```
EasyNegativeV2,negative_hand-neg,(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),
(grayscale),(watermark),(white letters),signature,username,text,error,(manicure),(nsfw)
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1653/sample1.png" width="512">
<div align="center">FlatpieceCore A1653 Sample</div>

[Prompt]<br>

```
kawaii,cute,1 girl, solo,lilac hair, bob, bangs, hair ornament,cranberry eyes,
jump,close view, from side,tongue-tied,Button-up cardigan with lace trim and a Peter Pan collar,
large breasts,
```

[Negative prompt]<br>
```
EasyNegativeV2,negative_hand-neg,(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),
(grayscale),(watermark),(white letters),signature,username,text,error,(manicure),(nsfw)
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1653/sample2.png" width="512">
<div align="center">FlatpieceCore A1653r2 Sample</div>

</div>
</details>

<details>
<summary>FlatpieceCore_A1823</summary>
<div>

![](images/A1823/logo.png)

# ▼ 本モデルの概要 (Overview of this model)

本モデルは<a href="https://huggingface.co/spaces/CompVis/stable-diffusion-license" target="_blank">CreativeML OpenRAIL-M</a>ライセンスの訓練モデル、SD1.5追加学習モデルのみを使用したマージモデルになります。<br>
FlatpieceCore A1823は、FlatpieceCore A1653の改良モデルになります。<br>
前モデルの課題であった、アニメ調描写の強化を目指したモデルです。<br>
A1653よりも更に、アニメ調描写が強化されています。<br>
<br>
FlatpieceCore A1823 is an improved model of FlatpieceCore A1653.<br>
This model aims to strengthen the depiction of anime tone, which was an issue with the previous model.<br>
It has more enhanced anime style than A1653.<br>

# ▼ 推奨設定 (Recommended settings)

- Sampler: DPM++ 2M Karras
- Step: 30 - 35
- CFG scale: 9.0 - 11.0
- Denoising strength: 0.55 - 0.65
- Clip skip: 2
- Hires upscale: 2
- Hires steps: 15 - 18
- Hires upscaler: R-ESRGAN 4x+ Anime6B
- ENSD (Eta noise seed delta): 31337
- VAE: vae-ft-mse-840000-ema-pruned
- Embeddings: EasyNegativeV2 , negative_hand
- Extensions : FreeU, Tiled VAE, Tiled Diffusion

# ▼ 出力サンプル (Sample)

[Prompt]<br>

```
4k wallpaper,highres,kawaii,cute,1 girl, solo,((maroon hair, high top fade,sepia eyes):1.1),
close view,from adove,looking at viewer ,[arrogant],
((Bow-neck satin blouse with a deep V-neckline and long sleeves):1.1),
large breasts,posing,
BREAK
white background
```

[Negative prompt]<br>
```
EasyNegativeV2,negative_hand-neg,(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),
(grayscale),(watermark),(white letters),signature,username,text,error,(manicure),(nsfw)
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1823/sample1.png" width="512">

[Prompt]<br>

```
4k wallpaper,highres,kawaii,cute,1 girl, solo,((bisque hair, ombre,garnet eyes):1.1),
close view,from below,looking at another ,[weary],((Wrap dress with floral print ):1.1),
large breasts,
posing,
BREAK
white background
```

[Negative prompt]<br>
```
EasyNegativeV2,negative_hand-neg,(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),
(grayscale),(watermark),(white letters),signature,username,text,error,(manicure),(nsfw)
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1823/sample2.png" width="512">

</div>
</details>

<details>
<summary>FlatpieceCore_A1840 (Final)</summary>
<div>

![](images/A1840/logo.png)

# ▼ 本モデルの概要 (Overview of this model)

本モデルは<a href="https://huggingface.co/spaces/CompVis/stable-diffusion-license" target="_blank">CreativeML OpenRAIL-M</a>ライセンスの訓練モデル、SD1.5追加学習モデルのみを使用したマージモデルになります。<br>
FlatpieceCore A1840は、FlatpieceCore A1823の改良モデルになります。<br>
輪郭線をしっかりと描写するように改良し、しっかり目のアニメ調モデルとなっています。<br>
今回、推奨VAEを焼き込んだbaked VAEバージョンも製作しているので、是非使ってみてください。<br>
<br>
FlatpieceCore A1840 is an improved model of FlatpieceCore A1823.<br>
It has been improved to depict outlines well and has become a solid, anime model.<br>
I have also produced a baked VAE version with the recommended VAE, so please try it.<br>

# ▼ 推奨設定 (Recommended settings)

- Sampler: DPM++ SDE Karras
- Step: 30 - 35
- CFG scale: 9.5 - 10.5
- Denoising strength: 0.55 - 0.65
- Clip skip: 2
- Hires upscale: 3
- Hires steps: 15 - 18
- Hires upscaler: R-ESRGAN 4x+ Anime6B
- ENSD (Eta noise seed delta): 31337
- VAE: vae-ft-mse-840000-ema-pruned, lastpiece.vae.contrast, none
- Embeddings: EasyNegativeV2 , negative_hand
- Extensions : FreeU, Tiled VAE, Tiled Diffusion

# ▼ 出力サンプル (Sample)

[Prompt]<br>

```
kawaii,cute,(1 girl,solo),((wine hair, bobcut,caramel eyes):1.1), large eyes,
[smile, open mouth ],close view,from side,looking at viewer ,((High-cut bikini with cheeky bottoms):1.1),
large breast,(selfie),
BREAK
((bokeh,night):1.2),
```

[Negative prompt]<br>
```
EasyNegativeV2,[:(negative_hand-neg:1.27):19],inaccurate limb,floating_limbs,Torso length,interlocked fingers,ugly fingers,deformed fingers,extra hands,
extra fingers,fused fingers,split arms,fused arms,detached arm,bad arms,extra arm,distorted arm,bad anatomy,bad body,extra legs,missing leg,split legs,
bad legs,ugly,deformed mutated disfigured,missing limb,bad hands,bad anatomy,missing fingers,extra digit,fewer digits,(manicure),(nsfw),(lipgloss),
(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),(grayscale),(watermark),(white letters),signature,username,text,error,body muscles,
(lip),vegetable
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1840/sample1.png" width="512">

[Prompt]<br>

```
kawaii,cute,(1 girl,solo),((creamsicle hair, bobcut,chartreuse eyes):1.1), large eyes,[smile, close mouth ],
close view,dutch angle,looking to the side ,((High-cut bikini with cheeky bottoms):1.1),
large breast,(selfie),
BREAK
((simple background ,night):1.2),
```

[Negative prompt]<br>
```
EasyNegativeV2,[:(negative_hand-neg:1.27):19],inaccurate limb,floating_limbs,Torso length,interlocked fingers,ugly fingers,deformed fingers,extra hands,
extra fingers,fused fingers,split arms,fused arms,detached arm,bad arms,extra arm,distorted arm,bad anatomy,bad body,extra legs,missing leg,split legs,
bad legs,ugly,deformed mutated disfigured,missing limb,bad hands,bad anatomy,missing fingers,extra digit,fewer digits,(manicure),(nsfw),(lipgloss),
(worst quality:1.5),(low quality:1.5),(normal quality:1.5),(monochrome),(grayscale),(watermark),(white letters),signature,username,text,error,body muscles,
(lip),vegetable
```

<img src="https://huggingface.co/konapieces/FlatpieceCore/resolve/main/images/A1840/sample2.png" width="512">

</div>
</details>

----

# ▼ 免責事項 (Disclaimer)

- 本モデルを使用して作成された画像に関しては、個々の利用者に委ねておりますので、生成された画像に関する如何なる問題や係争について、モデル製作者は一切の責任を負いません。
- 本モデルはアダルトコンテンツを目的とした用途を想定しておりません。成人向けコンテンツを生成し、発生した問題についてはモデル製作者は一切の責任を負いません。
- ライセンスに関して問題が発生した場合は、本モデルを予告なく削除させて頂く可能性があります。ご了承ください。
- 犯罪への利用や医療用などの専門的な用途への使用は禁止されております。ライセンス不履行による過失については、モデル製作者は一切の責任を負いません。
- CreativeML OpenRAIL ライセンスの特性上、モデル及び派生モデルにおける販売を許可しておりますが、現状オープンアクセスライセンスである為、モデルの販売は推奨致しません。著作者に無断でモデル販売を行った際に生じたいかなる問題もモデル製作者は一切責任を負いません。
<br>
- The model creator assumes no liability for any problems or disputes related to the images created using this model.
- This model is not intended for use with adult content. The model creator assumes no liability for any problems that may occur as a result of generating adult-oriented content.
- In the event of any licensing issues, this model may be removed without notice. We appreciate your understanding.
- Use for criminal offenses or for professional purposes such as medical use is prohibited. The model maker is not liable for any negligence due to non-fulfillment of the license.
- The CreativeML OpenRAIL license permits the sale of models and derivatives, but does not recommend the sale of models because it is currently an open access license. The creator of the model will not be held responsible for any problems that may arise from the sale of the model without the author's permission.

---
# ▼ モデルライセンス (Model License)

このモデルはオープンアクセスであり、すべての人が利用できます。CreativeML OpenRAIL-M ライセンスにより、権利と使用方法がさらに規定されています。<br>
CreativeML OpenRAIL ライセンスでは、次のことが規定されています。<br>

1. モデルを使用して、違法または有害な出力またはコンテンツを意図的に作成または共有することはできません。<br>
2. 作成者は、あなたが生成した出力に対していかなる権利も主張しません。あなたはそれらを自由に使用でき、ライセンスに設定された規定に違反してはならない使用について説明責任を負います。<br>
3. 重みを再配布し、モデルを商用および/またはサービスとして使用することができます。<br>
その場合、ライセンスに記載されているのと同じ使用制限を含め、<br>
CreativeML OpenRAIL-M のコピーをすべてのユーザーと共有する必要があることに注意してください。 (ライセンスを完全にかつ慎重にお読みください。) <br>
[こちら](https://huggingface.co/spaces/CompVis/stable-diffusion-license)からライセンス全文をお読みください。<br>


This model is open access and available to all, with a CreativeML OpenRAIL-M license further specifying rights and usage. The CreativeML OpenRAIL License specifies:<br>

1. You can't use the model to deliberately produce nor share illegal or harmful outputs or content<br>
2. The authors claims no rights on the outputs you generate, you are free to use them and are accountable for their use which must not go against the provisions set in the license<br>
3. You may re-distribute the weights and use the model commercially and/or as a service. <br>
If you do, please be aware you have to include the same use restrictions as the ones in the license and share a copy of the CreativeML OpenRAIL-M to all your users (please read the license entirely and carefully) <br>
Please read the full license [here](https://huggingface.co/spaces/CompVis/stable-diffusion-license)<br>

---
# ▼ 製作者 (The creator of this model)

とーふのかけら(konapieces)<br>
twitter: <a href="https://twitter.com/konapieces" target="_blank"> @konapieces</a><br>
Website: <a href="https://lit.link/konapieces" target="_blank">https://lit.link/konapieces</a>

---
