using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using Cms.Api;
using Cms.Data;

namespace Cms.Templates
{
    /// <summary>
    /// 为不同页面类型组装 RenderContext（站点设置、SEO 元信息、面包屑、上下文对象）。
    /// 前台中间件与后台模板预览共用，保证「预览效果 = 线上效果」。
    /// </summary>
    public static class SiteContextFactory
    {
        public static RenderContext CreateBase(AppServices s, string path)
        {
            var ctx = new RenderContext { Path = string.IsNullOrEmpty(path) ? "/" : path };
            foreach (var kv in s.Settings.GetDict())
                ctx.Settings[kv.Key] = kv.Value;
            return ctx;
        }

        public static RenderContext ForIndex(AppServices s)
        {
            var ctx = CreateBase(s, "/");
            var siteName = ctx.GetSetting("site_name");
            ctx.Vars["meta_title"] = FirstNonEmpty(ctx.GetSetting("seo_title"), siteName);
            ctx.Vars["meta_keywords"] = ctx.GetSetting("seo_keywords");
            ctx.Vars["meta_description"] = ctx.GetSetting("seo_description");
            SetActive(ctx, new[] { "/" }, new[] { "/" });
            return ctx;
        }

        public static RenderContext ForCategory(AppServices s, Category category, string path, IDictionary<string, string> query)
        {
            var ctx = CreateBase(s, path);
            if (query != null)
            {
                foreach (var kv in query)
                {
                    if (string.Equals(kv.Key, "page", StringComparison.OrdinalIgnoreCase)) continue;
                    ctx.Query[kv.Key] = kv.Value ?? "";
                }
            }
            string keyword;
            if (ctx.Query.TryGetValue("keyword", out keyword)) ctx.Keyword = keyword;

            ctx.Current = category;
            ctx.Vars["category"] = category;
            ctx.Vars["category_id"] = category.Id.ToString(CultureInfo.InvariantCulture);
            ctx.Vars["category_name"] = category.Name;
            ctx.Vars["meta_title"] = FirstNonEmpty(category.SeoTitle, category.Name + " - " + ctx.GetSetting("site_name"));
            ctx.Vars["meta_keywords"] = FirstNonEmpty(category.SeoKeywords, ctx.GetSetting("seo_keywords"));
            ctx.Vars["meta_description"] = FirstNonEmpty(category.SeoDescription, category.Summary, ctx.GetSetting("seo_description"));
            var chain = CategoryChain(s, category);
            SetCrumb(ctx, ChainCrumbItems(chain, null));
            // 侧栏只高亮当前栏目；顶部导航连同上级栏目一起高亮
            SetActive(ctx, new[] { CategoryUrl(category) }, chain.Select(CategoryUrl));
            return ctx;
        }

        public static RenderContext ForArticle(AppServices s, Article article, string path)
        {
            var ctx = CreateBase(s, path);
            ctx.Current = article;
            ctx.Vars["article"] = article;
            ctx.Vars["category_id"] = article.CategoryId.ToString(CultureInfo.InvariantCulture);
            ctx.Vars["category_name"] = article.CategoryName ?? "";
            ctx.Vars["meta_title"] = FirstNonEmpty(article.SeoTitle, article.Title + " - " + ctx.GetSetting("site_name"));
            ctx.Vars["meta_keywords"] = FirstNonEmpty(article.SeoKeywords, article.Tags, ctx.GetSetting("seo_keywords"));
            ctx.Vars["meta_description"] = FirstNonEmpty(article.SeoDescription, article.Summary, ctx.GetSetting("seo_description"));
            var cat = s.Categories.GetById(article.CategoryId);
            var chain = CategoryChain(s, cat);
            SetCrumb(ctx, ChainCrumbItems(chain, article.Title));
            var navActive = chain.Select(CategoryUrl).ToList();
            navActive.Add("/article/" + article.Id);
            SetActive(ctx, cat != null ? new[] { CategoryUrl(cat) } : null, navActive);
            return ctx;
        }

        public static RenderContext ForProduct(AppServices s, Product product, string path)
        {
            var ctx = CreateBase(s, path);
            ctx.Current = product;
            ctx.Vars["product"] = product;
            ctx.Vars["category_id"] = product.CategoryId.ToString(CultureInfo.InvariantCulture);
            ctx.Vars["category_name"] = product.CategoryName ?? "";
            ctx.Vars["meta_title"] = FirstNonEmpty(product.SeoTitle, product.Name + " - " + ctx.GetSetting("site_name"));
            ctx.Vars["meta_keywords"] = FirstNonEmpty(product.SeoKeywords, ctx.GetSetting("seo_keywords"));
            ctx.Vars["meta_description"] = FirstNonEmpty(product.SeoDescription, product.Summary, ctx.GetSetting("seo_description"));
            var cat = s.Categories.GetById(product.CategoryId);
            var chain = CategoryChain(s, cat);
            SetCrumb(ctx, ChainCrumbItems(chain, product.Name));
            var navActive = chain.Select(CategoryUrl).ToList();
            navActive.Add("/product/" + product.Id);
            SetActive(ctx, cat != null ? new[] { CategoryUrl(cat) } : null, navActive);
            return ctx;
        }

