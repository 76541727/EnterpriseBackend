# 企业网站 CMS 管理系统

通用企业官网后台：**soybean-admin（Vue3 + NaiveUI）** 管理端 + **.NET Framework 4.5 Web API 2（OWIN 自宿主）** 服务端 + **PostgreSQL**，
并内置一套 **自研 CMS 模板解析引擎**，前台直接用 `{cms:xxx}` 标签套模板输出页面。

```
┌──────────────┐    /api/*     ┌───────────────────────────┐   Dapper    ┌────────────┐
│ 管理后台      │ ───────────▶ │ Cms.Api (OWIN 自宿主:5080) │ ─────────▶ │ PostgreSQL │
│ soybean-admin│               │  ├─ Web API   /api/**     │             └────────────┘
│ (9725)       │               │  ├─ 前台渲染   /           │
└──────────────┘               │  ├─ 模板引擎   {cms:标签}  │
                               │  └─ 静态资源   /uploads    │
                               └───────────────────────────┘
```

## 一、目录结构

| 路径 | 说明 |
| --- | --- |
| `db/01_schema.sql` | 建表脚本（14 张表 + 索引） |
| `db/02_seed.sql` | 初始化数据：管理员、站点设置、栏目、文章、产品、Banner、友链、留言（演示内容为**宁波弘信新材料科技有限公司**，参考 hon-sin.com） |
| `db/03_templates.sql` | 10 个内置模板（公共头尾 `part_header`/`part_footer` + 首页/文章列表/产品列表/文章详情/产品详情/单页/联系我们 `single_contact`/搜索） |
| `server/Cms.Data/` | 数据层（net45 类库）：Models + Dapper 仓储 |
| `server/Cms.Api/` | 接口层（net45 控制台 Exe，OWIN 自宿主）：Web API 控制器、模板引擎、前台渲染中间件 |
| `server/Cms.Api/wwwroot/uploads/` | 上传文件目录（静态挂载到 `/uploads`），含演示用 SVG/PDF 素材 |
| `admin/` | 管理后台（soybean-admin v2.3.1） |
| `scripts/make_site_assets.py` | 生成演示素材（Logo、Banner、产品图、荣誉图、PDF）到 `wwwroot/uploads` |
| `scripts/api_test.py` | 后端接口自动化测试（75 项） |
| `scripts/ui_test.py` | 后台 UI 冒烟测试（Playwright） |
| `scripts/front_shot.py` | 前台页面截图脚本（9 个路由） |
| `docs/screenshots/` | 后台 / 前台运行截图 |
| `.devdb/` | 开发用隔离 PostgreSQL 数据实例（端口 55432，可删） |

## 二、快速启动

### 1. 数据库

```bash
# 已有 PostgreSQL（把库建好后依次执行三个脚本）
createdb -U postgres -h 127.0.0.1 -p 5432 cms
psql -U postgres -h 127.0.0.1 -p 5432 -d cms -f db/01_schema.sql
psql -U postgres -h 127.0.0.1 -p 5432 -d cms -f db/02_seed.sql
psql -U postgres -h 127.0.0.1 -p 5432 -d cms -f db/03_templates.sql
```

脚本执行时请确保客户端编码为 UTF-8（PowerShell 中先 `$env:PGCLIENTENCODING="UTF8"`）。

### 2. 后端（.NET Framework 4.5，需 .NET Framework 4.5+ 与 dotnet SDK 编译）

```bash
cd server/Cms.Api
dotnet build
bin/Debug/net45/Cms.Api.exe            # 默认 http://127.0.0.1:5080
# 或指定端口：bin/Debug/net45/Cms.Api.exe http://127.0.0.1:6000
```

- 配置在 `server/Cms.Api/appsettings.json`：`server.url`、`database.connectionString`、`auth.secret`、`auth.tokenExpireMinutes`、`upload.*`。
- 首次运行会自动创建缺失的 `wwwroot/uploads` 目录。
- 启动后可直接访问前台：<http://127.0.0.1:5080/>

### 3. 管理后台（Node ≥ 20，pnpm）
![界面预览](docs/screenshots/04-content-page.png)
```bash
cd admin
pnpm install        # 国内网络可加 npm_config_registry=https://registry.npmmirror.com
pnpm dev            # 开发模式，代理 /proxy-default → http://127.0.0.1:5080/api，/uploads → 后端
# 或构建后用预览服务
pnpm build && pnpm preview --port 9725
```

