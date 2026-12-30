-- =====================================================================
-- 企业网站 CMS 管理系统 · PostgreSQL 数据库结构
-- 兼容 PostgreSQL 12+（开发验证版本 14.2）
-- 约定：
--   status  1=启用/发布  0=禁用/草稿
--   is_top / is_recommend  1=是 0=否
--   时间字段统一使用 timestamptz
-- =====================================================================

-- ---------- 管理员 ----------
CREATE TABLE IF NOT EXISTS cms_admin (
    id            serial PRIMARY KEY,
    username      varchar(50)  NOT NULL UNIQUE,
    password_hash varchar(300) NOT NULL,
    nickname      varchar(50)  NOT NULL DEFAULT '',
    role          varchar(50)  NOT NULL DEFAULT 'admin',
    status        smallint     NOT NULL DEFAULT 1,
    last_login_at timestamptz,
    last_login_ip varchar(64)  NOT NULL DEFAULT '',
    created_at    timestamptz  NOT NULL DEFAULT now(),
    updated_at    timestamptz  NOT NULL DEFAULT now()
);
COMMENT ON TABLE cms_admin IS '后台管理员';

-- ---------- 站点设置（KV，按分组返回） ----------
CREATE TABLE IF NOT EXISTS cms_site_setting (
    setting_key   varchar(64) PRIMARY KEY,
    setting_value text        NOT NULL DEFAULT '',
    setting_group varchar(32) NOT NULL DEFAULT 'basic',
    remark        varchar(200) NOT NULL DEFAULT '',
    updated_at    timestamptz NOT NULL DEFAULT now()
);
COMMENT ON TABLE cms_site_setting IS '网站设置 KV 表';
COMMENT ON COLUMN cms_site_setting.setting_group IS 'basic 基本设置 / seo 优化 / code 统计与备案 / contact 联系方式';

-- ---------- 单页面（公司介绍、联系我们等） ----------
CREATE TABLE IF NOT EXISTS cms_single_page (
    id              serial PRIMARY KEY,
    code            varchar(64)  NOT NULL UNIQUE,
    title           varchar(200) NOT NULL,
    content         text         NOT NULL DEFAULT '',
    seo_title       varchar(200) NOT NULL DEFAULT '',
    seo_keywords    varchar(300) NOT NULL DEFAULT '',
    seo_description varchar(500) NOT NULL DEFAULT '',
    status          smallint     NOT NULL DEFAULT 1,
    sort_order      int          NOT NULL DEFAULT 0,
    created_at      timestamptz  NOT NULL DEFAULT now(),
    updated_at      timestamptz  NOT NULL DEFAULT now()
);
COMMENT ON TABLE cms_single_page IS '单页面内容，code 作为前台访问标识（/page/{code}）';

