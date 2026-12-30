-- =====================================================================
-- 内置演示模板（CMS 标签版）· 前台样式参考 http://www.hon-sin.com
-- 主色 #246FDD，深色 #1f2a37，可在后台「模板管理」在线修改
-- 模板标识：
--   part_header / part_footer    公共片段（{cms:include code="part_header"/} 引入）
--   index                        首页
--   list_article / list_product  列表页
--   detail_article / detail_product 详情页
--   single                        单页面（single_contact 为联系页专用，带留言表单）
--   search                        搜索结果页
-- =====================================================================

INSERT INTO cms_template (code, name, file_name, description, content) VALUES
('part_header', '公共头部', 'part_header.html', '页面 head、全局样式、顶部信息条与导航，供其他模板 include',
$tpl$<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{cms:page_title/}</title>
<meta name="keywords" content="{cms:page_keywords/}">
<meta name="description" content="{cms:page_description/}">
<style>
:root{--brand:#246FDD;--brand-dark:#1a55b4;--dark:#1f2a37;--darker:#161f2a;--text:#333;--muted:#7B8288;--line:#e7e8ed;--bg:#f7f8fa;--soft:#f2f6ff}
*{box-sizing:border-box}
html{scroll-behavior:smooth}
body{margin:0;font:14px/1.75 -apple-system,BlinkMacSystemFont,"Segoe UI","PingFang SC","Microsoft YaHei",sans-serif;color:var(--text);background:#fff}
a{color:inherit;text-decoration:none}
a:hover{color:var(--brand)}
img{max-width:100%;display:block;border:0}
ul,ol{margin:0;padding:0}
.container{max-width:1240px;margin:0 auto;padding:0 20px}
/* 顶部信息条 */
.topbar{background:var(--darker);color:#aeb8c4;font-size:12.5px}
.topbar .container{display:flex;align-items:center;justify-content:space-between;height:36px;gap:16px}
.topbar .welcome{color:#8d98a6}
.topbar a{color:#cfd6de;margin-left:16px}
.topbar a:hover{color:#fff}
/* 头部导航 */
.site-header{position:sticky;top:0;z-index:60;background:#fff;box-shadow:0 2px 12px rgba(15,35,60,.07)}
.header-inner{display:flex;align-items:center;justify-content:space-between;height:80px;gap:24px}
.brand{display:flex;align-items:center;flex:0 0 auto}
.brand .logo-img{height:46px;width:auto}
.nav{display:flex;align-items:center;gap:2px;list-style:none}
.nav>li{position:relative}
.nav>li>a{display:block;padding:0 17px;line-height:80px;font-size:15.5px;font-weight:500;color:var(--dark);white-space:nowrap}
.nav>li>a:hover,.nav>li:hover>a{color:var(--brand)}
.nav>li>a:after{content:"";display:block;height:2px;background:var(--brand);transform:scaleX(0);transition:.25s;margin-top:-2px}
.nav>li:hover>a:after{transform:scaleX(1)}
.nav .sub{position:absolute;left:50%;top:80px;transform:translateX(-50%) translateY(6px);min-width:172px;background:#fff;border-top:2px solid var(--brand);box-shadow:0 10px 28px rgba(15,35,60,.13);padding:8px 0;opacity:0;visibility:hidden;transition:.2s;border-radius:0 0 6px 6px}
.nav .sub a{display:block;padding:9px 20px;font-size:14px;color:#444;white-space:nowrap}
.nav .sub a:hover{background:var(--soft);color:var(--brand)}
.nav>li>a.active{color:var(--brand)}
.nav>li>a.active:after{transform:scaleX(1)}
.nav .sub a.active{background:var(--soft);color:var(--brand);font-weight:600}
.nav li:hover .sub{opacity:1;visibility:visible;transform:translateX(-50%) translateY(0)}
/* 按钮 */
.btn{display:inline-block;padding:11px 30px;border-radius:3px;font-size:14.5px;line-height:1.4;border:1px solid transparent;cursor:pointer;transition:.25s;background:var(--brand);color:#fff}
.btn:hover{background:var(--brand-dark);color:#fff}
.btn.ghost{background:rgba(255,255,255,.1);border-color:rgba(255,255,255,.65);color:#fff}
.btn.ghost:hover{background:#fff;color:var(--brand)}
.btn.outline{background:#fff;border-color:var(--brand);color:var(--brand)}
.btn.outline:hover{background:var(--brand);color:#fff}
/* 首页 Hero：纯 CSS 自动轮播（淡入淡出） */
.hero{position:relative;height:500px;overflow:hidden;background:#0a1c33}
.hero-slide{position:absolute;inset:0;opacity:0;animation:heroFade 18s infinite}
.hero-slide:nth-child(1){animation-delay:0s}
.hero-slide:nth-child(2){animation-delay:6s}
.hero-slide:nth-child(3){animation-delay:12s}
.hero-slide .hero-bg{position:absolute;inset:0;width:100%;height:100%;object-fit:cover}
.hero-slide:after{content:"";position:absolute;inset:0;background:linear-gradient(90deg,rgba(6,18,34,.74) 0%,rgba(6,18,34,.32) 58%,rgba(6,18,34,.05) 100%)}
.hero-inner{position:relative;z-index:2;height:100%;display:flex;flex-direction:column;justify-content:center;align-items:flex-start;color:#fff}
.hero-inner h2{margin:0 0 14px;font-size:44px;line-height:1.28;letter-spacing:1px;font-weight:700;max-width:780px}
.hero-inner p{margin:0 0 30px;font-size:17px;color:rgba(255,255,255,.86);max-width:760px}
@keyframes heroFade{0%{opacity:0}4%{opacity:1}30%{opacity:1}36%{opacity:0}100%{opacity:0}}
/* 区块标题 */
.section{padding:66px 0}
.section.alt{background:var(--bg)}
.sec-head{display:flex;align-items:flex-end;justify-content:space-between;gap:20px;flex-wrap:wrap;margin-bottom:34px}
.sec-title .en{display:block;font-size:12.5px;letter-spacing:2.5px;color:#9aa3ad;text-transform:uppercase}
.sec-title h2{margin:4px 0 0;font-size:30px;line-height:1.3;color:var(--dark);letter-spacing:1px}
.sec-title h2:after{content:"";display:block;width:44px;height:3px;background:var(--brand);margin-top:12px}
.sec-title.center{text-align:center}
.sec-title.center h2:after{margin:12px auto 0}
/* 产品 */
.cat-tabs{display:flex;flex-wrap:wrap;gap:10px;justify-content:flex-end}
.cat-tabs a{padding:9px 18px;background:#363e45;color:#fff;font-size:13.5px;border-radius:2px;transition:.2s}
.cat-tabs a:hover,.cat-tabs a.on{background:var(--brand);color:#fff}
.prod-grid{display:grid;grid-template-columns:repeat(4,1fr);gap:22px}
.prod-card{display:block;background:#fff;border:1px solid var(--line);border-radius:10px;overflow:hidden;transition:.28s}
.prod-card:hover{transform:translateY(-5px);box-shadow:0 14px 34px rgba(15,48,102,.13);border-color:#d3e2fa}
.prod-card .thumb{aspect-ratio:4/3;overflow:hidden;background:#eef3fa}
.prod-card .thumb img{width:100%;height:100%;object-fit:cover;transition:.45s}
.prod-card:hover .thumb img{transform:scale(1.06)}
.prod-card .info{padding:15px 18px 18px}
.prod-card .cat{font-size:12px;color:var(--brand);margin-bottom:4px}
.prod-card h3{margin:0 0 6px;font-size:16px;color:var(--dark);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.prod-card p{margin:0;font-size:13px;color:var(--muted);display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden;min-height:38px}
/* 关于我们 */
.about-grid{display:grid;grid-template-columns:1.05fr 1fr;gap:56px;align-items:center}
.about-visual{position:relative}
.about-visual img{width:100%;border-radius:10px;box-shadow:0 18px 40px rgba(15,40,80,.16)}
.about-badge{position:absolute;right:-12px;bottom:-18px;background:var(--brand);color:#fff;padding:14px 22px;border-radius:8px;box-shadow:0 10px 24px rgba(36,111,221,.35);text-align:center;line-height:1.3}
.about-badge b{display:block;font-size:30px}
.about-badge span{font-size:12.5px;opacity:.92}
.about-text h3{margin:18px 0 10px;font-size:19px;color:var(--dark)}
.about-text p{margin:0 0 22px;color:#5b6570;line-height:1.9}
/* 我们的优势 */
.adv-grid{display:grid;grid-template-columns:repeat(3,1fr);gap:24px}
.adv-card{display:flex;align-items:center;gap:18px;padding:26px 24px;background:#fff;border-radius:10px;box-shadow:0 2px 26px rgba(15,40,80,.07);transition:.3s}
.adv-card:hover{transform:translateY(-6px);box-shadow:0 12px 32px rgba(15,40,80,.13)}
.adv-icon{flex:0 0 64px;width:64px;height:64px;border-radius:50%;display:flex;align-items:center;justify-content:center;color:#fff;font-size:24px;font-weight:700}
.adv-icon.c1{background:#ED4014}
.adv-icon.c2{background:#F37B1D}
.adv-icon.c3{background:#1890FF}
.adv-icon.c4{background:#19BE6B}
.adv-icon.c5{background:#246FDD}
.adv-icon.c6{background:#6b5bd2}
.adv-text h4{margin:0 0 4px;font-size:18px;color:var(--dark)}
.adv-text span{font-size:13.5px;color:var(--muted)}
/* 荣誉资质 */
.honor-grid{display:grid;grid-template-columns:repeat(4,1fr);gap:22px}
.honor-grid img{width:100%;border-radius:8px;box-shadow:0 2px 18px rgba(15,40,80,.08);transition:.3s}
.honor-grid img:hover{transform:translateY(-4px);box-shadow:0 12px 28px rgba(15,40,80,.14)}
/* 新闻卡片 */
.news-grid{display:grid;grid-template-columns:repeat(2,1fr);gap:20px 24px}
.news-row{display:flex;gap:18px;padding:20px;border:1px solid var(--line);border-radius:10px;background:#fff;transition:.25s}
.news-row:hover{border-color:#cfdff9;box-shadow:0 10px 26px rgba(15,48,102,.1)}
.date-box{flex:0 0 78px;height:78px;border-radius:8px;background:var(--soft);display:flex;flex-direction:column;align-items:center;justify-content:center;line-height:1.15}
.date-box .d{font-size:27px;font-weight:700;color:var(--brand)}
.date-box .ym{font-size:12px;color:var(--muted);margin-top:4px}
.news-row .body{min-width:0;flex:1}
.news-row h3{margin:0 0 6px;font-size:16.5px;line-height:1.5;color:var(--dark);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.news-row p{margin:0;font-size:13.5px;color:var(--muted);display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}
/* 友情链接条 */
.links-strip{background:#fff;border-top:1px solid var(--line)}
.links-strip .container{display:flex;align-items:center;gap:14px;flex-wrap:wrap;padding:22px 20px}
.links-strip .label{font-weight:700;color:var(--dark);margin-right:6px}
.links-strip a{font-size:13.5px;color:var(--muted);border:1px solid var(--line);padding:5px 16px;border-radius:999px}
.links-strip a:hover{border-color:var(--brand);color:var(--brand)}
/* 页脚 */
.site-footer{background:#1c2530;color:#a9b3bf;font-size:13.5px}
.footer-main{display:grid;grid-template-columns:1.3fr 1fr 1fr 1fr 1.5fr;gap:30px;padding:52px 0 40px}
.footer-main h4{color:#fff;font-size:15.5px;margin:0 0 16px;font-weight:600}
.footer-main ul{list-style:none}
.footer-main li{margin-bottom:9px}
.footer-main a{color:#a9b3bf}
.footer-main a:hover{color:#fff}
.footer-hot{font-size:24px;font-weight:700;color:#fff;letter-spacing:1px;line-height:1.3}
.footer-contact p{margin:0 0 10px;line-height:1.75}
.footer-contact .k{color:#7f8b99;margin-right:4px}
.footer-bottom{border-top:1px solid rgba(255,255,255,.08);padding:16px 0;display:flex;justify-content:space-between;gap:14px;flex-wrap:wrap;color:#8b95a1;font-size:12.5px}
.footer-bottom a{color:#8b95a1}
/* 右侧悬浮工具 */
.side-tools{position:fixed;right:18px;bottom:90px;z-index:80;display:flex;flex-direction:column;gap:8px}
.side-tools a{width:50px;height:50px;border-radius:8px;background:#fff;box-shadow:0 4px 16px rgba(15,40,80,.16);display:flex;align-items:center;justify-content:center;font-size:12.5px;color:#5b6570;text-align:center;line-height:1.2}
.side-tools a:hover{background:var(--brand);color:#fff}
/* 内页横幅 */
.page-banner{background:linear-gradient(120deg,#0d2748 0%,#17457f 55%,#246FDD 100%);color:#fff;padding:56px 0 48px;position:relative;overflow:hidden}
.page-banner:before{content:"";position:absolute;right:-90px;top:-110px;width:380px;height:380px;border-radius:50%;background:rgba(255,255,255,.07)}
.page-banner:after{content:"";position:absolute;right:120px;bottom:-150px;width:280px;height:280px;border-radius:50%;border:36px solid rgba(255,255,255,.05)}
.page-banner h1{position:relative;margin:0 0 6px;font-size:32px;letter-spacing:1px;line-height:1.4}
.page-banner .crumb{position:relative;font-size:13.5px;color:rgba(255,255,255,.78)}
.page-banner .crumb a{color:rgba(255,255,255,.9)}
/* 内容区面包屑条 */
.crumb-bar{display:flex;align-items:center;flex-wrap:wrap;font-size:13px;color:var(--muted);line-height:1.8;padding:0 0 16px}
.crumb-bar .label{color:#9aa1a9;margin-right:2px}
.crumb-bar a{color:var(--muted)}
.crumb-bar a:hover{color:var(--brand)}
.crumb-bar .sep{margin:0 8px;color:#b9c0c9}
.crumb-bar>span:last-child{color:#4b5563}
/* 列表页布局 */
.layout{display:grid;grid-template-columns:260px 1fr;gap:28px;padding:40px 0 60px;align-items:start}
.side-box{border:1px solid var(--line);border-radius:10px;overflow:hidden;margin-bottom:22px;background:#fff}
.side-title{padding:15px 20px;background:var(--brand);color:#fff;font-size:16.5px;letter-spacing:1px}
.side-menu{padding:8px 0}
.side-menu a{display:block;padding:11px 20px;font-size:14px;color:#444;border-left:3px solid transparent;transition:.2s;line-height:1.5}
.side-menu a:hover{background:var(--soft);color:var(--brand);border-left-color:var(--brand)}
.side-menu a.active{background:var(--soft);color:var(--brand);border-left-color:var(--brand);font-weight:600}
.side-contact{padding:20px;background:var(--dark);color:#c2cbd5;border-radius:10px}
.side-contact h4{margin:0 0 6px;color:#fff;font-size:16px}
.side-contact .hot{font-size:22px;font-weight:700;color:#7fb6ff;margin:4px 0 10px;line-height:1.3}
.side-contact p{margin:0 0 4px;font-size:13px;line-height:1.7}
/* 新闻列表页 */
.news-list-page{background:#fff;border:1px solid var(--line);border-radius:10px;padding:6px 26px}
.news-item{display:flex;gap:20px;padding:24px 0;border-bottom:1px dashed var(--line)}
.news-item:last-child{border-bottom:0}
.news-item .date-box{flex:0 0 84px;height:84px}
.news-item .body{flex:1;min-width:0}
.news-item h2{margin:0 0 8px;font-size:18px;line-height:1.55;color:var(--dark)}
.news-item h2 a:hover{color:var(--brand)}
.news-item .meta{font-size:12.5px;color:var(--muted);margin-bottom:6px}
.news-item p{margin:0;color:#5b6570;font-size:13.5px}
/* 分页 */
.pagination{display:flex;gap:8px;justify-content:center;flex-wrap:wrap;padding:26px 0 4px}
.pagination a,.pagination span{min-width:38px;height:38px;line-height:36px;text-align:center;padding:0 12px;border:1px solid var(--line);border-radius:4px;background:#fff;font-size:14px;color:#555}
.pagination a:hover{border-color:var(--brand);color:var(--brand)}
.pagination .current{background:var(--brand);border-color:var(--brand);color:#fff}
/* 文章 / 单页 */
.article-box{background:#fff;border:1px solid var(--line);border-radius:10px;padding:34px 40px}
.article-box h1{margin:0 0 14px;font-size:27px;line-height:1.45;color:var(--dark)}
.article-meta{font-size:13px;color:var(--muted);padding-bottom:18px;border-bottom:1px solid var(--line);margin-bottom:22px}
.article-meta span{margin-right:18px}
.article-content{font-size:15.5px;line-height:1.95;color:#3a434d}
.article-content h2{font-size:21px;margin:26px 0 12px;color:var(--dark)}
.article-content h3{font-size:17px;margin:22px 0 10px;color:var(--dark);padding-left:12px;border-left:3px solid var(--brand)}
.article-content p{margin:0 0 16px}
.article-content img{border-radius:8px;margin:14px 0}
.article-content ul,.article-content ol{padding-left:22px;margin:0 0 16px}
.article-content li{margin-bottom:6px}
/* 产品详情 */
.detail-top{display:grid;grid-template-columns:440px 1fr;gap:38px;padding:38px 0 34px;align-items:start}
.detail-cover{border:1px solid var(--line);border-radius:10px;overflow:hidden;background:#f2f6fb}
.detail-cover img{width:100%;aspect-ratio:4/3;object-fit:cover}
.detail-info h1{margin:0 0 6px;font-size:27px;color:var(--dark);line-height:1.4}
.detail-info .sub{color:var(--muted);font-size:13px;margin-bottom:14px}
.detail-rows{border-top:1px dashed var(--line);border-bottom:1px dashed var(--line);padding:12px 0;margin-bottom:16px;display:grid;grid-template-columns:1fr 1fr;gap:6px 20px;font-size:14px}
.detail-rows .k{color:var(--muted);margin-right:6px}
.detail-rows .price{color:#e0392b;font-weight:700}
.detail-info .summary{margin:0 0 24px;color:#4d5763;line-height:1.85}
.detail-actions{display:flex;gap:12px;flex-wrap:wrap}
.detail-block{background:#fff;border:1px solid var(--line);border-radius:10px;padding:30px 36px;margin-bottom:26px}
.detail-block h3{margin:0 0 16px;font-size:19px;color:var(--dark);padding-left:12px;border-left:3px solid var(--brand)}
.param-table{width:100%;border-collapse:collapse;margin:6px 0 4px}
.param-table td{border:1px solid var(--line);padding:10px 14px;font-size:14px}
.param-table td:first-child{width:180px;background:#f7f9fc;color:#5b6570}
/* 单页面内的表格 */
.info-table,.download-table{width:100%;border-collapse:collapse;margin:8px 0 18px}
.info-table td,.download-table td,.download-table th{border:1px solid var(--line);padding:11px 16px;font-size:14.5px;text-align:left}
.info-table td:first-child{width:160px;background:#f7f9fc;color:#5b6570}
.download-table th{background:var(--soft);color:var(--dark);font-weight:600}
.dl-btn{display:inline-block;padding:5px 16px;background:var(--brand);color:#fff;border-radius:3px;font-size:13px}
.dl-btn:hover{background:var(--brand-dark);color:#fff}
/* 搜索与留言 */
.search-box{display:flex;gap:10px;margin-bottom:28px;max-width:640px}
.search-box input{flex:1;padding:11px 16px;border:1px solid var(--line);border-radius:4px;font:inherit}
.search-box input:focus{outline:none;border-color:var(--brand)}
.msg-form{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin-top:8px}
.msg-form input,.msg-form textarea{width:100%;padding:11px 14px;border:1px solid var(--line);border-radius:4px;font:inherit;background:#fff}
.msg-form input:focus,.msg-form textarea:focus{outline:none;border-color:var(--brand)}
.msg-form textarea{grid-column:1/-1;min-height:120px;resize:vertical}
.msg-form button{grid-column:1/-1;width:160px}
.msg-box{margin-top:34px;padding-top:26px;border-top:1px solid var(--line)}
.msg-box h3{margin:0 0 14px;font-size:19px;color:var(--dark);padding-left:12px;border-left:3px solid var(--brand)}
/* 响应式 */
@media(max-width:1080px){
.prod-grid{grid-template-columns:repeat(3,1fr)}
.footer-main{grid-template-columns:repeat(2,1fr)}
.about-grid{grid-template-columns:1fr;gap:36px}
.detail-top{grid-template-columns:1fr}
}
@media(max-width:900px){
.topbar .welcome{display:none}
.header-inner{height:auto;padding:12px 0;flex-direction:column;align-items:flex-start}
.nav{flex-wrap:wrap}
.nav>li>a{line-height:44px;padding:0 12px}
.nav .sub{top:44px;left:0;transform:none}
.nav li:hover .sub{transform:none}
.layout{grid-template-columns:1fr}
.adv-grid,.news-grid{grid-template-columns:1fr}
.honor-grid{grid-template-columns:repeat(2,1fr)}
.hero{height:420px}
.hero-inner h2{font-size:30px}
}
@media(max-width:640px){
.prod-grid{grid-template-columns:repeat(2,1fr)}
.footer-main{grid-template-columns:1fr}
.section{padding:44px 0}
.article-box{padding:22px 18px}
.detail-block{padding:22px 18px}
.honor-grid{grid-template-columns:1fr}
}
</style>
</head>
<body>
<div id="top"></div>
<div class="topbar">
  <div class="container">
    <div class="welcome">欢迎访问{cms:site name="site_name"/}官方网站！</div>
    <div>
      <span>服务热线：{cms:site name="contact_phone"/}</span>
      <a href="mailto:{cms:site name='contact_email'}">{cms:site name="contact_email"/}</a>
    </div>
  </div>
</div>
<header class="site-header">
  <div class="container header-inner">
    <a class="brand" href="/">{cms:logo/}</a>
    <ul class="nav">
      <li><a href="/">首页</a></li>
      <li><a href="/page/about">关于我们</a>
        <div class="sub">
          <a href="/page/about">公司简介</a>
          <a href="/page/culture">企业文化</a>
        </div>
      </li>
      <li><a href="/list/products">产品中心</a>
        <div class="sub">
          {cms:categorylist channel="product" parent="{cms:category id='products' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
        </div>
      </li>
      <li><a href="/list/news">新闻资讯</a>
        <div class="sub">
          {cms:categorylist channel="article" parent="{cms:category id='news' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
        </div>
      </li>
      <li><a href="/page/download">下载中心</a></li>
      <li><a href="/page/contact">联系我们</a></li>
    </ul>
  </div>
</header>
<main>$tpl$),

('part_footer', '公共底部', 'part_footer.html', '页面底部：友情链接、页脚导航、联系方式、版权备案、统计代码',
$tpl$</main>
<div class="links-strip">
  <div class="container">
    <span class="label">友情链接</span>
    {cms:link limit="10"}<a href="{field:url}" target="_blank" rel="noopener">{field:name}</a>{/cms:link}
  </div>
</div>
<footer class="site-footer">
  <div class="container">
    <div class="footer-main">
      <div>
        <h4>关于我们</h4>
        <ul>
          <li><a href="/page/about">公司简介</a></li>
          <li><a href="/page/culture">企业文化</a></li>
          <li><a href="/page/download">下载中心</a></li>
          <li><a href="/page/contact">联系我们</a></li>
        </ul>
      </div>
      <div>
        <h4>产品中心</h4>
        <ul>
          {cms:categorylist channel="product" parent="{cms:category id='products' field='id'}"}<li><a href="{field:url}">{field:name}</a></li>{/cms:categorylist}
        </ul>
      </div>
      <div>
        <h4>新闻资讯</h4>
        <ul>
          {cms:categorylist channel="article" parent="{cms:category id='news' field='id'}"}<li><a href="{field:url}">{field:name}</a></li>{/cms:categorylist}
        </ul>
      </div>
      <div>
        <h4>快速入口</h4>
        <ul>
          <li><a href="/page/contact#msg">在线留言</a></li>
          <li><a href="/search">站内搜索</a></li>
          <li><a href="#top">返回顶部</a></li>
        </ul>
      </div>
      <div class="footer-contact">
        <h4>联系方式</h4>
        <div class="footer-hot">{cms:site name="contact_phone"/}</div>
        <p style="font-size:12.5px;color:#7f8b99">{cms:site name="contact_hours"/}</p>
        <p><span class="k">营销中心：</span>{cms:site name="contact_address"/}</p>
        <p><span class="k">生产基地：</span>浙江省宁波市杭州湾新区滨海四路325号</p>
        <p><span class="k">邮箱：</span><a href="mailto:{cms:site name='contact_email'}">{cms:site name="contact_email"/}</a></p>
      </div>
    </div>
    <div class="footer-bottom">
      <div>{cms:site name="copyright"/}</div>
      <div><a href="https://beian.miit.gov.cn" target="_blank" rel="noopener">{cms:site name="icp_no"/}</a>　{cms:site name="police_no"/}</div>
    </div>
  </div>
</footer>
<div class="side-tools">
  <a href="tel:{cms:site name='contact_phone'}">电话</a>
  <a href="/page/contact#msg">留言</a>
  <a href="#top">顶部</a>
</div>
{cms:site name="analytics_code"/}
</body>
</html>$tpl$),

('index', '首页', 'index.html', '首页：轮播 Banner、产品中心、关于我们、我们的优势、荣誉资质、新闻资讯',
$tpl${cms:include code="part_header"/}

<div class="hero">
  {cms:banner group="home" limit="3"}
  <div class="hero-slide">
    <img class="hero-bg" src="{field:image}" alt="{field:title}">
    <div class="container hero-inner">
      <h2>{field:title}</h2>
      <p>{field:subtitle}</p>
      <a class="btn ghost" href="{field:link_url}">了解更多</a>
    </div>
  </div>
  {/cms:banner}
</div>

<section class="section">
  <div class="container">
    <div class="sec-head">
      <div class="sec-title"><span class="en">PRODUCTS CENTER</span><h2>产品中心</h2></div>
      <div class="cat-tabs">
        <a class="on" href="/list/products">全部产品</a>
        {cms:categorylist channel="product" parent="{cms:category id='products' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
      </div>
    </div>
    <div class="prod-grid">
      {cms:productlist category="products" includeChildren="true" recommend="1" limit="8" order="sort_order asc"}
      <a class="prod-card" href="{field:url}">
        <div class="thumb"><img src="{field:cover}" alt="{field:name}"></div>
        <div class="info">
          <div class="cat">{field:category_name}</div>
          <h3>{field:name}</h3>
          <p>{field:summary len="46"}</p>
        </div>
      </a>
      {/cms:productlist}
    </div>
  </div>
</section>

<section class="section alt">
  <div class="container">
    <div class="about-grid">
      <div class="about-visual">
        <img src="/uploads/about.svg" alt="{cms:site name='site_name'}">
        <div class="about-badge"><b>10+</b><span>年行业深耕经验</span></div>
      </div>
      <div class="about-text">
        <div class="sec-title"><span class="en">ABOUT US</span><h2>关于我们</h2></div>
        <h3>{cms:site name="site_name"}</h3>
        <p>{cms:page code="about" field="content" len="330"}</p>
        <a class="btn" href="/page/about">查看更多</a>
      </div>
    </div>
  </div>
</section>

<section class="section">
  <div class="container">
    <div class="sec-head" style="justify-content:center">
      <div class="sec-title center"><span class="en">OUR STRENGTHS</span><h2>我们的优势</h2></div>
    </div>
    <div class="adv-grid">
      <div class="adv-card"><span class="adv-icon c1">专</span><div class="adv-text"><h4>20+ 专利证书</h4><span>10 年行业经验、20 项专利证书</span></div></div>
      <div class="adv-card"><span class="adv-icon c2">客</span><div class="adv-text"><h4>500+ 客户案例</h4><span>全行业 500+ 客户案例</span></div></div>
      <div class="adv-card"><span class="adv-icon c3">厂</span><div class="adv-text"><h4>优越的生产环境</h4><span>上万平米厂房与自动化存储仓库</span></div></div>
      <div class="adv-card"><span class="adv-icon c4">价</span><div class="adv-text"><h4>产品价格合理</h4><span>厂家直销、免去中间利益叠加</span></div></div>
      <div class="adv-card"><span class="adv-icon c5">研</span><div class="adv-text"><h4>独立的研发中心</h4><span>研发人员工作经验均在 10 年以上</span></div></div>
      <div class="adv-card"><span class="adv-icon c6">服</span><div class="adv-text"><h4>完善的售后服务</h4><span>多名专业售后服务人员</span></div></div>
    </div>
  </div>
</section>

<section class="section alt">
  <div class="container">
    <div class="sec-head" style="justify-content:center">
      <div class="sec-title center"><span class="en">HONOR</span><h2>荣誉资质</h2></div>
    </div>
    <div class="honor-grid">
      <img src="/uploads/honor-1.svg" alt="高新技术企业">
      <img src="/uploads/honor-2.svg" alt="ISO 9001 体系认证">
      <img src="/uploads/honor-3.svg" alt="专精特新中小企业">
      <img src="/uploads/honor-4.svg" alt="发明专利 20+ 项">
    </div>
  </div>
</section>

<section class="section">
  <div class="container">
    <div class="sec-head">
      <div class="sec-title"><span class="en">NEWS AND INFORMATION</span><h2>新闻资讯</h2></div>
      <a class="btn outline" href="/list/news">全部新闻</a>
    </div>
    <div class="news-grid">
      {cms:articlelist category="news" includeChildren="true" limit="6" order="is_top desc, published_at desc"}
      <a class="news-row" href="{field:url}">
        <div class="date-box"><span class="d">{field:published_at format="dd"}</span><span class="ym">{field:published_at format="yyyy-MM"}</span></div>
        <div class="body">
          <h3>{field:title}</h3>
          <p>{field:summary len="70"}</p>
        </div>
      </a>
      {/cms:articlelist}
    </div>
  </div>
</section>

{cms:include code="part_footer"/}$tpl$),

('list_article', '文章列表页', 'list_article.html', '新闻资讯类栏目的列表页：左侧栏目导航，右侧图文列表 + 分页',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:context field="category_name"/}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container layout">
  <aside>
    <div class="side-box">
      <div class="side-title">新闻资讯</div>
      <div class="side-menu">
        <a href="/list/news">全部资讯</a>
        {cms:categorylist channel="article" parent="{cms:category id='news' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
      </div>
    </div>
    <div class="side-contact">
      <h4>咨询热线</h4>
      <div class="hot">{cms:site name="contact_phone"/}</div>
      <p>{cms:site name="contact_hours"/}</p>
      <p>{cms:site name="contact_email"/}</p>
    </div>
  </aside>
  <section class="main">
    <div class="crumb-bar"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div>
    <div class="news-list-page">
      {cms:articlelist category="{cms:context field='category_id'}" includeChildren="true" page="true" limit="8" order="is_top desc, published_at desc"}
      <div class="news-item">
        <div class="date-box"><span class="d">{field:published_at format="dd"}</span><span class="ym">{field:published_at format="yyyy-MM"}</span></div>
        <div class="body">
          <h2><a href="{field:url}">{field:title}</a></h2>
          <div class="meta">{field:category_name} · 阅读 {field:view_count}</div>
          <p>{field:summary len="110"}</p>
        </div>
      </div>
      {/cms:articlelist}
    </div>
    {cms:pagelist/}
  </section>
</div>

{cms:include code="part_footer"/}$tpl$),

('list_product', '产品列表页', 'list_product.html', '产品中心栏目的列表页：左侧产品分类，右侧产品网格 + 分页',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:context field="category_name"/}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container layout">
  <aside>
    <div class="side-box">
      <div class="side-title">产品中心</div>
      <div class="side-menu">
        <a href="/list/products">全部产品</a>
        {cms:categorylist channel="product" parent="{cms:category id='products' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
      </div>
    </div>
    <div class="side-contact">
      <h4>咨询热线</h4>
      <div class="hot">{cms:site name="contact_phone"/}</div>
      <p>{cms:site name="contact_hours"/}</p>
      <p>{cms:site name="contact_email"/}</p>
    </div>
  </aside>
  <section class="main">
    <div class="crumb-bar"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div>
    <div class="prod-grid" style="grid-template-columns:repeat(3,1fr)">
      {cms:productlist category="{cms:context field='category_id'}" includeChildren="true" page="true" limit="9" order="sort_order asc"}
      <a class="prod-card" href="{field:url}">
        <div class="thumb"><img src="{field:cover}" alt="{field:name}"></div>
        <div class="info">
          <div class="cat">{field:category_name}</div>
          <h3>{field:name}</h3>
          <p>{field:summary len="44"}</p>
        </div>
      </a>
      {/cms:productlist}
    </div>
    {cms:pagelist/}
  </section>
</div>

{cms:include code="part_footer"/}$tpl$),

('detail_article', '文章详情页', 'detail_article.html', '新闻资讯详情页：左侧分类与相关资讯，右侧正文',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:article field="title" len="40"}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container"><div class="crumb-bar" style="padding-top:18px"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div></div>

<div class="container layout">
  <aside>
    <div class="side-box">
      <div class="side-title">新闻资讯</div>
      <div class="side-menu">
        <a href="/list/news">全部资讯</a>
        {cms:categorylist channel="article" parent="{cms:category id='news' field='id'}"}<a href="{field:url}">{field:name}</a>{/cms:categorylist}
      </div>
    </div>
    <div class="side-box">
      <div class="side-title">相关资讯</div>
      <div class="side-menu">
        {cms:articlelist category="{cms:article field='category_id'}" excludeId="{cms:article field='id'}" limit="6" order="published_at desc"}<a href="{field:url}">{field:title len="18"}</a>{/cms:articlelist}
      </div>
    </div>
  </aside>
  <article class="article-box">
    <h1>{cms:article field="title"}</h1>
    <div class="article-meta">
      <span>发布时间：{cms:article field="published_at" format="yyyy-MM-dd HH:mm"}</span>
      <span>栏目：{cms:article field="category_name"}</span>
      <span>作者：{cms:article field="author" default="管理员"}</span>
      <span>阅读：{cms:article field="view_count"}</span>
    </div>
    <div class="article-content">{cms:article field="content"}</div>
  </article>
</div>

{cms:include code="part_footer"/}$tpl$),

('detail_product', '产品详情页', 'detail_product.html', '产品详情页：左侧产品图，右侧型号价格咨询按钮，下方技术参数、产品介绍与相关产品',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:product field="name"}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container"><div class="crumb-bar" style="padding-top:18px"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div></div>

<div class="container">
  <div class="detail-top">
    <div class="detail-cover"><img src="{cms:product field='cover'}" alt="{cms:product field='name'}"></div>
    <div class="detail-info">
      <h1>{cms:product field="name"}</h1>
      <div class="sub">{cms:product field="category_name"} · 型号：{cms:product field="model" default="—"}</div>
      <div class="detail-rows">
        <div><span class="k">产品型号：</span>{cms:product field="model" default="—"}</div>
        <div><span class="k">产品价格：</span><span class="price">{cms:product field="price" default="面议"}</span></div>
        <div><span class="k">所属栏目：</span>{cms:product field="category_name"}</div>
        <div><span class="k">浏览次数：</span>{cms:product field="view_count"}</div>
      </div>
      <p class="summary">{cms:product field="summary"}</p>
      <div class="detail-actions">
        <a class="btn" href="/page/contact#msg">立即咨询</a>
        <a class="btn outline" href="tel:{cms:site name='contact_phone'}">电话咨询：{cms:site name="contact_phone"}</a>
      </div>
    </div>
  </div>

  <div class="detail-block">
    <h3>技术参数</h3>
    {cms:product field="params_html"}
  </div>
  <div class="detail-block">
    <h3>产品介绍</h3>
    <div class="article-content">{cms:product field="content"}</div>
  </div>
</div>

<section class="section alt" style="padding-top:10px">
  <div class="container">
    <div class="sec-head">
      <div class="sec-title"><span class="en">RELATED PRODUCTS</span><h2>相关产品</h2></div>
      <a class="btn outline" href="/list/products">更多产品</a>
    </div>
    <div class="prod-grid">
      {cms:productlist category="products" includeChildren="true" excludeId="{cms:product field='id'}" limit="4" order="sort_order asc"}
      <a class="prod-card" href="{field:url}">
        <div class="thumb"><img src="{field:cover}" alt="{field:name}"></div>
        <div class="info"><div class="cat">{field:category_name}</div><h3>{field:name}</h3><p>{field:summary len="40"}</p></div>
      </a>
      {/cms:productlist}
    </div>
  </div>
</section>

{cms:include code="part_footer"/}$tpl$),

('single', '单页面', 'single.html', '公司简介、企业文化、下载中心等单页面：左侧页面导航，右侧正文',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:page field="title"}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container"><div class="crumb-bar" style="padding-top:18px"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div></div>

<div class="container layout">
  <aside>
    <div class="side-box">
      <div class="side-title">关于弘信</div>
      <div class="side-menu">
        <a href="/page/about">公司简介</a>
        <a href="/page/culture">企业文化</a>
        <a href="/page/download">下载中心</a>
        <a href="/page/contact">联系我们</a>
      </div>
    </div>
    <div class="side-contact">
      <h4>咨询热线</h4>
      <div class="hot">{cms:site name="contact_phone"/}</div>
      <p>{cms:site name="contact_hours"/}</p>
      <p>{cms:site name="contact_email"/}</p>
    </div>
  </aside>
  <article class="article-box article-content">
    <h1 style="font-size:26px">{cms:page field="title"}</h1>
    {cms:page field="content"}
  </article>
</div>

{cms:include code="part_footer"/}$tpl$),

('single_contact', '单页面（联系我们）', 'single_contact.html', '联系我们专用单页模板：正文下方带在线留言表单（存在 single_<页面code> 时前台优先使用）',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>{cms:page field="title"}</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container"><div class="crumb-bar" style="padding-top:18px"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div></div>

<div class="container layout">
  <aside>
    <div class="side-box">
      <div class="side-title">关于弘信</div>
      <div class="side-menu">
        <a href="/page/about">公司简介</a>
        <a href="/page/culture">企业文化</a>
        <a href="/page/download">下载中心</a>
        <a href="/page/contact">联系我们</a>
      </div>
    </div>
    <div class="side-contact">
      <h4>咨询热线</h4>
      <div class="hot">{cms:site name="contact_phone"/}</div>
      <p>{cms:site name="contact_hours"/}</p>
      <p>{cms:site name="contact_email"/}</p>
    </div>
  </aside>
  <article class="article-box">
    <h1 style="margin:0 0 18px;font-size:26px">{cms:page field="title"}</h1>
    <div class="article-content">{cms:page field="content"}</div>
    <div class="msg-box" id="msg">
      <h3>在线留言</h3>
      {cms:messageform/}
    </div>
  </article>
</div>

{cms:include code="part_footer"/}$tpl$),

('search', '搜索结果页', 'search.html', '按关键词搜索文章与产品',
$tpl${cms:include code="part_header"/}

<div class="page-banner">
  <div class="container">
    <h1>站内搜索</h1>
    <div class="crumb">{cms:crumb/}</div>
  </div>
</div>

<div class="container" style="padding:44px 0 60px">
  <div class="crumb-bar" style="margin-top:-22px"><span class="label">当前位置：</span>{cms:crumb sep=">" home="首页"/}</div>
  <form class="search-box" method="get" action="/search">
    <input type="text" name="keyword" value="{cms:query name='keyword'}" placeholder="请输入关键词，如：石墨舟、石墨坩埚">
    <button class="btn" type="submit">搜索</button>
  </form>
  <div class="sec-head" style="margin-bottom:18px">
    <div class="sec-title"><span class="en">ARTICLES</span><h2>文章结果</h2></div>
  </div>
  <div class="news-list-page">
    {cms:articlelist keyword="{cms:query name='keyword'}" page="true" limit="8" order="published_at desc"}
    <div class="news-item">
      <div class="date-box"><span class="d">{field:published_at format="dd"}</span><span class="ym">{field:published_at format="yyyy-MM"}</span></div>
      <div class="body">
        <h2><a href="{field:url}">{field:title}</a></h2>
        <div class="meta">{field:category_name} · 阅读 {field:view_count}</div>
        <p>{field:summary len="90"}</p>
      </div>
    </div>
    {/cms:articlelist}
  </div>
  {cms:pagelist/}

  <div class="sec-head" style="margin:44px 0 18px">
    <div class="sec-title"><span class="en">PRODUCTS</span><h2>产品结果</h2></div>
  </div>
  <div class="prod-grid" style="grid-template-columns:repeat(3,1fr)">
    {cms:productlist keyword="{cms:query name='keyword'}" limit="9" order="sort_order asc"}
    <a class="prod-card" href="{field:url}">
      <div class="thumb"><img src="{field:cover}" alt="{field:name}"></div>
      <div class="info"><div class="cat">{field:category_name}</div><h3>{field:name}</h3><p>{field:summary len="44"}</p></div>
    </a>
    {/cms:productlist}
  </div>
</div>

{cms:include code="part_footer"/}$tpl$)
ON CONFLICT (code) DO NOTHING;