- 开发地址：<http://localhost:9527>（`.env` 中 `VITE_PORT`），预览地址：<http://127.0.0.1:9725>
- 默认账号：**admin / admin123**
- 生产环境（`.env.prod`）：`VITE_SERVICE_BASE_URL` 填后端站点地址，前端请求会自动拼 `/api`。

### 4. 演示站内容与前台示例路由
![界面预览](docs/screenshots/front-09-download.png)
初始化数据（`db/02_seed.sql` + `db/03_templates.sql`）是一套完整的企业官网演示数据，栏目结构、文案、配色与区块布局参考石墨碳素材料行业网站：

- 站点设置：公司名、Logo、ICP 备案号、SEO 三项、上海营销中心地址 / 电话 `021-xxxxxxxx` / 热线 `139xxxxxxxx` / 邮箱 / `7*24 小时服务热线`
- 单页面 4 个：公司简介 `about`、企业文化 `culture`、联系我们 `contact`（含联系信息表格 + 在线留言表单）、下载中心 `download`（含 2 个 PDF 下载）
- 栏目 13 个（两级）：新闻资讯（公司动态 / 行业资讯 / 常见问题）、产品中心（石墨原材料 / 石墨舟及配件 / 半导体石墨 / 新能源石墨 / 石墨异形件 / 石墨衍生制品 / 陶瓷配件 / 热弯石墨件）
- 文章 11 篇、产品 22 个（含型号 / 图集 / 技术参数 jsonb）、Banner 3 张、友链 1 条、留言 2 条
- 演示素材（`logo.svg`、`banner-1~3.svg`、`p-*.svg`、`honor-1~4.svg`、`about.svg`、`files/*.pdf`）由 `scripts/make_site_assets.py` 生成，纯占位图，可随时重跑
- 前台样式集中在 `part_header` 模板的 `<style>` 里（主色 `#246FDD`，深色页脚，首页用纯 CSS 淡入轮播，无前端 JS 依赖）

前台示例地址（后端 `http://127.0.0.1:5080`）：

| 类型 | 地址 |
| --- | --- |
| 首页 | <http://127.0.0.1:5080/> |
| 栏目列表 | `/list/news`、`/list/company-news`、`/list/products`、`/list/semiconductor`、`/list/news?page=2` |
| 文章详情 | `/article/1` |
| 产品详情 | `/product/9` |
| 单页面 | `/page/about`、`/page/culture`、`/page/download`、`/page/contact` |
| 搜索 | `/search?keyword=石墨舟` |

## 三、功能模块

| 模块 | 页面 | 说明 |
| --- | --- | --- |
| 首页 | `/home` | 文章/产品/模板/单页/Banner/留言统计、总阅读量、最新留言、最近文章、快捷入口 |
| 网站管理 | `/site/setting` | 4 个分组 Tab：基本设置（网站名称、Logo、Favicon、域名、版权）、SEO 优化（标题/关键词/描述）、统计与备案（流量统计代码、ICP 备案号、公安备案号）、联系方式（电话/邮箱/地址/地图） |
| 内容管理 · 单页面 | `/content/page` | 公司介绍、联系我们等；code 唯一（前台 `/page/{code}`），支持 HTML 正文、SEO、状态、排序 |
| 内容管理 · 栏目管理 | `/content/category` | **无限层级**树表；文章频道 / 产品频道隔离；slug 别名、封面、SEO；删除前校验子栏目与内容，父级选择自动排除自身子树 |
| 内容管理 · 新闻资讯 | `/content/article` | 栏目树筛选（默认含子栏目）、关键词、状态、推荐/置顶标记、批量删除；抽屉含副标题、摘要、标签、封面、HTML 正文、发布时间、SEO |
| 内容管理 · 产品管理 | `/content/product` | 同文章 + 型号、价格、图集（多图）、技术参数（动态名值对，jsonb 存储） |
| 运营管理 · Banner 广告 | `/operation/banner` | 广告位分组（如 home）、图片、链接、target、排序、上下线状态、**定时投放**（start_at / end_at） |
| 运营管理 · 友情链接 | `/operation/link` | 名称、URL（校验 http/https）、Logo、描述、排序、状态 |
| 运营管理 · 留言板 | `/operation/message` | 未读/已读、查看与回复（打开未读自动标已读）、搜索、状态切换、删除 |
| 媒体库 | `/media` | 上传记录卡片网格：缩略图/文件图标、文件名、大小、上传时间；按文件名/扩展名搜索、按图片/文档/其他筛选；支持多选批量删除、复制链接、打开、删除（同时清理磁盘文件）；顶部可直接上传（可多选） |
| 模板管理 | `/template` | 左侧代码编辑（等宽字体、Ctrl+S 保存），右侧 iframe **实时预览**（可用当前未保存内容预览），样例数据切换，标签速查点击插入光标处 |
| 修改密码 | `/password` | 顶部头像下拉菜单或左侧菜单进入；原密码 + 新密码 + 确认新密码，前端校验（6~50 位、不能与原密码相同、两次一致）、服务端复核原密码；修改成功后弹窗提示并自动退出，需用新密码重新登录 |