        public static RenderContext ForSingle(AppServices s, SinglePage page, string path)
        {
            var ctx = CreateBase(s, path);
            ctx.Current = page;
            ctx.Vars["page"] = page;
            ctx.Vars["meta_title"] = FirstNonEmpty(page.SeoTitle, page.Title + " - " + ctx.GetSetting("site_name"));
            ctx.Vars["meta_keywords"] = FirstNonEmpty(page.SeoKeywords, ctx.GetSetting("seo_keywords"));
            ctx.Vars["meta_description"] = FirstNonEmpty(page.SeoDescription, ctx.GetSetting("seo_description"));
            var items = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("首页", "/"),
                new KeyValuePair<string, string>(page.Title, null)
            };
            SetCrumb(ctx, items);
            // 单页面高亮：当前页面（导航一级栏目由 ActiveNavHighlighter 根据子菜单命中自动带出）
            SetActive(ctx, new[] { "/page/" + page.Code }, new[] { "/page/" + page.Code });
            return ctx;
        }

        public static RenderContext ForSearch(AppServices s, string keyword, string path, IDictionary<string, string> query)
        {
            var ctx = CreateBase(s, path);
            ctx.Keyword = keyword ?? "";
            if (query != null)
            {
                foreach (var kv in query)
                {
                    if (string.Equals(kv.Key, "page", StringComparison.OrdinalIgnoreCase)) continue;
                    ctx.Query[kv.Key] = kv.Value ?? "";
                }
            }
            ctx.Query["keyword"] = keyword ?? "";
            ctx.Vars["meta_title"] = "搜索：" + (keyword ?? "") + " - " + ctx.GetSetting("site_name");
            ctx.Vars["meta_keywords"] = keyword ?? "";
            ctx.Vars["meta_description"] = "";
            var items = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("首页", "/"),
                new KeyValuePair<string, string>("搜索：" + (keyword ?? ""), null)
            };
            SetCrumb(ctx, items);
            SetActive(ctx, new[] { "/search" }, new[] { "/search" });
            return ctx;
        }

        public static string CategoryUrl(Category c)
        {
            return "/list/" + (string.IsNullOrEmpty(c.Slug) ? c.Id.ToString(CultureInfo.InvariantCulture) : c.Slug);
        }

        /// <summary>栏目从根到自身的链路（用于面包屑与菜单高亮）</summary>
        private static List<Category> CategoryChain(AppServices s, Category category)
        {
            var chain = new List<Category>();
            if (category == null) return chain;
            var current = category;
            int guard = 0;
            while (current != null && guard++ < 20)
            {
                chain.Insert(0, current);
                if (current.ParentId == 0) break;
                current = s.Categories.GetById(current.ParentId);
            }
            return chain;
        }

        /// <summary>首页 » 新闻资讯 » 公司动态 (» 文章标题)</summary>
        private static List<KeyValuePair<string, string>> ChainCrumbItems(List<Category> chain, string tailTitle)
        {
            var items = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("首页", "/") };
            for (int i = 0; i < chain.Count; i++)
            {
                var c = chain[i];
                var isLast = i == chain.Count - 1 && string.IsNullOrEmpty(tailTitle);
                items.Add(new KeyValuePair<string, string>(c.Name, isLast ? null : CategoryUrl(c)));
            }
            if (!string.IsNullOrEmpty(tailTitle))
                items.Add(new KeyValuePair<string, string>(tailTitle, null));
            return items;
        }

        /// <summary>存入面包屑条目与默认 HTML（模板中 {cms:crumb/} / {cms:breadcrumb/} 可再用 sep、home 属性定制）</summary>
        private static void SetCrumb(RenderContext ctx, List<KeyValuePair<string, string>> items)
        {
            ctx.Vars["crumb_items"] = items;
            ctx.Vars["crumb_html"] = BuildCrumb(items);
        }

        /// <summary>
        /// 渲染后由 ActiveNavHighlighter 加 active 类的地址集合：
        /// exactPaths 用于左侧菜单（只高亮当前栏目/页面），navPaths 用于顶部导航（含所属上级栏目）。
        /// </summary>
        private static void SetActive(RenderContext ctx, IEnumerable<string> exactPaths, IEnumerable<string> navPaths)
        {
            ctx.Vars["active_paths"] = CleanPaths(exactPaths);
            ctx.Vars["active_nav"] = CleanPaths(navPaths ?? exactPaths);
        }

        private static List<string> CleanPaths(IEnumerable<string> paths)
        {
            var list = new List<string>();
            if (paths != null)
                foreach (var p in paths)
                    if (!string.IsNullOrWhiteSpace(p)) list.Add(p);
            return list;
        }

        public static string BuildCrumb(List<KeyValuePair<string, string>> items)
        {
            var html = string.Join("<span class=\"sep\">»</span>",
                items.Select(x => string.IsNullOrEmpty(x.Value)
                    ? "<span>" + WebUtility.HtmlEncode(x.Key) + "</span>"
                    : "<a href=\"" + WebUtility.HtmlEncode(x.Value) + "\">" + WebUtility.HtmlEncode(x.Key) + "</a>"));
            return html;
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (var v in values)
                if (!string.IsNullOrWhiteSpace(v)) return v;
            return "";
        }
    }
}
