using System.Collections.Generic;
using System.Linq;
using Cms.Api;
using Cms.Data;

namespace Cms.Templates
{
    /// <summary>后台模板预览：用真实数据（或指定样例 ID）渲染模板，返回完整 HTML</summary>
    public class TemplatePreviewService
    {
        private readonly AppServices _s;

        public TemplatePreviewService(AppServices services)
        {
            _s = services;
        }

        /// <summary>渲染预览 HTML；contentOverride 为空时使用数据库中已保存的模板内容</summary>
        public string Render(string code, string contentOverride = null, int? sampleId = null)
        {
            var ctx = BuildContext(code, sampleId);
            var content = contentOverride;
            if (content == null)
            {
                var tpl = _s.Templates.GetByCode(code);
                content = tpl == null ? "" : tpl.Content;
            }
            return ActiveNavHighlighter.Mark(_s.Engine.Render(content, ctx), ctx);
        }

        public RenderContext BuildContext(string code, int? sampleId)
        {
            var lowerCode = (code ?? "").ToLowerInvariant();
            // single_contact 这类按单页面 code 定制的模板
            if (lowerCode.StartsWith("single_") && lowerCode.Length > 7)
            {
                SinglePage customPage = sampleId.HasValue ? _s.SinglePages.GetById(sampleId.Value) : null;
                if (customPage == null) customPage = _s.SinglePages.GetByCode(lowerCode.Substring(7));
                if (customPage == null) customPage = _s.SinglePages.ListAll(1).FirstOrDefault();
                if (customPage == null) return SiteContextFactory.ForIndex(_s);
                return SiteContextFactory.ForSingle(_s, customPage, "/page/" + customPage.Code);
            }
            switch (lowerCode)
            {
                case "index":
                    return SiteContextFactory.ForIndex(_s);

                case "list_article":
                case "list_product":
                    {
                        var isProduct = code.EndsWith("product");
                        var channel = isProduct ? "product" : "article";
                        Category cat = sampleId.HasValue ? _s.Categories.GetById(sampleId.Value) : null;
                        if (cat == null)
                        {
                            var all = _s.Categories.ListAll(channel, 1);
                            cat = all.FirstOrDefault(c => c.ParentId == 0) ?? all.FirstOrDefault();
                        }
                        if (cat == null) return SiteContextFactory.ForIndex(_s);
                        var query = new Dictionary<string, string> { { "page", "1" } };
                        return SiteContextFactory.ForCategory(_s, cat, SiteContextFactory.CategoryUrl(cat), query);
                    }

                case "detail_article":
                    {
                        Article article = sampleId.HasValue ? _s.Articles.GetById(sampleId.Value) : null;
                        if (article == null)
                        {
                            var r = _s.Articles.Query(null, null, 1, null, null, null, "published_at desc", new PageQuery(1, 1));
                            article = r.Records.FirstOrDefault();
                        }
                        if (article == null) return SiteContextFactory.ForIndex(_s);
                        return SiteContextFactory.ForArticle(_s, article, "/article/" + article.Id);
                    }

                case "detail_product":
                    {
                        Product product = sampleId.HasValue ? _s.Products.GetById(sampleId.Value) : null;
                        if (product == null)
                        {
                            var r = _s.Products.Query(null, null, 1, null, null, "sort_order asc", new PageQuery(1, 1));
                            product = r.Records.FirstOrDefault();
                        }
                        if (product == null) return SiteContextFactory.ForIndex(_s);
                        return SiteContextFactory.ForProduct(_s, product, "/product/" + product.Id);
                    }

                case "single":
                    {
                        SinglePage page = sampleId.HasValue ? _s.SinglePages.GetById(sampleId.Value) : null;
                        if (page == null) page = _s.SinglePages.ListAll(1).FirstOrDefault();
                        if (page == null) return SiteContextFactory.ForIndex(_s);
                        return SiteContextFactory.ForSingle(_s, page, "/page/" + page.Code);
                    }

                case "search":
                    {
                        var keyword = "石墨";
                        var query = new Dictionary<string, string> { { "keyword", keyword }, { "page", "1" } };
                        return SiteContextFactory.ForSearch(_s, keyword, "/search", query);
                    }

                default:
                    // part_header / part_footer 等公共片段：按首页上下文渲染
                    return SiteContextFactory.ForIndex(_s);
            }
        }
    }
}