**模板管理之外的亮点**
- 统一响应信封 `{code, msg, data}`：`0000` 成功、`8888` 未登录/令牌失效（前端自动登出）、`4000` 参数错误、`4001` 登录失败、`4004` 未找到、`5000` 服务器错误。
- 令牌为 HMAC-SHA256 自包含令牌（`base64url(payload).sig`），支持 `refreshToken`；密码 PBKDF2-SHA1 10 万次加盐。
- 上传：白名单扩展名 + 大小限制，按 `yyyyMM` 分目录，`<guid>.<ext>` 重命名，写入 `cms_upload` 便于追溯。
- 前台渲染中间件与接口同源同端口：`/` `/list/{id|slug}` `/article/{id}` `/product/{id}` `/page/{code}` `/search?keyword=`，未发布/不存在返回 404 页面；`/page/{code}` 若存在 `single_{code}` 模板（如 `single_contact`）则优先使用该模板。

## 四、接口一览（均以 `/api` 开头）

| 模块 | 方法与路径 |
| --- | --- |
| 认证 | `POST /auth/login`、`POST /auth/refreshToken`、`GET /auth/getUserInfo`、`POST /auth/changePassword` |
| 仪表盘 | `GET /dashboard/summary` |
| 站点设置 | `GET /site/settings`、`PUT /site/settings`（`{items:[{key,value}]}` 批量 upsert） |
| 上传 | `POST /upload`（multipart，字段名 `file`） |
| 单页面 | `GET /single-pages`（分页）、`GET /single-pages/all`、`GET|PUT|DELETE /single-pages/{id}`、`POST /single-pages` |
| 栏目 | `GET /categories?tree=1&channel=`、`GET /categories/all`、`GET|PUT|DELETE /categories/{id}`、`POST /categories` |
| 文章 | `GET /articles`（`categoryId, includeChildren, keyword, status, isRecommend, isTop, page, pageSize`）、`POST /articles`、`GET|PUT|DELETE /articles/{id}`、`POST /articles/batch-delete` |
| 产品 | `GET /products`（同上）、`POST /products`、`GET|PUT|DELETE /products/{id}`、`POST /products/batch-delete` |
| Banner | `GET /banners`、`GET /banners/groups`、`POST /banners`、`GET|PUT|DELETE /banners/{id}` |
| 友链 | `GET /links`、`POST /links`、`GET|PUT|DELETE /links/{id}` |
| 留言 | `GET /messages`、`GET /messages/unread-count`、`GET /messages/{id}`、`PUT /messages/{id}/reply`、`PUT /messages/{id}/status`、`DELETE /messages/{id}` |
| 公开留言 | `POST /portal/message`（前台表单，无需登录，同 IP 10 秒限流） |
| 媒体库 | `GET /media`（`keyword, type=image|doc|other, page, pageSize`）、`DELETE /media/{id}`（删记录并删磁盘文件）、`POST /media/batch-delete`（`{ids}`） |
| 模板 | `GET /templates`、`GET /templates/{id}`、`POST /templates`、`PUT|DELETE /templates/{id}`、`POST /templates/preview`（`{code, content?, sampleId?}` → `{html}`）、`GET /templates/tags`（标签文档） |