-- ---------- 栏目（多层级，文章 / 产品两个频道共用） ----------
CREATE TABLE IF NOT EXISTS cms_category (
    id              serial PRIMARY KEY,
    parent_id       int          NOT NULL DEFAULT 0,
    channel         varchar(16)  NOT NULL DEFAULT 'article',
    name            varchar(100) NOT NULL,
    slug            varchar(100) NOT NULL DEFAULT '',
    summary         varchar(500) NOT NULL DEFAULT '',
    cover           varchar(500) NOT NULL DEFAULT '',
    seo_title       varchar(200) NOT NULL DEFAULT '',
    seo_keywords    varchar(300) NOT NULL DEFAULT '',
    seo_description varchar(500) NOT NULL DEFAULT '',
    sort_order      int          NOT NULL DEFAULT 0,
    status          smallint     NOT NULL DEFAULT 1,
    created_at      timestamptz  NOT NULL DEFAULT now(),
    updated_at      timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_category_parent ON cms_category(parent_id);
CREATE UNIQUE INDEX IF NOT EXISTS ux_category_channel_slug ON cms_category(channel, slug) WHERE slug <> '';
COMMENT ON COLUMN cms_category.channel IS 'article 文章/新闻频道，product 产品频道';
COMMENT ON COLUMN cms_category.parent_id IS '0 表示顶级栏目';

-- ---------- 文章 / 新闻资讯 ----------
CREATE TABLE IF NOT EXISTS cms_article (
    id              serial PRIMARY KEY,
    category_id     int          NOT NULL,
    title           varchar(200) NOT NULL,
    subtitle        varchar(200) NOT NULL DEFAULT '',
    summary         varchar(1000) NOT NULL DEFAULT '',
    cover           varchar(500) NOT NULL DEFAULT '',
    author          varchar(64)  NOT NULL DEFAULT '',
    source          varchar(100) NOT NULL DEFAULT '',
    tags            varchar(300) NOT NULL DEFAULT '',
    content         text         NOT NULL DEFAULT '',
    seo_title       varchar(200) NOT NULL DEFAULT '',
    seo_keywords    varchar(300) NOT NULL DEFAULT '',
    seo_description varchar(500) NOT NULL DEFAULT '',
    is_top          smallint     NOT NULL DEFAULT 0,
    is_recommend    smallint     NOT NULL DEFAULT 0,
    status          smallint     NOT NULL DEFAULT 1,
    view_count      int          NOT NULL DEFAULT 0,
    sort_order      int          NOT NULL DEFAULT 0,
    published_at    timestamptz  NOT NULL DEFAULT now(),
    created_at      timestamptz  NOT NULL DEFAULT now(),
    updated_at      timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_article_category ON cms_article(category_id, status);
CREATE INDEX IF NOT EXISTS idx_article_published ON cms_article(published_at DESC);
COMMENT ON COLUMN cms_article.status IS '1 已发布 0 草稿';

-- ---------- 产品 ----------
CREATE TABLE IF NOT EXISTS cms_product (
    id              serial PRIMARY KEY,
    category_id     int          NOT NULL,
    name            varchar(200) NOT NULL,
    model           varchar(100) NOT NULL DEFAULT '',
    price           varchar(100) NOT NULL DEFAULT '',
    summary         varchar(1000) NOT NULL DEFAULT '',
    cover           varchar(500) NOT NULL DEFAULT '',
    images          jsonb        NOT NULL DEFAULT '[]'::jsonb,
    params          jsonb        NOT NULL DEFAULT '[]'::jsonb,
    content         text         NOT NULL DEFAULT '',
    seo_title       varchar(200) NOT NULL DEFAULT '',
    seo_keywords    varchar(300) NOT NULL DEFAULT '',
    seo_description varchar(500) NOT NULL DEFAULT '',
    is_recommend    smallint     NOT NULL DEFAULT 0,
    status          smallint     NOT NULL DEFAULT 1,
    view_count      int          NOT NULL DEFAULT 0,
    sort_order      int          NOT NULL DEFAULT 0,
    created_at      timestamptz  NOT NULL DEFAULT now(),
    updated_at      timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_product_category ON cms_product(category_id, status);
COMMENT ON COLUMN cms_product.images IS '产品图集 JSON 数组，如 ["/uploads/a.jpg"]';
COMMENT ON COLUMN cms_product.params IS '产品参数 JSON 数组，如 [{"name":"材质","value":"304 不锈钢"}]';

-- ---------- Banner 广告图 ----------
CREATE TABLE IF NOT EXISTS cms_banner (
    id         serial PRIMARY KEY,
    group_code varchar(50)  NOT NULL DEFAULT 'home',
    title      varchar(200) NOT NULL DEFAULT '',
    subtitle   varchar(300) NOT NULL DEFAULT '',
    image      varchar(500) NOT NULL,
    link_url   varchar(500) NOT NULL DEFAULT '',
    target     varchar(10)  NOT NULL DEFAULT '_self',
    sort_order int          NOT NULL DEFAULT 0,
    status     smallint     NOT NULL DEFAULT 1,
    start_at   timestamptz,
    end_at     timestamptz,
    created_at timestamptz  NOT NULL DEFAULT now(),
    updated_at timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_banner_group ON cms_banner(group_code, status, sort_order);
COMMENT ON COLUMN cms_banner.group_code IS '广告位标识，前台用 {cms:banner group="home"} 调用';

-- ---------- 友情链接 ----------
CREATE TABLE IF NOT EXISTS cms_link (
    id          serial PRIMARY KEY,
    name        varchar(100) NOT NULL,
    url         varchar(500) NOT NULL,
    logo        varchar(500) NOT NULL DEFAULT '',
    description varchar(300) NOT NULL DEFAULT '',
    sort_order  int          NOT NULL DEFAULT 0,
    status      smallint     NOT NULL DEFAULT 1,
    created_at  timestamptz  NOT NULL DEFAULT now(),
    updated_at  timestamptz  NOT NULL DEFAULT now()
);

-- ---------- 留言板 ----------
CREATE TABLE IF NOT EXISTS cms_message (
    id         serial PRIMARY KEY,
    name       varchar(50)  NOT NULL,
    phone      varchar(30)  NOT NULL DEFAULT '',
    email      varchar(100) NOT NULL DEFAULT '',
    company    varchar(100) NOT NULL DEFAULT '',
    subject    varchar(200) NOT NULL DEFAULT '',
    content    text         NOT NULL,
    ip         varchar(64)  NOT NULL DEFAULT '',
    user_agent varchar(500) NOT NULL DEFAULT '',
    status     smallint     NOT NULL DEFAULT 0,
    reply      text         NOT NULL DEFAULT '',
    replied_at timestamptz,
    created_at timestamptz  NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_message_created ON cms_message(created_at DESC);
COMMENT ON COLUMN cms_message.status IS '0 未读 1 已读';

-- ---------- 模板（含可复用的片段模板 part_xxx） ----------
CREATE TABLE IF NOT EXISTS cms_template (
    id          serial PRIMARY KEY,
    code        varchar(50)  NOT NULL UNIQUE,
    name        varchar(100) NOT NULL,
    file_name   varchar(100) NOT NULL DEFAULT '',
    description varchar(300) NOT NULL DEFAULT '',
    content     text         NOT NULL DEFAULT '',
    status      smallint     NOT NULL DEFAULT 1,
    created_at  timestamptz  NOT NULL DEFAULT now(),
    updated_at  timestamptz  NOT NULL DEFAULT now()
);
COMMENT ON COLUMN cms_template.code IS '模板标识：index / list_article / detail_article / list_product / detail_product / single / search / part_xxx';

-- ---------- 上传文件记录 ----------
CREATE TABLE IF NOT EXISTS cms_upload (
    id            serial PRIMARY KEY,
    file_name     varchar(200) NOT NULL,
    original_name varchar(300) NOT NULL DEFAULT '',
    ext           varchar(20)  NOT NULL DEFAULT '',
    mime          varchar(100) NOT NULL DEFAULT '',
    size_bytes    bigint       NOT NULL DEFAULT 0,
    url           varchar(500) NOT NULL,
    created_at    timestamptz  NOT NULL DEFAULT now()
);
