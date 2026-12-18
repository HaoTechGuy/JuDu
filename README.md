<h1 align="center">
  <img src="web/judu.svg" width="80" height="80" alt=""><br>
  句读 · JuDu
</h1>

<p align="center"><strong>每个词都查过了，还是读不懂原句。追问几轮，又忘了最初想问什么。</strong></p>

<p align="center">句读是一款 Windows 悬浮阅读器。读教材、论文和技术文档时，原文、释义和追问都留在同一个主题里。</p>

<p align="center">
  <a href="https://github.com/HaoTechGuy/JuDu/releases/latest"><img alt="最新版本" src="https://img.shields.io/github/v/release/HaoTechGuy/JuDu?style=flat&amp;logo=github&amp;color=087F68&amp;labelColor=213E3A&amp;label=Release"></a>
  <a href="https://github.com/HaoTechGuy/JuDu/actions/workflows/windows.yml"><img alt="Windows 构建状态" src="https://img.shields.io/github/actions/workflow/status/HaoTechGuy/JuDu/windows.yml?branch=main&amp;style=flat&amp;logo=githubactions&amp;logoColor=white&amp;label=Build&amp;labelColor=213E3A"></a>
  <a href="#开始阅读"><img alt="Windows 10 和 11 x64" src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-28678A?style=flat&amp;labelColor=213E3A"></a>
  <a href="https://github.com/HaoTechGuy/JuDu/releases"><img alt="GitHub Releases 文件累计下载次数" src="https://img.shields.io/github/downloads/HaoTechGuy/JuDu/total?style=flat&amp;label=Downloads&amp;color=28678A&amp;labelColor=213E3A"></a>
</p>

<p align="center">
  <a href="https://github.com/HaoTechGuy/JuDu/releases/download/v1.9.0/JuDu-1.9.0-x64.msi"><img src="docs/assets/installer.svg" width="184" height="54" alt="下载安装版 · MSI · 64.8 MiB"></a>
  <a href="https://github.com/HaoTechGuy/JuDu/releases/download/v1.9.0/JuDu-1.9.0-portable.zip"><img src="docs/assets/portable.svg" width="184" height="54" alt="下载便携版 · ZIP · 38.65 MiB"></a>
</p>

<p align="center">
  <a href="#为什么需要句读">使用场景</a>　·　<a href="#开始阅读">快速开始</a>　·　<a href="docs/使用说明.md">使用指南</a>　·　<a href="docs/版本说明.md">更新记录</a>　·　<a href="docs/开发与发布.md">本地构建</a>　·　<a href="https://github.com/HaoTechGuy/JuDu/issues">反馈问题</a>
</p>

<picture>
  <source media="(max-width: 680px)" srcset="docs/assets/reading-narrow.png">
  <img src="docs/assets/reading.png" alt="原文中点选“梯度”查看释义。追问树展示同一个主题的两次拾取和两次追问，金色连线表示第 2 问引用了第 1 问。">
</picture>

## 为什么需要句读？

### 🎓 假如你是学生

复习时，你背熟了“梯度”的定义。可同学问起**优化器究竟怎么用梯度调整参数**，你又得翻开课本。

选中课本里的原句，句读会标出“谁在调整”“根据什么”“调整什么”。点击“梯度”，看它在句中起什么作用，再请句读举一个可以亲手验算的例子。

### 🔬 假如你是科研工作者

论文摘要说一种方法“收敛更快”。你准备在组会上介绍它，才发现**对比方法、实验条件和误差标准分散在好几页**。换成自己的问题，这个结论还适用吗？

用「继续拾取」把摘要、实验设置和结果放进同一个主题。写下自己的实验条件，引用前面的回答，追问“哪些条件发生了变化？”准备组会时，点击综合答案里的编号，回看每次问答并核对原文。

### ✍️ 假如你是内容从业者

你在写一期科普视频的口播稿。资料里说“学习率过大时，参数可能越过最低点”，念出来却成了“学习率过大时，参数就会越过最低点”。**把“可能”改成“就会”，这句话还准确吗？**