除 `/auth/*` 与 `/portal/message` 外均需请求头 `Authorization: Bearer <token>`。

## 五、CMS 模板引擎

### 1. 语法

- 自闭合标签：`{cms:site name="site_name"/}`、`{cms:logo/}`、`{cms:article field="title"/}`
- 成对标签（循环/区块）：`{cms:articlelist category="2"}...{/cms:articlelist}`
- 循环体内字段：`{field:title}`、`{field:summary len="80"}`、`{field:published_at format="yyyy-MM-dd"}`
- 属性值可镶嵌标签（内层用单引号）：`parent="{cms:context field='category_id'}"`
- 修饰符：`len`（截断并加省略号，去 HTML）、`format`（日期格式，默认 `yyyy-MM-dd`）、`default`（空值默认）、`raw="true"`（关闭 HTML 编码）；
  `content`、`params_html`、`gallery_html`、`html`、`body` 默认原样输出，其余字段默认 HTML 转义。
- 模板中如含 CSS/JS 的普通 `{}`，不会被误当标签（只有 `{cms:` / `{field:` 开头的才解析）。

### 2. 标签速查

| 分类 | 标签 | 说明 |
| --- | --- | --- |
| 站点 | `{cms:site name="site_name"/}` | 输出站点设置项：`site_name/site_logo/icp_no/police_no/analytics_code/contact_phone/contact_email/contact_address` 等 |
| 站点 | `{cms:logo/}` | 输出 Logo `<img>`（未上传则空串） |
| SEO | `{cms:page_title/}`、`{cms:page_keywords/}`、`{cms:page_description/}` | 当前页面 SEO 三项 |
| 公共 | `{cms:crumb/}`、`{cms:pagelist/}`、`{cms:messageform/}`、`{cms:include code="part_header"/}` | 面包屑（可 `sep=">" home="首页"` 定制分隔符与首页文案，别名 `{cms:breadcrumb/}`、`{cms:position/}`）/ 分页条 / 留言表单 / 引入公共片段 |
| 变量 | `{cms:query name="keyword" default=""/}`、`{cms:context field="category_id"/}` | 地址栏参数 / 上下文（`category_id / category_name / keyword`） |
| 单页 | `{cms:page code="about" field="content"/}`、`{cms:singlelist limit="5"}{field:title}{/cms:singlelist}` | 指定单页字段 / 遍历单页面 |
| 栏目 | `{cms:category id="1" field="name"/}`、`{cms:categorylist channel="article" parent="0"}...{/cms:categorylist}` | 栏目字段 / 遍历栏目（`channel=article|product`） |
| 文章 | `{cms:articlelist category="2" includeChildren="true" page="true" limit="6" order="published_at desc"}...{/cms:articlelist}` | 支持 `category`（ID 或 slug）、`recommend="1"`、`top="1"`、`keyword`、`excludeId` |
| 文章 | `{cms:article field="title"/}` | 单篇文章字段；详情页可省略 `id` |
| 产品 | `{cms:productlist category="4" includeChildren="true" page="true" limit="6"}...{/cms:productlist}` | 同 `articlelist` |
| 产品 | `{cms:product field="params_html"/}` | 单产品字段；`params_html` 直接输出参数表格，`gallery_html` 输出图集 |
| 运营 | `{cms:banner group="home" limit="5"}...{/cms:banner}`、`{cms:link limit="20"}...{/cms:link}` | 广告位 / 友链循环 |

字段清单以后端 `GET /api/templates/tags` 返回为准，后台模板管理页底部「标签速查」也直接读取该接口。

### 3. 前台路由与模板对应

| 路由 | 模板 code |
| --- | --- |
| `/` | `index` |
| `/list/{栏目ID或slug}`（`?page=2`） | 文章频道 `list_article` / 产品频道 `list_product` |
| `/article/{id}` | `detail_article` |
| `/product/{id}` | `detail_product` |
| `/page/{code}` | `single`（若存在 `single_{code}` 如 `single_contact` 则优先） |
| `/search?keyword=` | `search` |

公共片段 `part_header` / `part_footer` 由各模板 `{cms:include .../}` 引入。修改模板即改前台样式，无需重启。要让某个单页面用独立版式，只需在模板管理里新建 code 为 `single_` + 单页面代码（如 `single_contact`）的模板，无需改代码。

