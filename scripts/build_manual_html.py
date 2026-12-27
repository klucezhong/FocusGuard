import base64
import io
import os
from PIL import Image

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHOT_DIR = os.path.join(ROOT_DIR, "docs", "images")
ICO_PATH = os.path.join(ROOT_DIR, "Assets", "app.ico")
OUT_HTML = os.path.join(ROOT_DIR, "docs", "专注守卫-使用说明.html")
ISSUES_URL = "https://github.com/klucezhong/FocusGuard/issues"


def img_to_data_uri(path: str) -> str:
    with open(path, "rb") as f:
        b64 = base64.b64encode(f.read()).decode("ascii")
    return f"data:image/png;base64,{b64}"


def ico_to_data_uri(path: str, size: int = 128) -> str:
    img = Image.open(path).convert("RGBA")
    img = img.resize((size, size), Image.LANCZOS)
    buf = io.BytesIO()
    img.save(buf, format="PNG")
    b64 = base64.b64encode(buf.getvalue()).decode("ascii")
    return f"data:image/png;base64,{b64}"


imgs = {
    "icon": ico_to_data_uri(ICO_PATH, 128),
    "idle": img_to_data_uri(os.path.join(SHOT_DIR, "01_main_idle.png")),
    "inline": img_to_data_uri(os.path.join(SHOT_DIR, "02_inline_edit.png")),
    "focusing": img_to_data_uri(os.path.join(SHOT_DIR, "03_main_focusing.png")),
    "rules_top": img_to_data_uri(os.path.join(SHOT_DIR, "04_rules_top.png")),
    "rules_bottom": img_to_data_uri(os.path.join(SHOT_DIR, "05_rules_bottom.png")),
    "edit_dlg": img_to_data_uri(os.path.join(SHOT_DIR, "06_edit_dialog.png")),
    "overlay": img_to_data_uri(os.path.join(SHOT_DIR, "07_overlay_block.png")),
    "capsule": img_to_data_uri(os.path.join(SHOT_DIR, "08_mini_capsule.png")),
}

