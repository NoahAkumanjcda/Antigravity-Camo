# Antigravity-Camo 🥷✨

> **表面：普通打工人，正在用平平无奇的“国产标准版 AI”虚心提问。**
> **背地：反重力算力拉满，5 分钟干完同事 3 天的活，剩下的时间安心带薪喝茶。**
>
> *English: Antigravity is just too ridiculously good to let shoulder-surfing coworkers know your secret weapon. Quietly 10x your output while every nosy passerby thinks you're just chatting with a humble everyday AI assistant.*

---

## 🎭 故事背景（如果你也有同款同事）

事情是这样的：

**反重力（Antigravity）实在太好用了。** 写代码、改论文、跑分析、调环境，指哪打哪，效率高到像开了物理外挂。

但问题来了——办公室 / 实验室里总有那种**路过你背后必减速、眼睛自动对焦你屏幕**的同事。只要他余光扫到：
- 左上角那个神秘的 **`A`** 图标
- 左下角闪闪发光的 **`ULTRA`** 徽章
- 底下那一长串 **`Gemini ... Extra High`**
- 还有任务栏里那颗极其高调的**彩虹小火箭**

下一秒他就会把椅子滑过来：“**诶？你这界面挺高级啊，啥软件？怎么装的？账号借我用两天呗？**”

不行！**偷偷内卷的快乐，绝不能被窥屏终结！**

于是 **Antigravity-Camo** 诞生了——一键把你的反重力从头到脚伪装成任意你自定义的“平平无奇桌面 AI”。从此同事路过你身后，只会欣慰地点点头：

> “嗯，这小子真老实，还在老老实实用普通免费 AI 呢。”

*(Meanwhile，你的反重力正在后台疯狂输出 170 tok/s……)*

---

## 🛡️ 五大防窥伪装防线（全方位无死角）

拒绝“写死坐标、窗口一拖就露馅”的半成品贴纸！本项目采用 **Windows UI Automation (UIA)** 实时追踪控件真实坐标 + **Per-Monitor DPI v2** 高清渲染，不管你怎么折腾窗口，伪装层都死死焊在原位：

| 容易暴露的“破绽” | Antigravity-Camo 伪装方案 | 效果 |
| :--- | :--- | :--- |
| **1. 左上角 `A` Logo** | 自动替换为圆形自定义头像 + 原生风下拉箭头 | 浑然天成，像原生客户端长出来的 |
| **2. 左下角账号 / `ULTRA` 徽章** | 替换为“本地用户 · 标准版”（或“豆包用户”），彻底藏住尊贵身份 | 折叠侧边栏时自动消失，绝不悬空露馅 |
| **3. 底部 `Gemini ...` 模型选择器** | 替换为“普通 AI · 深度思考”等自定义名称 | 切换不同长度模型名时宽度自动伸缩 |
| **4. 新建对话大号水印 & Chrome/Gemini 示例** | 自动识别空白新会话，一整块替换成自定义欢迎页 | 发出第一条消息 0.1 秒秒退，打 `@`/`/` 自动避让 |
| **5. Windows 11 任务栏彩虹图标** | 追踪任务栏按钮，精准盖上圆角方形头像 | 保留原生悬停高亮与底部蓝条，任务栏增减图标自动跟跑，全屏看片自动隐藏 |
| **6. 聊天区 `本轮汇总 · Gemini` 行（可选）** | 托盘右键一键勾选即可遮挡 | 连强迫症级窥屏同事都挑不出毛病 |

### 💡 为什么用起来完全不露馅？
- **放大、缩小、全屏、分屏、`Ctrl+`/`Ctrl-` 缩放页面全都能跟**：再也不会出现“窗口一最大化，下半截遮挡飞到屏幕外面”的社死名场面。
- **不骑在其他软件头上**：窗口贴片采用普通 Z-Order 紧贴在 Antigravity 正上方（非无脑全局置顶），你切微信、刷网页、看文档时，贴片会乖乖被盖在下面，不会尴尬地浮在微信聊天框上。
- **全鼠标穿透**：盖归盖，该点还是照常点，完全不耽误你疯狂输出。
- **零侵入、纯绿色**：不改 Antigravity 一行代码、不碰安装目录、不注入进程，退出即还原。
- **极简轻量**：纯 C# 调 Windows 自带 `.NET Framework 4.x`，无需安装 Visual Studio 或 .NET SDK，编译出来只有 **~60 KB**。

---

## 🚀 30 秒开启“低调内卷模式” / Quick Start

### 第一步：一键编译（Windows 10 / 11）

无需配置任何开发环境，打开 PowerShell 直接运行：

```powershell
.\build.ps1
```