选中原句，追问“在什么条件下会越过？能举个反例吗？”定稿前把整个主题导出为 Markdown，对照原文、解释和算例，检查哪些条件必须讲给观众听。

### 💻 假如你是工程师

**请求超时后，能不能再发一次？** 你打开接口文档，本来只想确认这一点。查着查着，从重试次数问到了幂等键，又问到有效期。等你弄懂最后一个词，最初的问题还悬着。

每次追问后，综合答案都会更新，原来的问答也会保留。沿着追问树回到关于超时的那一问，选择「从这里问」，接着问“如果幂等键已经过期呢？”

### 🌐 假如你是技术译者

同一本仿真软件手册里，配置表和电磁求解器的说明中都出现了 **field**。什么时候该译成“字段”，什么时候该译成“场”？

选中完整原句，分别选择「计算机」或「电磁学」。结合句读给出的术语释义和整句意思，看看这个词具体指什么，再决定译法。

### 📊 假如你在读财报

报告里写着“净利润增长，经营现金流下降”。**这两项为什么会往相反的方向变化？** 你找到了管理层的解释，还想知道哪些数字能支持这个说法。

选择「金融」和「财报精读」，在「查资料」里加上附注原文和页码。接着用「数字核对」检查期间、单位和计算基数，展开「事实来源」逐条核对摘录。内置摘要仅用于解释概念，公司的实际情况请查原始披露。

## 从“梯度是什么”到“为什么是 1.4”

> 训练时，**优化器**根据**梯度**调整**模型参数**。

选中这句话，按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>J</kbd> 唤出句读。选择「人工智能」并点击「解读」，再点击带下划线的「梯度」，从这个词开始追问。

<details>
<summary><strong>第 1 问　梯度和预测误差有什么区别？</strong></summary>

预测误差描述预测值与真实值相差多少。梯度描述每个参数发生微小变化时，损失会怎样变化。优化器据此决定参数的更新方向。

点击「继续拾取」，在同一主题里解读下一句“学习率过大时，参数可能越过损失函数的最低点”。打开「更多」，选择「引用回答」并选中第 1 问，接下来就可以沿用刚才对梯度的解释。

</details>

<details open>
<summary><strong>第 2 问　学习率取 0.8，一步会走到哪里？</strong>　<sub>引用第 1 问</sub></summary>

设损失函数为 $L(x)=(x-2)^2$。从 $x=3$ 出发，梯度为 $L'(3)=2$。把梯度和学习率代入更新公式。

> $x_1 = 3 - 0.8 \times 2 = 1.4$

这一步从 3 走到 **1.4**，越过了最低点 2。原句只说优化器根据梯度调整参数。**1.4 这个结果取决于后来给出的损失函数、初始值和学习率。**

追问树会在正文旁边展开。绿色连线标出所选问题的来路，金色虚线标出引用。点击第 1 问，旁边就会显示当时的完整回答。点回答里的「返回原文」，树也会定位到那次拾取。点击「返回第 2 问」就能回到原来的草稿和阅读位置。

**接下来问什么？** 点击「怎么问」，选择「找反例」或「追查前提」。想把两次回答放在一起核对时，点击「对比提问」。问题先填入草稿，编辑后再发送。

滚动鼠标滚轮可以缩放，拖动可以平移。「大图」用整个窗口查看，「全图」让所有节点进入视野，「当前」回到正在追问的位置。

</details>

<sub>示例根据<a href="tests/PublicExamples.cs">公开例句测试</a>中的两次拾取和两次追问整理。图中缩短了节点标题，实际回答随模型而异。</sub>

## 开始阅读