### 4. 面包屑与导航/侧栏高亮

- **面包屑标签**：`{cms:crumb/}` 输出 `首页 » 栏目 » 子栏目 » 当前位置` 的完整链路（栏目页到当前栏目、详情页带标题、单页面带页面标题、搜索页带关键词）。
  可带属性：`sep=">"` 换分隔符（默认 `»`）、`home="首页"` 换首页文案；别名 `{cms:breadcrumb/}`、`{cms:position/}`。
  演示模板在页面横幅（`.page-banner .crumb`）和内容区（`.crumb-bar`，位于主内容列顶部）各放了一处。
- **菜单自动高亮**：引擎在渲染完页面后，根据当前页面上下文给顶部导航 `ul.nav` 与左侧菜单 `.side-menu` 里的链接追加 `active` 类（`Templates/ActiveNavHighlighter.cs`），模板里不用写任何条件判断：
  - 顶部导航：当前栏目**及其上级栏目**高亮（如 `/list/company-news` → 新闻资讯 + 公司动态；子菜单命中时一级栏目自动带上 `active`）；
  - 左侧菜单：只高亮**当前**栏目或页面（列表页 `全部资讯`/`全部产品` 对应父栏目地址）；
  - 单页面：`/page/about`、`/page/culture`、`/page/download`、`/page/contact` 均按当前页面高亮对应菜单。
  - 样式约定：`part_header` 里已写好 `.nav>li>a.active`、`.nav .sub a.active`、`.side-menu a.active`，换模板时保留 `.nav` / `.side-menu` 容器和这些选择器即可。
## 六、测试

```bash
# 后端接口自动化（需后端已启动）
python scripts/api_test.py

# 后台 UI 冒烟（需 pnpm preview 在 9725 + playwright/msedge）
python scripts/ui_test.py        # 逐页访问 + 截图到 docs/screenshots/ + 统计 JS 错误

# 前台页面截图
python scripts/front_shot.py
```

当前状态（演示数据）：接口测试 **75/75 通过**（含修改密码全流程、媒体库上传/筛选/删除、模板预览 11 个 code，测试自身会还原站点名 / Banner / 留言等被改动数据）；后台 12 个页面 UI 冒烟 **JS 错误 0**（含媒体库上传→卡片→删除端到端、修改密码前端校验与原密码错误提示）；前台 13 条路由全部 200 且无残留模板标签。

## 七、部署建议

1. 后端：`dotnet build -c Release`，把 `bin/Release/net45/` 整体拷到服务器，用 **NSSM / Windows 服务** 托管 `Cms.Api.exe`（或计划任务），修改 `appsettings.json` 中的数据库连接与 `auth.secret`。
2. 前台与 `/api`、`/uploads` 同源最佳：IIS 建站点绑定域名，用 URL 重写 / ARR 反代到 `http://127.0.0.1:5080`，或直接让 Cms.Api 监听 80（需管理员权限注册 URL ACL）。
3. 后台：`pnpm build` 产物 `admin/dist` 作为静态站点部署（Nginx/IIS），`.env.prod` 的 `VITE_SERVICE_BASE_URL` 指向后端域名。
4. 生产环境请务必修改默认管理员密码（后台右上角头像 →「修改密码」，或 `POST /api/auth/changePassword`），并替换 `auth.secret`。

## 八、已知未做 / 后续可扩展

- 媒体库删除只删记录与磁盘文件，不会自动清理文章/产品里已引用的地址，删除前请确认未被引用。
- 管理员目前为单角色 `R_SUPER`，未做多角色/按钮级权限（后端已预留 `roles` / `buttons` 字段）。
- 令牌为无状态自包含令牌，修改密码后旧令牌在过期前（默认 120 分钟）仍可用，如需强制下线可缩短 `auth.tokenExpireMinutes` 或后续增加令牌版本号。
- 前台首页轮播为纯 CSS 淡入（`.hero-slide` 按 `nth-child` 定时切换，无 JS 依赖），幻灯片数量与顺序由 Banner 分组 `home` 的排序决定，超过 3 张时需同步调整 `part_header` 样式里的动画时长；页面 `<head>` 暂未输出 favicon link，未上传时会请求 `/favicon.ico` 得到 404，属正常现象。
