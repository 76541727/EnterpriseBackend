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
            ctx.Vars["crumb_html"] = CategoryChainHtml(s, category);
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
            ctx.Vars["crumb_html"] = CategoryChainHtml(s, cat, article.Title);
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
            ctx.Vars["crumb_html"] = CategoryChainHtml(s, cat, product.Name);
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
            ctx.Vars["crumb_html"] = BuildCrumb(items);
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
            ctx.Vars["crumb_html"] = BuildCrumb(items);
            return ctx;
        }

        public static string CategoryUrl(Category c)
        {
            return "/list/" + (string.IsNullOrEmpty(c.Slug) ? c.Id.ToString(CultureInfo.InvariantCulture) : c.Slug);
        }

        /// <summary>首页 » 新闻资讯 » 公司动态 (» 文章标题)</summary>
        private static string CategoryChainHtml(AppServices s, Category category, string tailTitle = null)
        {
            var items = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("首页", "/") };
            if (category != null)
            {
                // 从当前栏目向上回溯到根
                var chain = new List<Category>();
                var current = category;
                int guard = 0;
                while (current != null && guard++ < 20)
                {
                    chain.Insert(0, current);
                    if (current.ParentId == 0) break;
                    current = s.Categories.GetById(current.ParentId);
                }
                foreach (var c in chain)
                {
                    var isLast = c.Id == category.Id && string.IsNullOrEmpty(tailTitle);
                    items.Add(new KeyValuePair<string, string>(c.Name, isLast ? null : CategoryUrl(c)));
                }
            }
            if (!string.IsNullOrEmpty(tailTitle))
                items.Add(new KeyValuePair<string, string>(tailTitle, null));
            return BuildCrumb(items);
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