html = f"""<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="UTF-8">
<meta http-equiv="X-UA-Compatible" content="IE=edge">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>专注守卫 FocusGuard · 极光版小白使用说明</title>
<link rel="icon" type="image/png" href="{imgs['icon']}">
<style>
  * {{ margin:0; padding:0; box-sizing:border-box; }}
  html {{ scroll-behavior:smooth; }}
  :root {{
    --bg:#05070f;
    --card:rgba(15,21,38,.62);
    --card-solid:#0e1524;
    --card-soft:rgba(22,32,56,.58);
    --line:rgba(148,163,184,.16);
    --line-strong:rgba(148,163,184,.28);
    --text:#e6edf7;
    --dim:#97a5bf;
    --muted:#6d7d99;
    --emerald:#34d399;
    --cyan:#22d3ee;
    --sky:#38bdf8;
    --indigo:#818cf8;
    --violet:#a78bfa;
    --pink:#f0abfc;
    --amber:#fbbf24;
    --rose:#fb7185;
    --grad:linear-gradient(92deg,#7dd3fc 0%,#a78bfa 45%,#f0abfc 100%);
  }}
  body {{
    font-family:"Microsoft YaHei UI","Microsoft YaHei","PingFang SC","Segoe UI",-apple-system,sans-serif;
    background:var(--bg);
    color:var(--text);
    line-height:1.78;
    font-size:15.5px;
    min-height:100vh;
    overflow-x:hidden;
  }}

  /* ---------- 深色暗夜极光背景 ---------- */
  .sky {{
    position:fixed; inset:0; z-index:-2; overflow:hidden; pointer-events:none;
    background:
      radial-gradient(1100px 700px at 78% -12%, rgba(30,58,138,.46) 0%, transparent 60%),
      radial-gradient(900px 600px at -10% 32%, rgba(6,78,59,.30) 0%, transparent 55%),
      var(--bg);
  }}
  .sky i {{
    position:absolute; border-radius:50%; filter:blur(96px); opacity:.28;
    will-change:transform;
  }}
  .sky .a1 {{
    width:680px; height:440px; left:-160px; top:-150px;
    background:radial-gradient(closest-side,#10b981 0%,#0ea5e9 55%,transparent 75%);
    animation:drift 28s ease-in-out infinite alternate;
  }}
  .sky .a2 {{
    width:760px; height:480px; right:-200px; top:-90px;
    background:radial-gradient(closest-side,#8b5cf6 0%,#ec4899 60%,transparent 78%);
    animation:drift 34s ease-in-out -9s infinite alternate-reverse;
  }}
  .sky .a3 {{
    width:900px; height:520px; left:22%; bottom:-260px;
    background:radial-gradient(closest-side,#22d3ee 0%,#6366f1 58%,transparent 80%);
    opacity:.22;
    animation:drift 40s ease-in-out -18s infinite alternate;
  }}
  .sky .a4 {{
    width:440px; height:320px; right:6%; bottom:-90px;
    background:radial-gradient(closest-side,#f0abfc 0%,#a78bfa 55%,transparent 78%);
    opacity:.18;
    animation:drift 24s ease-in-out -5s infinite alternate-reverse;
  }}
  @keyframes drift {{
    from {{ transform:translate3d(0,0,0) scale(1); }}
    to   {{ transform:translate3d(68px,44px,0) scale(1.15); }}
  }}
  @media (prefers-reduced-motion:reduce) {{
    .sky i {{ animation:none; }}
  }}

  /* ---------- 顶部阅读进度条 ---------- */
  #bar {{
    position:fixed; top:0; left:0; height:3px; width:0; z-index:200;
    background:linear-gradient(90deg,#34d399,#22d3ee,#a78bfa,#f0abfc);
    box-shadow:0 0 12px rgba(167,139,250,.8);
  }}

  /* ---------- 顶部毛玻璃导航 ---------- */
  nav {{
    position:sticky; top:0; z-index:100;
    backdrop-filter:blur(14px);
    -webkit-backdrop-filter:blur(14px);
    background:rgba(6,9,18,.74);
    border-bottom:1px solid var(--line);
  }}
  .navin {{
    max-width:1080px; margin:0 auto; padding:12px 20px;
    display:flex; align-items:center; gap:10px; flex-wrap:wrap;
  }}
  .brand {{
    display:flex; align-items:center; gap:9px;
    font-weight:700; font-size:15.5px; margin-right:auto;
    background:var(--grad); -webkit-background-clip:text; background-clip:text; -webkit-text-fill-color:transparent;
    white-space:nowrap;
  }}
  .brand img {{ width:24px; height:24px; border-radius:6px; -webkit-text-fill-color:initial; }}
  nav a.l {{
    color:var(--dim); text-decoration:none; font-size:13px;
    padding:5px 12px; border-radius:999px; border:1px solid transparent;
    transition:.2s; white-space:nowrap;
  }}
  nav a.l:hover {{
    color:var(--text); border-color:var(--line);
    background:rgba(148,163,184,.09);
  }}

  /* ---------- 主容器 & Hero ---------- */
  .wrap {{ max-width:1080px; margin:0 auto; padding:34px 20px 88px; }}

  .hero {{ text-align:center; padding:34px 10px 24px; }}
  .hero-icon {{
    width:82px; height:82px; border-radius:22px; margin:0 auto 20px;
    display:block;
    box-shadow:0 16px 46px rgba(99,102,241,.42), 0 0 0 1px rgba(255,255,255,.16);
  }}
  .badge {{
    display:inline-block; padding:5px 15px; border-radius:999px;
    font-size:12.5px; letter-spacing:.6px;
    color:#a5f3fc; border:1px solid rgba(34,211,238,.35);
    background:rgba(34,211,238,.09); margin-bottom:16px;
  }}
  h1 {{
    font-size:40px; font-weight:800; letter-spacing:-.4px; line-height:1.24;
    background:linear-gradient(92deg,#a5f3fc 0%,#a78bfa 42%,#f0abfc 78%,#fda4af 100%);
    -webkit-background-clip:text; background-clip:text; -webkit-text-fill-color:transparent;
    margin-bottom:14px;
  }}
  .hero p {{ color:var(--dim); max-width:680px; margin:0 auto; font-size:16px; }}
  .chips {{
    display:flex; gap:10px; flex-wrap:wrap; justify-content:center;
    margin-top:24px;
  }}
  .chip {{
    font-size:13px; padding:7px 14px; border-radius:999px;
    color:var(--text); background:var(--card); border:1px solid var(--line);
    backdrop-filter:blur(10px);
  }}
  .chip.ok::before {{ content:"✓ "; color:var(--emerald); font-weight:700; }}

  /* ---------- 章节标题 ---------- */
  section {{ margin-top:62px; scroll-margin-top:82px; }}
  .shead {{ display:flex; align-items:center; gap:16px; margin-bottom:20px; }}
  .snum {{
    width:48px; height:48px; border-radius:14px; flex-shrink:0;
    display:flex; align-items:center; justify-content:center;
    font-size:20px; font-weight:800; color:#fff;
  }}
  .g0 .snum {{ background:linear-gradient(135deg,#38bdf8,#0284c7); box-shadow:0 8px 24px rgba(56,189,248,.34); }}
  .g1 .snum {{ background:linear-gradient(135deg,#34d399,#0d9488); box-shadow:0 8px 24px rgba(52,211,153,.32); }}
  .g2 .snum {{ background:linear-gradient(135deg,#a78bfa,#7c3aed); box-shadow:0 8px 24px rgba(167,139,250,.36); }}
  .g3 .snum {{ background:linear-gradient(135deg,#f0abfc,#c026d3); box-shadow:0 8px 24px rgba(240,171,252,.30); }}
  .g4 .snum {{ background:linear-gradient(135deg,#fbbf24,#d97706); box-shadow:0 8px 24px rgba(251,191,36,.28); }}
  .g5 .snum {{ background:linear-gradient(135deg,#fb7185,#e11d48); box-shadow:0 8px 24px rgba(251,113,133,.28); }}
  h2 {{ font-size:24px; font-weight:700; letter-spacing:.2px; }}
  .sdesc {{ color:var(--dim); font-size:14px; margin-top:2px; }}

  /* ---------- 玻璃卡片 ---------- */
  .card {{
    background:var(--card);
    border:1px solid var(--line);
    border-radius:18px;
    padding:22px 24px;
    backdrop-filter:blur(12px);
    -webkit-backdrop-filter:blur(12px);
    box-shadow:0 10px 32px rgba(2,6,23,.32);
  }}
  .card + .card {{ margin-top:16px; }}
  .card h3 {{ font-size:17px; font-weight:600; margin-bottom:10px; color:#f1f5f9; }}
  .card p {{ color:var(--dim); }}
  .card p + p {{ margin-top:8px; }}

  /* ---------- 提示框 ---------- */
  .tip {{
    display:flex; gap:12px; align-items:flex-start;
    padding:14px 16px; border-radius:12px; margin-top:16px;
    font-size:14px; line-height:1.65;
  }}
  .tip.info {{
    background:rgba(56,189,248,.10); border:1px solid rgba(56,189,248,.28); color:#bae6fd;
  }}
  .tip.warn {{
    background:rgba(251,191,36,.10); border:1px solid rgba(251,191,36,.30); color:#fde68a;
  }}
  .tip.ok {{
    background:rgba(52,211,153,.10); border:1px solid rgba(52,211,153,.28); color:#a7f3d0;
  }}
  .tip .ic {{ font-size:17px; line-height:1.45; flex-shrink:0; }}

  /* ---------- 网格 ---------- */
  .grid2 {{ display:grid; grid-template-columns:1fr 1fr; gap:18px; }}
  .grid3 {{ display:grid; grid-template-columns:repeat(3,1fr); gap:18px; }}
  .grid-ov {{ display:grid; grid-template-columns:1.55fr 1fr; gap:20px; align-items:center; }}

  /* ---------- 步骤列表 ---------- */
  .steps {{ list-style:none; display:flex; flex-direction:column; gap:14px; }}
  .steps li {{
    display:flex; gap:14px; align-items:flex-start;
    background:rgba(15,23,42,.52);
    border:1px solid var(--line);
    border-radius:14px; padding:14px 16px;
  }}
  .step-n {{
    width:28px; height:28px; border-radius:50%; flex-shrink:0;
    background:linear-gradient(135deg,#6366f1,#38bdf8);
    color:#fff; font-weight:700; font-size:13.5px;
    display:flex; align-items:center; justify-content:center;
    margin-top:2px;
  }}
  .step-body b {{ color:#f8fafc; }}
  .step-body span {{ display:block; color:var(--dim); font-size:14px; margin-top:2px; }}

  /* ---------- 截图画框（支持点击放大） ---------- */
  .shot-card {{
    background:rgba(11,17,32,.78);
    border:1px solid var(--line);
    border-radius:16px;
    padding:12px;
    text-align:center;
    transition:transform .22s ease, border-color .22s ease, box-shadow .22s ease;
  }}
  .shot-card:hover {{
    transform:translateY(-3px);
    border-color:rgba(129,140,248,.48);
    box-shadow:0 16px 36px rgba(99,102,241,.22);
  }}
  .shot-card img {{
    width:100%; height:auto; display:block;
    border-radius:10px;
    cursor:zoom-in;
    border:1px solid rgba(255,255,255,.06);
  }}
  .shot-cap {{
    margin-top:10px; font-size:13px; color:var(--dim); line-height:1.5;
  }}
  .shot-cap b {{ color:#e2e8f0; display:block; font-size:13.5px; margin-bottom:2px; }}
  .zoom-hint {{
    display:inline-block; margin-top:6px; font-size:11.5px; color:#7dd3fc;
    opacity:.75;
  }}

  /* ---------- 仿 Windows SmartScreen 安全提示图解 ---------- */
  .ss-mock {{
    background:#0067b8;
    border-radius:14px;
    padding:22px 24px;
    color:#fff;
    border:1px solid rgba(255,255,255,.22);
    box-shadow:0 18px 40px rgba(0,0,0,.45);
    position:relative;
  }}
  .ss-mock h4 {{ font-size:18px; font-weight:600; margin-bottom:8px; }}
  .ss-mock p {{ font-size:13px; color:rgba(255,255,255,.88); line-height:1.6; }}
  .ss-link {{
    display:inline-block; margin-top:10px; font-size:13px;
    text-decoration:underline; padding:3px 9px; border-radius:6px;
    border:2px dashed #fde047; color:#fef08a; font-weight:600;
  }}
  .ss-btns {{ display:flex; justify-content:flex-end; gap:10px; margin-top:18px; flex-wrap:wrap; }}
  .ss-btn {{
    padding:6px 18px; font-size:13px; border:1px solid rgba(255,255,255,.7);
    border-radius:3px; color:#fff; background:transparent;
  }}
  .ss-btn.go {{
    border:2px solid #fde047; color:#0f172a; background:#fde047; font-weight:700;
  }}
  .ss-step-tag {{
    display:inline-block; background:#fde047; color:#0f172a;
    font-size:11px; font-weight:800; padding:1px 6px; border-radius:4px;
    margin-left:5px; vertical-align:middle;
  }}

  /* ---------- 标注列表（拦截遮罩说明） ---------- */
  .callout-list {{ display:flex; flex-direction:column; gap:12px; }}
  .callout-item {{
    display:flex; gap:12px; align-items:flex-start;
    padding:12px 14px; border-radius:12px;
    background:rgba(15,23,42,.56); border:1px solid var(--line);
  }}
  .cbadge {{
    width:26px; height:26px; border-radius:8px; flex-shrink:0;
    font-weight:700; font-size:13px; color:#fff;
    display:flex; align-items:center; justify-content:center;
  }}
  .cb1 {{ background:#e11d48; }}
  .cb2 {{ background:#d97706; }}
  .cb3 {{ background:#6366f1; }}
  .cb4 {{ background:#0d9488; }}
  .callout-item b {{ color:#f8fafc; font-size:14.5px; }}
  .callout-item p {{ color:var(--dim); font-size:13.5px; margin-top:2px; line-height:1.58; }}

  /* ---------- 参数对照表 ---------- */
  table {{ width:100%; border-collapse:collapse; margin-top:10px; font-size:14px; }}
  th, td {{
    text-align:left; padding:12px 14px; border-bottom:1px solid var(--line);
    vertical-align:top;
  }}
  th {{ color:#cbd5e1; font-weight:600; background:rgba(30,41,59,.45); }}
  td {{ color:var(--dim); }}
  td b {{ color:#f1f5f9; }}
  tr:last-child td {{ border-bottom:none; }}
  .pill {{
    display:inline-block; padding:2px 9px; border-radius:999px; font-size:12px;
    background:rgba(129,140,248,.16); color:#c7d2fe; border:1px solid rgba(129,140,248,.32);
    white-space:nowrap;
  }}

  /* ---------- 常见问题 FAQ 手风琴 ---------- */
  .faq {{ display:flex; flex-direction:column; gap:12px; }}
  .faq-item {{
    background:var(--card); border:1px solid var(--line); border-radius:14px;
    overflow:hidden; backdrop-filter:blur(10px);
  }}
  .faq-q {{
    width:100%; text-align:left; background:transparent; border:0;
    color:#f1f5f9; font-size:15px; font-weight:600;
    padding:16px 20px; cursor:pointer;
    display:flex; align-items:center; justify-content:space-between; gap:12px;
    font-family:inherit;
  }}
  .faq-q:hover {{ background:rgba(148,163,184,.06); }}
  .faq-q .arrow {{
    color:#7dd3fc; font-size:14px; transition:transform .22s ease; flex-shrink:0;
  }}
  .faq-item.open .faq-q .arrow {{ transform:rotate(180deg); }}
  .faq-a {{
    display:none; padding:0 20px 18px; color:var(--dim); font-size:14.2px;
    line-height:1.75; border-top:1px solid rgba(148,163,184,.10); padding-top:14px;
  }}
  .faq-item.open .faq-a {{ display:block; }}
  .kbd {{
    display:inline-block; padding:1px 7px; border-radius:6px;
    font-family:Consolas,"Courier New",monospace; font-size:12.5px;
    background:rgba(30,41,59,.9); border:1px solid rgba(148,163,184,.3);
    color:#e2e8f0;
  }}

  /* ---------- 问题反馈卡片 ---------- */
  .author-card {{
    background:linear-gradient(135deg,rgba(99,102,241,.18) 0%,rgba(14,165,233,.14) 50%,rgba(236,72,153,.14) 100%);
    border:1px solid rgba(167,139,250,.35);
    border-radius:20px;
    padding:28px 30px;
    display:flex; align-items:center; justify-content:space-between;
    gap:20px; flex-wrap:wrap;
    backdrop-filter:blur(14px);
    box-shadow:0 16px 40px rgba(15,23,42,.45);
  }}
  .author-info h3 {{ font-size:20px; font-weight:700; color:#f8fafc; margin-bottom:6px; }}
  .author-meta {{ display:flex; flex-direction:column; gap:5px; color:#cbd5e1; font-size:14.5px; }}
  .author-meta a {{ color:#7dd3fc; text-decoration:none; border-bottom:1px dashed rgba(125,211,252,.5); }}
  .author-meta a:hover {{ color:#bae6fd; border-bottom-color:#bae6fd; }}
  .author-meta code {{
    background:rgba(15,23,42,.65); border:1px solid rgba(148,163,184,.28);
    padding:2px 9px; border-radius:7px; color:#7dd3fc;
    font-family:Consolas,"Courier New",monospace; font-size:13.5px;
  }}
  .card-actions {{ display:flex; gap:10px; flex-wrap:wrap; align-items:center; }}
  .link-btn {{
    text-decoration:none; display:inline-block;
    padding:11px 22px; border-radius:12px;
    background:linear-gradient(92deg,#6366f1,#38bdf8);
    color:#fff; font-weight:600; font-size:14px;
    box-shadow:0 8px 24px rgba(99,102,241,.38);
    transition:transform .16s ease, opacity .16s ease;
    white-space:nowrap;
  }}
  .link-btn:hover {{ transform:translateY(-1px); opacity:.94; }}
  .copy-btn {{
    border:1px solid rgba(148,163,184,.32); cursor:pointer; font-family:inherit;
    padding:10px 18px; border-radius:12px;
    background:rgba(15,23,42,.65);
    color:#e2e8f0; font-weight:500; font-size:13.5px;
    transition:transform .16s ease, border-color .16s ease, background .16s ease;
    white-space:nowrap;
  }}
  .copy-btn:hover {{ transform:translateY(-1px); border-color:rgba(125,211,252,.55); background:rgba(30,41,59,.8); }}
  .copy-btn:active {{ transform:translateY(0); }}

  /* ---------- 灯箱放大 ---------- */
  .lightbox {{
    position:fixed; inset:0; z-index:500;
    background:rgba(3,6,14,.90);
    backdrop-filter:blur(8px);
    display:none; align-items:center; justify-content:center;
    padding:24px; cursor:zoom-out;
  }}
  .lightbox.show {{ display:flex; }}
  .lightbox img {{
    max-width:94vw; max-height:90vh; border-radius:12px;
    box-shadow:0 24px 64px rgba(0,0,0,.75);
    border:1px solid rgba(255,255,255,.15);
  }}

  /* ---------- Toast ---------- */
  .toast {{
    position:fixed; bottom:28px; left:50%; transform:translateX(-50%) translateY(20px);
    background:rgba(15,23,42,.95); color:#a7f3d0;
    border:1px solid rgba(52,211,153,.45);
    padding:10px 20px; border-radius:999px; font-size:13.5px;
    box-shadow:0 12px 30px rgba(0,0,0,.5);
    opacity:0; pointer-events:none; transition:.24s ease; z-index:600;
  }}
  .toast.show {{ opacity:1; transform:translateX(-50%) translateY(0); }}

  footer {{
    text-align:center; color:var(--muted); font-size:12.5px;
    margin-top:52px; padding-top:20px; border-top:1px solid var(--line);
  }}

  /* ---------- 响应式适配 ---------- */
  @media (max-width:860px) {{
    h1 {{ font-size:30px; }}
    .grid2, .grid3, .grid-ov {{ grid-template-columns:1fr; }}
    nav a.l {{ display:none; }}
    .brand {{ margin-right:0; }}
    .author-card {{ padding:22px; }}
  }}
</style>
</head>
<body>

<div class="sky"><i class="a1"></i><i class="a2"></i><i class="a3"></i><i class="a4"></i></div>
<div id="bar"></div>

<nav>
  <div class="navin">
    <div class="brand"><img src="{imgs['icon']}" alt="专注守卫图标"><span>专注守卫 · 使用说明</span></div>
    <a class="l" href="#start">1. 开始打开</a>
    <a class="l" href="#focus">2. 专注计时</a>
    <a class="l" href="#block">3. 拦截效果</a>
    <a class="l" href="#rules">4. 规则与配置</a>
    <a class="l" href="#faq">5. 常见问题</a>
    <a class="l" href="#feedback">问题反馈</a>
  </div>
</nav>

<main class="wrap">
  <!-- HERO -->
  <header class="hero">
    <img class="hero-icon" src="{imgs['icon']}" alt="专注守卫图标">
    <div class="badge">WINDOWS 电脑纯净小工具 · 零基础图文指南</div>
    <h1>专注守卫 · 3 分钟上手指南</h1>
    <p>打开电脑老是管不住手去刷抖音、B站、YouTube？<br>
       用它开启一段专注时间，一旦你忍不住点开分心软件或网页，它会立刻“叫醒”你。</p>
    <div class="chips">
      <span class="chip ok">双击就能用，完全不用安装</span>
      <span class="chip ok">无需联网，零隐私上传</span>
      <span class="chip ok">预置抖音 / B站 / YouTube</span>
      <span class="chip ok">支持 Windows 10 / 11（64位）</span>
    </div>
  </header>

  <!-- 00 快速开始 -->
  <section id="start" class="g0">
    <div class="shead">
      <div class="snum">01</div>
      <div>
        <h2>第一步：打开软件（遇到蓝色提示别慌）</h2>
        <div class="sdesc">下载下来就是一个单独的 FocusGuard.exe 文件，双击就能直接打开。</div>
      </div>
    </div>

    <div class="grid2">
      <div class="card">
        <h3>怎么打开最省心？</h3>
        <ul class="steps">
          <li>
            <div class="step-n">1</div>
            <div class="step-body">
              <b>把 FocusGuard.exe 放到桌面</b>
              <span>或者你平时顺手打开的任意文件夹里。不用解压，也不用安装任何额外插件或运行库。</span>
            </div>
          </li>
          <li>
            <div class="step-n">2</div>
            <div class="step-body">
              <b>鼠标左键双击它</b>
              <span>第一次打开时会稍微等 1～2 秒，以后再开几乎秒开。</span>
            </div>
          </li>
          <li>
            <div class="step-n">3</div>
            <div class="step-body">
              <b>看到深蓝色窗口就成功啦</b>
              <span>软件旁边<b>不会</b>生成一堆乱七八糟的杂文件，设置会自动安静地保存在你的电脑用户目录里。</span>
            </div>
          </li>
        </ul>
      </div>

      <div class="card">
        <h3>如果弹出“Windows 已保护你的电脑”怎么办？</h3>
        <p style="font-size:13.5px;margin-bottom:12px;">因为这是开源免费的桌面小工具，没有花钱购买商业签名证书，Windows 第一次打开时可能会弹这个蓝框提醒。<b>照着下面两下点就行：</b></p>
        <div class="ss-mock">
          <h4>Windows 已保护你的电脑</h4>
          <p>Microsoft Defender SmartScreen 阻止了无法识别的应用启动。运行此应用可能会导致你的电脑存在风险。</p>
          <div class="ss-link">更多信息 <span class="ss-step-tag">第 1 步点这里</span></div>
          <div class="ss-btns">
            <span class="ss-btn go">仍要运行 <span class="ss-step-tag">第 2 步</span></span>
            <span class="ss-btn">不运行</span>
          </div>
        </div>
        <div class="tip ok" style="margin-top:14px;">
          <div class="ic">✅</div>
          <div>只需首次打开点一次，后面再打开就不会再弹啦。本软件完全离线运行，不收集任何个人数据。</div>
        </div>
      </div>
    </div>
  </section>

  <!-- 02 专注计时 -->
  <section id="focus" class="g1">
    <div class="shead">
      <div class="snum">02</div>
      <div>
        <h2>第二步：开始你的第一次专注</h2>
        <div class="sdesc">只有你手动点了“开始专注”，软件才会开启拦截；平时不点它，完全不打扰你。</div>
      </div>
    </div>

    <div class="grid3">
      <div class="shot-card">
        <img src="{imgs['idle']}" alt="主界面未开启状态" class="zoomable">
        <div class="shot-cap">
          <b>① 未开启状态</b>
          选一个时长，确认已启用拦截规则，然后点“开始专注”（右上角小箭头可随时收起为迷你胶囊）
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>

      <div class="shot-card">
        <img src="{imgs['inline']}" alt="原地自定义专注时长" class="zoomable">
        <div class="shot-cap">
          <b>② 随意修改任意分钟数</b>
          直接点中间的“45:00”或右边“自定义”，输入数字按回车就能改
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>

      <div class="shot-card">
        <img src="{imgs['focusing']}" alt="专注进行中状态" class="zoomable">
        <div class="shot-cap">
          <b>③ 专注进行中</b>
          圆环变绿代表正在守护你，点右上角 × 缩到右下角托盘继续工作；点收起箭头变成迷你胶囊
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>
    </div>

    <div class="card" style="margin-top:18px;">
      <div style="display:flex;align-items:center;gap:20px;flex-wrap:wrap;margin-bottom:14px;">
        <div class="shot-card" style="max-width:260px;flex:0 0 auto;">
          <img src="{imgs['capsule']}" alt="迷你悬浮胶囊效果图" class="zoomable" style="display:block;width:100%;">
          <div class="shot-cap">
            <b>迷你悬浮胶囊（专注中）</b>
            默认停靠右上角 5% : 5% 位置，极简不挡屏幕
            <span class="zoom-hint">点击图片可放大查看</span>
          </div>
        </div>
        <div style="flex:1;min-width:240px;">
          <h3 style="margin-bottom:8px;">📌 右上角悬浮 &amp; 迷你胶囊（v1.1.0 新增）</h3>
          <p style="font-size:13.5px;color:#cbd5e1;line-height:1.8;">
            软件打开后默认停靠在屏幕<b>右上角（距右边和上边各 5%）</b>并始终置顶悬浮。<br>
            点击 <b>开始专注</b> 后，主窗口会自动缩成左侧这个小巧的<b>迷你悬浮胶囊</b>（绿环表示专注中，琥珀环表示临时放行中，红环表示拦截中）；<br>
            按住胶囊可任意拖动，点一下或点右边展开箭头回到主窗口，右键可快捷结束专注或恢复拦截，专注完成也会自动展开回主窗口。
          </p>
        </div>
      </div>
      <div class="tip info" style="margin-top:0;">
        <div class="ic">💡</div>
        <div><b>小技巧：</b>点窗口右上角的 <b>×</b> 并没有关掉软件哦！它会乖乖躲到电脑屏幕<b>右下角的小箭头（系统托盘）</b>里继续帮你盯着。想再看窗口，双击右下角那个蓝紫小圆环图标就行。</div>
      </div>
    </div>
  </section>

  <!-- 03 拦截效果 -->
  <section id="block" class="g2">
    <div class="shead">
      <div class="snum">03</div>
      <div>
        <h2>第三步：走神时，它会这样“叫醒”你</h2>
        <div class="sdesc">在专注期间，只要你打开了规则里的娱乐软件或视频网页并停留 2 秒，屏幕就会弹出半透明遮罩并伴随声音提醒。</div>
      </div>
    </div>

    <div class="card">
      <div class="grid-ov">
        <div class="shot-card" style="margin:0;">
          <img src="{imgs['overlay']}" alt="拦截遮罩实际效果图" class="zoomable">
          <div class="shot-cap">
            <b>真实拦截效果图</b>（多显示器电脑也会全部屏幕一起遮住，防偷瞄）
            <span class="zoom-hint">点击图片可放大查看</span>
          </div>
        </div>

        <div class="callout-list">
          <div class="callout-item">
            <div class="cbadge cb1">1</div>
            <div>
              <b>精准指出你打开了什么</b>
              <p>提示卡片会清清楚楚写着是哪条规则拦住了你（比如 B站 / 抖音），并显示本次专注还剩多久。</p>
            </div>
          </div>
          <div class="callout-item">
            <div class="cbadge cb2">2</div>
            <div>
              <b>强制冷静 10 秒 + 声音提醒</b>
              <p>响起清脆提示音并倒计时。没走完前按 <span class="kbd">Esc</span> 或 <span class="kbd">Alt+F4</span> 都关不掉，帮你打断“下意识刷手机/刷视频”的惯性。</p>
            </div>
          </div>
          <div class="callout-item">
            <div class="cbadge cb3">3</div>
            <div>
              <b>点“返回专注”立刻收起</b>
              <p>马上把刚才分心的软件/网页窗口最小化，你就可以瞬间继续做正事。</p>
            </div>
          </div>
          <div class="callout-item">
            <div class="cbadge cb4">4</div>
            <div>
              <b>真有急事？允许“临时放行”</b>
              <p>等 10 秒倒计时走完，就能点“临时放行 3 分钟”。如果 3 分钟到了你还停在那个页面，它会<b>立刻再次把你拦住</b>！</p>
            </div>
          </div>
        </div>
      </div>
    </div>
  </section>

  <!-- 04 规则与配置 -->
  <section id="rules" class="g3">
    <div class="shead">
      <div class="snum">04</div>
      <div>
        <h2>第四步：自己添加想拦的软件 / 调整设置</h2>
        <div class="sdesc">点顶部切换栏的“规则与设置”，以后你想多拦什么娱乐软件或网站，随时都能自己加。</div>
      </div>
    </div>

    <div class="grid3">
      <div class="shot-card">
        <img src="{imgs['rules_top']}" alt="规则与设置页上半部分" class="zoomable">
        <div class="shot-cap">
          <b>规则列表页</b>
          左边拨动开关启停；点右边<b>小铅笔图标</b>修改或删除（鼠标停在文字上能看完整规则）
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>

      <div class="shot-card">
        <img src="{imgs['edit_dlg']}" alt="编辑拦截规则弹窗" class="zoomable">
        <div class="shot-cap">
          <b>编辑与删除规则</b>
          “删除规则”特意收在弹窗左下角，平时不容易误点；支持多个关键词用逗号隔开
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>

      <div class="shot-card">
        <img src="{imgs['rules_bottom']}" alt="拦截参数设置" class="zoomable">
        <div class="shot-cap">
          <b>拦截参数与声音设置</b>
          改完数字自动保存，点“打开目录”可一键找到电脑里的配置文件
          <span class="zoom-hint">点击图片可放大查看</span>
        </div>
      </div>
    </div>

    <div class="card" style="margin-top:18px;">
      <h3>小白也能一秒看懂：怎么新增一条拦截规则？</h3>
      <div class="grid2" style="margin-top:12px;">
        <div style="background:rgba(15,23,42,.5);border:1px solid var(--line);border-radius:14px;padding:15px 17px;">
          <b style="color:#7dd3fc;">方法 A（最傻瓜，推荐！）</b>
          <p style="font-size:14px;margin-top:6px;">先把你想拦的那个软件或游戏打开 → 回到专注守卫点 <span class="pill">从当前窗口添加</span> → 在列表里选中它点确认 → 点保存，搞定！</p>
        </div>
        <div style="background:rgba(15,23,42,.5);border:1px solid var(--line);border-radius:14px;padding:15px 17px;">
          <b style="color:#c4b5fd;">方法 B（手动拦某个网站）</b>
          <p style="font-size:14px;margin-top:6px;">点 <span class="pill">+ 添加</span> → 比如想拦微博，名称填 <b>微博</b>，关键词填 <b>微博, weibo</b>（英文逗号中文逗号都行）→ 点保存！</p>
        </div>
      </div>
    </div>

    <div class="card">
      <h3>每个参数都是干嘛的？（全部都有合理默认值，不改也很好用）</h3>
      <table>
        <thead>
          <tr>
            <th style="width:24%;">设置项</th>
            <th style="width:16%;">默认</th>
            <th>大白话说明</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td><b>首次触发宽限</b></td>
            <td><span class="pill">2 秒</span></td>
            <td>切到分心窗口后等几秒才弹遮罩，避免你只是按 <span class="kbd">Alt+Tab</span> 路过一下就误弹。填 <b>0</b> 表示一秒都不忍直接拦。</td>
          </tr>
          <tr>
            <td><b>强制冷静倒计时</b></td>
            <td><span class="pill">10 秒</span></td>
            <td>遮罩弹出后必须等多久才能点“临时放行”。如果你觉得自己太容易妥协，可以调成 <b>15</b> 或 <b>20</b> 秒。</td>
          </tr>
          <tr>
            <td><b>临时放行时长</b></td>
            <td><span class="pill">3 分钟</span></td>
            <td>倒计时结束后点“临时放行”给你的喘息时间；到点如果还停在分心页面，会立即重新拦住你。</td>
          </tr>
          <tr>
            <td><b>声音提醒</b></td>
            <td><span class="pill">开启</span></td>
            <td>触发拦截时播放内置清脆提示音；嫌吵可以关掉开关，也可以点“选择自定义 .wav”换成你喜欢的音频。</td>
          </tr>
          <tr>
            <td><b>窗口始终置顶</b></td>
            <td><span class="pill">开启</span></td>
            <td>打开后主窗口和迷你胶囊会一直悬浮在最上层；临时想看全屏视频或演示 PPT 时，可以顺手关掉。</td>
          </tr>
          <tr>
            <td><b>关闭时最小化到托盘</b></td>
            <td><span class="pill">开启</span></td>
            <td>防止你顺手点右上角 <b>×</b> 就把专注监控给关掉了；打开后只会隐藏到电脑右下角。</td>
          </tr>
        </tbody>
      </table>
      <div class="tip info">
        <div class="ic">🗂️</div>
        <div><b>配置文件放在哪儿了？</b>按 Windows 软件通用规范，它自动存放在电脑的用户目录 <span class="kbd">AppData\\Roaming\\FocusGuard\\config.json</span> 里（所以程序旁边干干净净）。想备份你的规则，点设置页最底部的 <b>打开目录</b> 就能直接看到。</div>
      </div>
    </div>
  </section>

  <!-- 05 常见问题 -->
  <section id="faq" class="g4">
    <div class="shead">
      <div class="snum">05</div>
      <div>
        <h2>新手最常问的 6 个问题</h2>
        <div class="sdesc">点开标题即可查看答案，遇到问题基本都能在这里找到解决办法。</div>
      </div>
    </div>

    <div class="faq">
      <div class="faq-item open">
        <button class="faq-q" type="button">
          <span>点右上角 × 之后软件不见了，去哪找它？怎么彻底退出？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          它没有退出，而是躲到<b>电脑桌面右下角、时间旁边的向上小箭头 ^</b> 里面了！找到那个蓝紫色小圆环图标：<br>
          • <b>双击它</b> → 重新打开主窗口；<br>
          • <b>右键点它</b> → 可以快速开始/结束专注，或者点最下面的 <b>退出软件</b> 彻底关闭。
        </div>
      </div>

      <div class="faq-item">
        <button class="faq-q" type="button">
          <span>真的不用安装任何环境吗？发给朋友或放 U 盘能直接用吗？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          完全可以！这个 <b>FocusGuard.exe</b> 已经把运行所需的所有组件打包进这一个文件里了。只要对方电脑是 <b>Windows 10 或 Windows 11（64 位）</b>，把这一个文件拷过去双击就能运行，不用装 Python、不用装 .NET、也不用联网。
        </div>
      </div>

      <div class="faq-item">
        <button class="faq-q" type="button">
          <span>软件会不会偷看我的网页内容、聊天记录或上传隐私？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          绝对不会。它<b>完全离线运行</b>，没有任何联网功能。它只在本机看一眼当前窗口最顶上标题里有没有你设置的关键词（比如“哔哩哔哩”“抖音”），不保存浏览记录，不截图，也不上传任何东西。
        </div>
      </div>

      <div class="faq-item">
        <button class="faq-q" type="button">
          <span>在浏览器里看 B站 / 抖音 / YouTube 也能拦住吗？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          可以！不管你是用 Edge、Chrome 还是其他浏览器，也不用装任何浏览器插件。只要你当前停留在那个标签页（窗口标题里出现“哔哩哔哩”“抖音”“YouTube”等字样），它就会精准识别并拦截。<b>小提醒：</b>如果你把网页切到别的标签页（比如工作文档），它就不会拦你。
        </div>
      </div>

      <div class="faq-item">
        <button class="faq-q" type="button">
          <span>怎么让它每次开机自动打开（不用手动点）？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          只需要 3 步（很简单）：<br>
          1. 右键 <b>FocusGuard.exe</b> → 点 <b>创建快捷方式</b>；<br>
          2. 同时按键盘上的 <span class="kbd">Win</span> + <span class="kbd">R</span> 键，输入 <span class="kbd">shell:startup</span> 并按回车；<br>
          3. 把刚才建好的快捷方式<b>拖进打开的文件夹</b>里就行啦！以后不想自启，把它删掉即可。
        </div>
      </div>

      <div class="faq-item">
        <button class="faq-q" type="button">
          <span>为什么我点了“开始专注”，切到 B站 没有马上弹出遮罩？</span>
          <span class="arrow">▼</span>
        </button>
        <div class="faq-a">
          先检查这 3 件事：<br>
          1. 默认有 <b>2 秒宽限时间</b>，切过去停满 2 秒才会弹出；<br>
          2. 看看“规则与设置”里对应规则左边的<b>开关是不是打开的（蓝紫色）</b>；<br>
          3. 如果你刚才点过“临时放行 3 分钟”，放行时间没到之前它不会重复打扰你，想立刻恢复可以回主界面点 <b>立即恢复拦截</b>。
        </div>
      </div>
    </div>
  </section>

  <!-- 06 问题反馈 -->
  <section id="feedback" class="g5">
    <div class="shead">
      <div class="snum">✦</div>
      <div>
        <h2>问题反馈与建议</h2>
        <div class="sdesc">如果觉得好用欢迎分享给同样想提升专注力的朋友，遇到报错、不会用或有新想法，欢迎提交 GitHub Issue。</div>
      </div>
    </div>

    <div class="author-card">
      <div class="author-info">
        <h3>GitHub Issues</h3>
        <div class="author-meta">
          <div>反馈入口：<a href="{ISSUES_URL}" target="_blank" rel="noopener noreferrer">{ISSUES_URL}</a></div>
          <div>提交时建议附上 <b>Windows 版本</b> 和问题截图，方便快速定位修复。</div>
        </div>
      </div>
      <div class="card-actions">
        <a class="link-btn" href="{ISSUES_URL}" target="_blank" rel="noopener noreferrer">前往 GitHub Issues</a>
        <button class="copy-btn" type="button" id="copyIssueBtn">复制链接</button>
      </div>
    </div>
  </section>

  <footer>
    专注守卫 FocusGuard · 离线使用说明（所有截图均已内嵌，断网也能正常查看） · MIT License
  </footer>
</main>

<!-- 图片放大灯箱 -->
<div class="lightbox" id="lightbox" title="点击任意处关闭">
  <img id="lightboxImg" src="" alt="放大预览">
</div>
<div class="toast" id="toast">已复制链接</div>

<script>
  (function() {{
    // 1. 阅读进度条
    var bar = document.getElementById('bar');
    function updateBar() {{
      var h = document.documentElement;
      var max = h.scrollHeight - h.clientHeight;
      var p = max > 0 ? (h.scrollTop / max) * 100 : 0;
      if (bar) bar.style.width = Math.min(100, Math.max(0, p)) + '%';
    }}
    window.addEventListener('scroll', updateBar, {{ passive: true }});
    updateBar();

    // 2. FAQ 展开收起
    var items = document.querySelectorAll('.faq-item .faq-q');
    for (var i = 0; i < items.length; i++) {{
      items[i].addEventListener('click', function() {{
        this.parentElement.classList.toggle('open');
      }});
    }}

    // 3. 图片灯箱放大（方便小屏查看）
    var lb = document.getElementById('lightbox');
    var lbImg = document.getElementById('lightboxImg');
    var shots = document.querySelectorAll('.zoomable');
    for (var j = 0; j < shots.length; j++) {{
      shots[j].addEventListener('click', function() {{
        lbImg.src = this.src;
        lbImg.alt = this.alt;
        lb.classList.add('show');
      }});
    }}
    lb.addEventListener('click', function() {{
      lb.classList.remove('show');
    }});
    document.addEventListener('keydown', function(e) {{
      if (e.key === 'Escape') lb.classList.remove('show');
    }});

    // 4. 一键复制 Issues 链接（含老浏览器 offline 兜底）
    var copyBtn = document.getElementById('copyIssueBtn');
    var toast = document.getElementById('toast');
    var toastTimer = null;
    function showToast(msg) {{
      toast.textContent = msg;
      toast.classList.add('show');
      if (toastTimer) clearTimeout(toastTimer);
      toastTimer = setTimeout(function() {{ toast.classList.remove('show'); }}, 2200);
    }}
    function fallbackCopy(text) {{
      var ta = document.createElement('textarea');
      ta.value = text;
      ta.style.position = 'fixed';
      ta.style.left = '-9999px';
      document.body.appendChild(ta);
      ta.focus();
      ta.select();
      var ok = false;
      try {{ ok = document.execCommand('copy'); }} catch (err) {{ ok = false; }}
      document.body.removeChild(ta);
      return ok;
    }}
    if (copyBtn) {{
      copyBtn.addEventListener('click', function() {{
        var url = '{ISSUES_URL}';
        if (navigator.clipboard && window.isSecureContext) {{
          navigator.clipboard.writeText(url).then(
            function() {{ showToast('已复制 GitHub Issues 链接'); }},
            function() {{
              showToast(fallbackCopy(url) ? '已复制 GitHub Issues 链接' : '请手动复制：' + url);
            }}
          );
        }} else {{
          showToast(fallbackCopy(url) ? '已复制 GitHub Issues 链接' : '请手动复制：' + url);
        }}
      }});
    }}
  }})();
</script>
</body>
</html>
"""

os.makedirs(os.path.dirname(OUT_HTML), exist_ok=True)
with open(OUT_HTML, "w", encoding="utf-8") as f:
    f.write(html)

size_kb = os.path.getsize(OUT_HTML) / 1024
print(f"WRITTEN: {OUT_HTML}")
print(f"SIZE: {size_kb:.1f} KB")