1. **安装句读**　Windows 10 / 11 x64 需要 .NET Framework 4.8 和 Microsoft Edge WebView2。[安装版](https://github.com/HaoTechGuy/JuDu/releases/download/v1.9.0/JuDu-1.9.0-x64.msi)随附 Node.js。[便携版](https://github.com/HaoTechGuy/JuDu/releases/download/v1.9.0/JuDu-1.9.0-portable.zip)需要在默认路径安装 Node.js 24.5 或更高版本。安装包尚未签名，可核对 [SHA-256 校验值](https://github.com/HaoTechGuy/JuDu/releases/download/v1.9.0/SHA256SUMS.txt)。
2. **连接模型**　点击右上角的齿轮，选择 PJLab DeepInfer、DeepSeek 或其他兼容 OpenAI Chat Completions 的服务。填写自己的 API Key 和模型 ID，测试连接后保存。也可以[连接本机模型](docs/使用说明.md#其他兼容接口或本机模型)。
3. **选择领域**　支持自动识别、计算机、人工智能、金融、电磁学、工业软件、科学、PDE 和自定义领域。拾取文字后可核对原文，按 <kbd>Ctrl</kbd> + <kbd>Enter</kbd> 发送解读。遇到无法取词的 PDF，可以直接粘贴。

点击带下划线的词，释义会在正文上方展开。再次点击这个词或按 <kbd>Esc</kbd> 就能收起。发送追问后，问题和回答接在当前内容下方。向上翻看原文时，页面会停在你正在读的位置，点击「查看新回答」可以继续跟随生成。拖动窗口边缘或四角即可调整大小，句读会记住你的选择。

**追问到一半，忘记自己是从哪里问起的？** 点击输入框上方的「接着第几问」查看思路。从回答里点词，会保留这个词所在的那次问答。点击推荐问题会填入草稿，可以修改后再发送。

**只记得答案里的几个字？** 按 <kbd>Ctrl</kbd> + <kbd>F</kbd>，输入关键词。搜索结果会标出命中的原句。按回车查看第一条结果，按 <kbd>Esc</kbd> 返回列表。

句读默认跟随 Windows 的应用外观。打开右上角的「设置」，可以单独选择浅色或深色，切换后自动保存。

在 **设置 → 快捷键** 中点击当前组合，直接按下想用的按键。句读会提示内部重复和已被占用的全局快捷键。点击「保存快捷键」时再次检查，发生冲突会保留原来的设置。

## 扫描件里的文字选不中，怎么读？

按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>S</kbd> 框选区域，或粘贴已有截图。默认的「增强取字」用 PP-OCRv6 Small 在本机识别中英文。识别分数较低时可以点击行号核对，也可以切换到 Windows 取字，对照两份结果。两种方式都不上传图片。

在 [24 张独立测试图](docs/验证记录.md)中，逐字还原 729 个字符所需的编辑次数从 Windows 取字的 298 次降至增强取字的 23 次，计入空格和换行。复杂排版、公式和模糊图片仍需人工核对。

遇到图表和公式，可以写下“解释纵轴的单位和两条曲线的交点”等要求，点击「发送图片读图」。图片模型需要支持图像输入，可以在设置中单独指定。[截图和读图指南](docs/使用说明.md#截图和读图)

## 换了主题，还能记住我学到了哪里吗？

上周读优化器时，你已经弄懂了“梯度”。这周打开一篇新论文，你想知道梯度在新方法里起什么作用。点击词义卡上的「我懂了」，句读就会在同一领域再次遇到这个词时，提示模型少讲定义，多讲当前用法。

点击左上角的书本图标打开**阅读画像**。句读会按领域积累讲解习惯。例如，人工智能常问算例，金融常查证据，两种需求可以分别保留。你也能手动填写基础和目标，或者忘记某个词。

画像默认从新阅读开始积累，在本机加密保存。旧主题由你主动选择纳入。支持「仅统计」「暂停」和清空画像。[查看使用方式和数据范围](docs/使用说明.md#我的阅读画像)

## 阅读 Skill 与事实来源

领域决定怎样理解术语，Skill 决定这次重点看什么。内置 **通俗解读、财报精读、数字核对、事实核对、论文精读、公式推导、科普写作** 七种方式。可在追问时切换，或从本机载入简短的 `SKILL.md` 作为自定义阅读要求。支持文字指令，不执行外部脚本。

### 带着出处读

**需要联网核对时**，点击输入区的「联网」，检查或修改搜索词。发送时优先从不同网站选出最多三份网页片段，一起交给模型。本次成功后自动关闭。点击回答旁的「网页」就能查看网站、检索时间和当时的片段。

**想自己挑资料时**，打开「查资料 → 网页」。还能查找中英文维基百科和 Crossref 论文，或添加自己的摘录。手动附加的资料可在后续追问中继续使用。点击「事实来源」查看材料、摘录和对应的回答原句。

在「设置 → 网页搜索」中选择 [Parallel](https://docs.parallel.ai/integrations/mcp/quickstart) 或 [Exa](https://exa.ai/docs/get-started/exa-mcp)。默认使用 Parallel。免密钥使用有额度限制，可以为两家服务分别配置搜索密钥。搜索失败时保留输入，由你决定是否更换服务。

**摘录匹配只核对文字，结论是否成立还需要结合上下文判断。** [操作说明](docs/使用说明.md#事实来源)

## 问到一半，怎样接着读？

<table>
  <tr>
    <td width="50%" valign="top"><strong>回到某一次追问</strong><br>按 <kbd>Ctrl</kbd> + <kbd>F</kbd> 搜索原文、问题或回答。点击「在树中看」，选「只看这条思路」，就能看到上游问题和引用过的内容。</td>
    <td width="50%" valign="top"><strong>看懂答案怎样变化</strong><br>每次追问后，上方的综合答案会更新，下方保留本次回答。点击编号查看出处，点击「查看变化」对照前后两次综合答案。</td>
  </tr>
  <tr>
    <td valign="top"><strong>从旧问题重新出发</strong><br>打开旧回答，选择「从这里追问」建立分支。想从当时的进度重新阅读，可以创建截至该问的主题副本，原主题完整保留。</td>
    <td valign="top"><strong>下次继续阅读</strong><br>按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>K</kbd> 收起或唤出窗口。每个主题保留阅读位置和草稿，也能把原文、问答与引用关系导出为 Markdown。</td>
  </tr>
</table>

## 哪些内容会发送给模型？

选中文字只会把它带到输入框。点击「解读」或发送追问时，句读将原文、问题和当前主题的相关内容发送给选定的服务。点击已标注的术语直接读取本次解读中的释义。

<details>
<summary><strong>查看上下文范围和本机存储方式</strong></summary>

- **解读和追问**　包含主题名称、阅读领域、当前原文、综合答案、最近 12 次拾取的要点，以及当前路径中最多 5 个相关节点。
- **追问时额外包含**　本次问题、接着提问的那条回答、最近 90 次追问的简短记录，以及手动引用的回答。详见[上下文选择](web/scene.js)和[发送给模型的内容](core/model.mjs)。
- **Skill 和资料**　所选阅读要求、附加资料和相关内置摘要会随请求发送给模型。网页搜索默认关闭。启用后，搜索服务会收到输入框中可编辑的搜索词，模型会收到本次选用的网页片段。请在发送前核对搜索词是否包含私人信息。
- **截图**　默认仅在本机取字。点击「发送图片读图」时，会把当前图片和读图要求发送给所选模型。关闭预览后，句读不在主题或画像里保存图片。确认加入的文字按普通草稿处理。
- **阅读画像**　个性化开启时，只附加本领域适用的讲解要求、主动填写的背景和目标，以及当前文字中匹配的最多 6 个术语。跨主题学习不发送其他主题的原文、问答或完整统计，也不会单独请求模型。
- **保存在本机**　阅读记录、草稿和模型设置通过 Windows DPAPI 按当前账户加密，保存在 `%LOCALAPPDATA%\JuDuReader\data`。导出的 Markdown 是明文文件。
- **测试连接**　会向所选服务发送公开例句，可能产生调用费用。

</details>

## 本地开发

在 Windows x64 上安装 PowerShell 7 和 Node.js 24.18.0，在仓库根目录运行以下命令。

```powershell
npm ci --ignore-scripts
npm run check
npm test
npm run build
```

运行 `bin\句读.exe` 启动便携版。使用 `npm run release` 生成 MSI、便携程序、使用说明和校验清单。Windows 自动构建会运行 [46 项离线测试](tests/unit) 并核对安装包内容，无需配置模型密钥。

[Windows 窗口与取词](native) · [阅读界面与追问树](web) · [Pi 模型调用](core) · [构建与集成测试](docs/开发与发布.md) · [验证记录](docs/验证记录.md)
