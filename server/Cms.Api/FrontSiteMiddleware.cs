using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Cms.Templates;
using Cms.Data;
using Microsoft.Owin;

namespace Cms.Api
{
    /// <summary>
    /// 前台站点中间件：把 /、/list/xxx、/article/1、/product/1、/page/about、/search 渲染成 HTML。
    /// 模板内容来自 cms_template 表，模板里使用 {cms:xxx} 标签调用数据。
    /// </summary>
    public class FrontSiteMiddleware : OwinMiddleware
    {
        private readonly AppServices _s;

        public FrontSiteMiddleware(OwinMiddleware next, AppServices services) : base(next)
        {
            _s = services;
        }

        public override async Task Invoke(IOwinContext context)
        {
            var path = context.Request.Path.Value ?? "/";
            if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/uploads", StringComparison.OrdinalIgnoreCase))
            {
                await Next.Invoke(context);
                return;
            }
            if (!string.Equals(context.Request.Method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                await Next.Invoke(context);
                return;
            }

            try
            {
                await HandleAsync(context, path);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[FRONT ERROR] " + path + " -> " + ex);
                await WriteHtmlAsync(context, 500, ErrorPage("页面渲染出错", "模板或数据异常，请稍后再试。"));
            }
        }

        private async Task HandleAsync(IOwinContext context, string rawPath)
        {
            var path = rawPath.TrimEnd('/');
            if (path.Length == 0) path = "/";

            var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in context.Request.Query)
                query[kv.Key] = kv.Value.FirstOrDefault() ?? "";

            var sw = Stopwatch.StartNew();

            if (path == "/")
            {
                var ctx = SiteContextFactory.ForIndex(_s);
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate("index", ctx));
                return;
            }

            if (path.Equals("/search", StringComparison.OrdinalIgnoreCase))
            {
                string keyword;
                query.TryGetValue("keyword", out keyword);
                var ctx = SiteContextFactory.ForSearch(_s, keyword ?? "", "/search", query);
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate("search", ctx));
                return;
            }

            if (path.StartsWith("/list/", StringComparison.OrdinalIgnoreCase))
            {
                var key = Uri.UnescapeDataString(path.Substring(6));
                Category category = null;
                int id;
                if (int.TryParse(key, out id))
                    category = _s.Categories.GetById(id);
                else
                    category = _s.Categories.GetBySlug("article", key) ?? _s.Categories.GetBySlug("product", key);

                if (category == null || category.Status != 1)
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("栏目不存在", "您访问的栏目不存在或已下线。"));
                    return;
                }
                var ctx = SiteContextFactory.ForCategory(_s, category, path, query);
                var templateCode = category.Channel == "product" ? "list_product" : "list_article";
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate(templateCode, ctx));
                return;
            }

            if (path.StartsWith("/article/", StringComparison.OrdinalIgnoreCase))
            {
                int id;
                if (!int.TryParse(path.Substring(9), out id))
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("文章不存在", "链接地址有误。"));
                    return;
                }
                var article = _s.Articles.GetById(id);
                if (article == null || article.Status != 1)
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("文章不存在", "该文章不存在或已取消发布。"));
                    return;
                }
                _s.Articles.IncrementView(id);
                article.ViewCount = article.ViewCount + 1;
                var ctx = SiteContextFactory.ForArticle(_s, article, path);
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate("detail_article", ctx));
                return;
            }

            if (path.StartsWith("/product/", StringComparison.OrdinalIgnoreCase))
            {
                int id;
                if (!int.TryParse(path.Substring(9), out id))
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("产品不存在", "链接地址有误。"));
                    return;
                }
                var product = _s.Products.GetById(id);
                if (product == null || product.Status != 1)
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("产品不存在", "该产品不存在或已下架。"));
                    return;
                }
                _s.Products.IncrementView(id);
                product.ViewCount = product.ViewCount + 1;
                var ctx = SiteContextFactory.ForProduct(_s, product, path);
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate("detail_product", ctx));
                return;
            }

            if (path.StartsWith("/page/", StringComparison.OrdinalIgnoreCase))
            {
                var code = Uri.UnescapeDataString(path.Substring(6));
                var page = _s.SinglePages.GetByCode(code);
                if (page == null || page.Status != 1)
                {
                    await WriteHtmlAsync(context, 404, ErrorPage("页面不存在", "该页面不存在或已下线。"));
                    return;
                }
                var ctx = SiteContextFactory.ForSingle(_s, page, path);
                // 支持按单页面 code 定制模板：存在 single_<code> 时优先使用（如 single_contact 带留言表单）
                var templateCode = "single";
                var custom = "single_" + page.Code;
                if (!string.IsNullOrEmpty(page.Code) && _s.Templates.GetByCode(custom) != null)
                    templateCode = custom;
                await WriteHtmlAsync(context, 200, _s.Engine.RenderTemplate(templateCode, ctx));
                return;
            }

            await WriteHtmlAsync(context, 404, ErrorPage("页面不存在", "您访问的页面不存在。"));
        }

        private static async Task WriteHtmlAsync(IOwinContext context, int statusCode, string html)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers["Cache-Control"] = "no-cache";
            await context.Response.WriteAsync(html ?? "");
        }

        private static string ErrorPage(string title, string message)
        {
            return "<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>" +
                   WebUtility.HtmlEncode(title) + "</title><style>body{margin:0;font:15px/1.7 -apple-system,'PingFang SC','Microsoft YaHei',sans-serif;background:#f5f7fa;color:#1f2937;display:flex;align-items:center;justify-content:center;min-height:100vh}" +
                   ".box{background:#fff;border-radius:14px;padding:46px 56px;text-align:center;box-shadow:0 10px 30px rgba(15,76,129,.08)}h1{margin:0 0 10px;font-size:26px;color:#0f4c81}p{margin:0 0 22px;color:#6b7280}a{color:#1e6fb8}</style></head><body><div class=\"box\"><h1>" +
                   WebUtility.HtmlEncode(title) + "</h1><p>" + WebUtility.HtmlEncode(message) + "</p><a href=\"/\">返回首页</a></div></body></html>";
        }
    }
}