编译好的程序在 `dist\AntigravityCamo.exe`，同目录会自动生成 `dist\config.json`，双击即刻进入隐身状态！

### 第二步：一键换皮成任意你想假装在用的 AI 助手

为了尊重第三方知识产权，本仓库默认仅内置一枚 MIT 协议的原创蓝白气泡图标（`assets/default_avatar.png`），不包含任何第三方品牌素材。你想换什么风格，只需 **两步本地换皮（无需重新编译）**：

1. 准备一张你自己的头像图片，命名为 **`avatar.png`**，放到 `AntigravityCamo.exe` 同目录下（自带黑边也不用管，程序会自动裁成丝滑圆角/圆形高清头像）；
2. 编辑同目录下的 **`config.json`**，例如一份经典的“低调老实人套餐”：

```json
{
  "avatarPath": "avatar.png",
  "trayTooltip": "普通AI助手",
  "accountName": "老实人用户",
  "accountBadge": "标准版",
  "accountSubtitle": "workspace · 普通版",
  "modelPrimary": "AI 助手",
  "modelSecondary": "深度思考",
  "homeTitle": "你好，有什么可以帮你的？",
  "homeSubtitle": "平平无奇的日常问答中…",
  "hideTaskbarIcon": true,
  "hideHomeHero": true,
  "hideChatSummary": false
}
```

3. 右键右下角托盘图标 → 点击 **「重新加载配置 / Reload config.json」**，瞬间变身！

> **进阶打包**：想把自己的 `avatar.png` 直接焊死进单文件 `.exe`（连 `.exe` 文件图标一起换）？一行命令搞定：
> ```powershell
> .\build.ps1 -AvatarPath "C:\path\to\your_avatar.png" -OutExe "dist\MyAssistantCamo.exe"
> ```

---

## ⌨️ 紧急逃生 & 常用快捷键 / Hotkeys

| 快捷键 / 菜单 | 功能说明 |
| :--- | :--- |
| **`Ctrl + Alt + H`** 或 **双击托盘图标** | 一键暂停 / 恢复全部伪装（同事走了想切模型、看额度时秒切） |
| **`Ctrl + Alt + R`** | 手动强制重新扫描对齐 |
| **托盘右键 → 重新加载配置** | 改完 `config.json` 或换完 `avatar.png` 秒生效 |
| **托盘右键 → 伪装任务栏图标** | 单独开关任务栏图标伪装 |
| **托盘右键 → 伪装新建对话欢迎页** | 单独开关新建对话大水印与示例标志伪装 |
| **托盘右键 → 隐藏聊天区模型汇总行** | 单独开关对话底部 `Gemini` 统计行遮挡 |

---

## 🔧 技术原理（给硬核极客看）

1. **双引擎实时追踪**：
   - **前景事件引擎（~60fps）**：通过 `SetWinEventHook` 监听窗口移动、缩放、最小化、焦点切换，结合 `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` 实时同步位移，拖动窗口零拖影。
   - **后台 UIA 追踪线程（MTA）**：通过 Windows UI Automation 缓存读取 Antigravity 内部控件与 Windows 11 任务栏 `Shell_TrayWnd` 按钮的物理像素边界框，窗口缩放、侧边栏折叠、页面缩放（`Ctrl+`/`Ctrl-`）和模型名长度变化都能自动重新对齐。
2. **原生 GDI+ 分层渲染**：所有贴片均为 `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` 32 位预乘 Alpha 窗口（`UpdateLayeredWindow`），支持深浅色主题自动识别，极低 CPU/内存占用。

---

## ⚠️ 正经的免责与无关联声明 / Disclaimer & Non-Affiliation

- **无官方关联声明（Non-Affiliation）**：本项目为独立个人开源项目，与 Google、Antigravity、Gemini 或任何其他第三方 AI 产品及品牌均**无任何官方隶属、授权、背书或合作关系**。文中提及的相关产品名称仅用于说明软件兼容性，其商标及知识产权归各自权利人所有。
- **零侵入原则**：本项目纯属**本地桌面防窥覆盖与娱乐向效率小工具**，仅通过 Windows 官方公开 API 绘制屏幕透明图层，不修改、不反编译、不破解、不注入任何第三方软件本体或进程。
- **合规与素材提醒**：请遵守公司/学校的信息安全与合规制度；本工具仅供个人办公屏幕防窥使用。仓库默认仅包含原创几何占位图标，用户自行在本地配置的任何第三方头像或名称素材均由用户自行准备并仅限个人使用，请尊重相关品牌知识产权。

---

如果这个小工具也成功帮你在爱窥屏的同事眼皮子底下保住了秘密武器，欢迎点个 **Star ⭐**，祝你低调内卷、早日下班！

## 📄 License

[MIT License](LICENSE)
