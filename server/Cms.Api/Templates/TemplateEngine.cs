using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Cms.Api;
using Cms.Data;

namespace Cms.Templates
{
    /// <summary>分页信息（由列表标签 page="true" 产生，供 {cms:pagelist/} 使用）</summary>
    public class PagerInfo
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
        public int TotalPages { get; set; }
        public Func<int, string> UrlBuilder { get; set; }
    }

    /// <summary>一次模板渲染的上下文：请求参数、站点设置、上下文变量、循环作用域</summary>
    public class RenderContext
    {
        public Dictionary<string, string> Query { get; set; }
        public string Path { get; set; }
        public string Keyword { get; set; }
        public Dictionary<string, string> Settings { get; set; }
        /// <summary>上下文变量：category_id / category_name / page / article / product / meta_title / meta_keywords / meta_description / crumb_items / crumb_html / active_paths</summary>
        public Dictionary<string, object> Vars { get; set; }
        /// <summary>列表循环的当前项作用域栈（{field:xxx} 优先取栈顶）</summary>
        public Stack<object> Scopes { get; set; }
        /// <summary>当前页面主对象（详情页的文章/产品、单页面、列表页的栏目），{field:xxx} 在无循环作用域时取它</summary>
        public object Current { get; set; }
        public PagerInfo Pager { get; set; }
        public Dictionary<string, string> TemplateCache { get; set; }
        public int IncludeDepth { get; set; }

        public RenderContext()
        {
            Query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Vars = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            Scopes = new Stack<object>();
            TemplateCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Path = "/";
            Keyword = "";
        }

        public string GetSetting(string key, string defaultValue = "")
        {
            string value;
            return Settings.TryGetValue(key, out value) && value != null ? value : defaultValue;
        }
    }

    /// <summary>
    /// CMS 模板引擎：解析并渲染 {cms:xxx} / {field:xxx} 标签。
    /// 设计要点：
    ///   1. 属性值支持内嵌标签（如 category="{cms:article field='category_id'}"），渲染时先解析属性；
    ///   2. 列表类成对标签会把每次循环的项压入作用域栈，块内的 {field:xxx} 取当前项字段；
    ///   3. 字段输出默认 HTML 编码，content / params_html / gallery_html 或 raw="true" 原样输出；
    ///   4. 统一的 len（截断）、format（日期格式）、default（默认值）修饰符。
    /// </summary>
    public class TemplateEngine
    {
        private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> PropCache =
            new ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>>();

        private static readonly HashSet<string> RawFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "content", "body", "params_html", "gallery_html", "html"
        };

        private static readonly Regex TagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);

        private readonly AppServices _s;

        public TemplateEngine(AppServices services)
        {
            _s = services;
        }

        // ------------------------------------------------------------------ 公共入口

        public string RenderTemplate(string code, RenderContext ctx)
        {
            var tpl = _s.Templates.GetByCode(code);
            if (tpl == null)
                return "<h1>模板不存在：" + WebUtility.HtmlEncode(code) + "</h1>";
            var html = Render(tpl.Content, ctx);
            return ActiveNavHighlighter.Mark(html, ctx);
        }

        public string Render(string template, RenderContext ctx)
        {
            if (string.IsNullOrEmpty(template)) return "";
            var nodes = TemplateParser.Parse(template);
            var sb = new StringBuilder(template.Length + 256);
            RenderNodes(nodes, ctx, sb);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ 节点渲染

        private void RenderNodes(List<TemplateNode> nodes, RenderContext ctx, StringBuilder sb)
        {
            foreach (var node in nodes)
            {
                switch (node.Kind)
                {
                    case TemplateNodeKind.Text:
                        sb.Append(node.Text);
                        break;
                    case TemplateNodeKind.Field:
                        sb.Append(RenderField(node, ctx));
                        break;
                    case TemplateNodeKind.Tag:
                        sb.Append(RenderSelfTag(node, ctx));
                        break;
                    case TemplateNodeKind.Block:
                        sb.Append(RenderBlock(node, ctx));
                        break;
                }
            }
        }

        private string RenderField(TemplateNode node, RenderContext ctx)
        {
            var target = ctx.Scopes.Count > 0 ? ctx.Scopes.Peek() : ctx.Current;
            if (target == null) return Attr(node, ctx, "default") ?? "";
            var value = ResolveMember(target, node.Name);
            return FormatValue(value, node, ctx, node.Name);
        }

        // ------------------------------------------------------------------ 自闭合标签

        private string RenderSelfTag(TemplateNode node, RenderContext ctx)
        {
            switch (node.Name.ToLowerInvariant())
            {
                case "site":
                case "setting":
                    {
                        var key = Attr(node, ctx, "name") ?? Attr(node, ctx, "key");
                        if (string.IsNullOrEmpty(key)) return "";
                        // 原样输出：统计代码、备案号等需要保留 HTML
                        return ctx.GetSetting(key.Trim(), Attr(node, ctx, "default") ?? "");
                    }

                case "logo":
                    {
                        // 输出 Logo 图片标签；未配置 site_logo 时输出空串
                        var logo = ctx.GetSetting("site_logo");
                        if (string.IsNullOrWhiteSpace(logo)) return "";
                        var cls = Attr(node, ctx, "class") ?? "logo-img";
                        return "<img class=\"" + WebUtility.HtmlEncode(cls) + "\" src=\"" + WebUtility.HtmlEncode(logo) +
                               "\" alt=\"" + WebUtility.HtmlEncode(ctx.GetSetting("site_name")) + "\">";
                    }

                case "query":
                    {
                        var name = Attr(node, ctx, "name");
                        if (string.IsNullOrEmpty(name)) return "";
                        string value;
                        ctx.Query.TryGetValue(name.Trim(), out value);
                        if (string.IsNullOrEmpty(value)) value = Attr(node, ctx, "default") ?? "";
                        return WebUtility.HtmlEncode(value);
                    }

                case "context":
                    {
                        var field = Attr(node, ctx, "field");
                        if (string.IsNullOrEmpty(field)) return "";
                        object value;
                        if (ctx.Vars.TryGetValue(field, out value) && value != null)
                            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                        return Attr(node, ctx, "default") ?? "";
                    }

                case "page_title":
                    return WebUtility.HtmlEncode(VarStr(ctx, "meta_title"));
                case "page_keywords":
                    return WebUtility.HtmlEncode(VarStr(ctx, "meta_keywords"));
                case "page_description":
                    return WebUtility.HtmlEncode(VarStr(ctx, "meta_description"));
                case "crumb":
                case "breadcrumb":
                case "position":
                    return BuildCrumbTag(node, ctx);
                case "pagelist":
                    return BuildPagerHtml(ctx.Pager);
                case "messageform":
                    return MessageFormHtml;
                case "include":
                    return RenderInclude(node, ctx);

                case "page":
                    {
                        object page;
                        var code = Attr(node, ctx, "code");
                        if (!string.IsNullOrEmpty(code))
                            page = _s.SinglePages.GetByCode(code.Trim());
                        else
                            ctx.Vars.TryGetValue("page", out page);
                        if (page == null) return Attr(node, ctx, "default") ?? "";
                        var field = Attr(node, ctx, "field") ?? "content";
                        return FormatValue(ResolveMember(page, field), node, ctx, field);
                    }

                case "article":
                    {
                        object article;
                        var rawId = Attr(node, ctx, "id");
                        int id;
                        if (!string.IsNullOrEmpty(rawId) && int.TryParse(rawId.Trim(), out id))
                            article = _s.Articles.GetById(id);
                        else if (!ctx.Vars.TryGetValue("article", out article))
                            article = null;
                        if (article == null) return Attr(node, ctx, "default") ?? "";
                        var field = Attr(node, ctx, "field") ?? "content";
                        return FormatValue(ResolveMember(article, field), node, ctx, field);
                    }

                case "product":
                    {
                        object product;
                        var rawId = Attr(node, ctx, "id");
                        int id;
                        if (!string.IsNullOrEmpty(rawId) && int.TryParse(rawId.Trim(), out id))
                            product = _s.Products.GetById(id);
                        else if (!ctx.Vars.TryGetValue("product", out product))
                            product = null;
                        if (product == null) return Attr(node, ctx, "default") ?? "";
                        var field = Attr(node, ctx, "field") ?? "content";
                        return FormatValue(ResolveMember(product, field), node, ctx, field);
                    }

                case "category":
                    {
                        var rawId = Attr(node, ctx, "id");
                        Category category = null;
                        if (!string.IsNullOrEmpty(rawId))
                        {
                            int id;
                            if (int.TryParse(rawId.Trim(), out id))
                                category = _s.Categories.GetById(id);
                            else
                                category = _s.Categories.GetBySlug("article", rawId.Trim()) ?? _s.Categories.GetBySlug("product", rawId.Trim());
                        }
                        else
                        {
                            object obj;
                            if (ctx.Vars.TryGetValue("category", out obj)) category = obj as Category;
                        }
                        if (category == null) return Attr(node, ctx, "default") ?? "";
                        var field = Attr(node, ctx, "field") ?? "name";
                        return FormatValue(ResolveMember(category, field), node, ctx, field);
                    }

                default:
                    // 未知标签输出空串，保证页面不报错
                    return "";
            }
        }

        // ------------------------------------------------------------------ 成对（块）标签

        private string RenderBlock(TemplateNode node, RenderContext ctx)
        {
            switch (node.Name.ToLowerInvariant())
            {
                case "articlelist":
                    return RenderArticleList(node, ctx);
                case "productlist":
                    return RenderProductList(node, ctx);
                case "categorylist":
                    return RenderCategoryList(node, ctx);
                case "singlelist":
                    return RenderSingleList(node, ctx);
                case "banner":
                    return RenderBanner(node, ctx);
                case "link":
                    return RenderLink(node, ctx);
                case "include":
                    return RenderInclude(node, ctx);
                default:
                    // 未知块标签：容错渲染内部内容
                    var sb = new StringBuilder();
                    RenderNodes(node.Children, ctx, sb);
                    return sb.ToString();
            }
        }

        private string RenderArticleList(TemplateNode node, RenderContext ctx)
        {
            List<int> categoryIds = null;
            var catRaw = Attr(node, ctx, "category");
            if (!string.IsNullOrEmpty(catRaw))
            {
                var cid = ResolveCategoryId(catRaw, "article");
                if (!cid.HasValue) return "";
                categoryIds = AttrBool(node, ctx, "includeChildren", false)
                    ? _s.Categories.GetSelfAndDescendantIds(cid.Value)
                    : new List<int> { cid.Value };
            }

            var keyword = Attr(node, ctx, "keyword");
            if (keyword == null) keyword = ctx.Keyword;

            int? recommend = null, isTop = null, excludeId = null;
            var recRaw = Attr(node, ctx, "recommend");
            if (!string.IsNullOrEmpty(recRaw)) recommend = recRaw == "1" ? 1 : 0;
            var topRaw = Attr(node, ctx, "top");
            if (!string.IsNullOrEmpty(topRaw)) isTop = topRaw == "1" ? 1 : 0;
            int tmp;
            var excludeRaw = Attr(node, ctx, "excludeId");
            if (!string.IsNullOrEmpty(excludeRaw) && int.TryParse(excludeRaw, out tmp)) excludeId = tmp;

            var paged = AttrBool(node, ctx, "page", false);
            var limit = ParseInt(Attr(node, ctx, "limit"), 10);
            if (limit <= 0) limit = 10;
            if (!paged && limit > 200) limit = 200;
            var page = paged ? ParseInt(GetQuery(ctx, "page"), 1) : 1;
            if (page < 1) page = 1;

            var result = _s.Articles.Query(categoryIds, keyword, 1, recommend, isTop, excludeId, Attr(node, ctx, "order"), new PageQuery(page, limit));
            if (paged) SetPager(ctx, page, limit, result.Total);
            return RenderLoop(result.Records, node.Children, ctx);
        }

        private string RenderProductList(TemplateNode node, RenderContext ctx)
        {
            List<int> categoryIds = null;
            var catRaw = Attr(node, ctx, "category");
            if (!string.IsNullOrEmpty(catRaw))
            {
                var cid = ResolveCategoryId(catRaw, "product");
                if (!cid.HasValue) return "";
                categoryIds = AttrBool(node, ctx, "includeChildren", false)
                    ? _s.Categories.GetSelfAndDescendantIds(cid.Value)
                    : new List<int> { cid.Value };
            }

            var keyword = Attr(node, ctx, "keyword");
            if (keyword == null) keyword = ctx.Keyword;

            int? recommend = null, excludeId = null;
            var recRaw = Attr(node, ctx, "recommend");
            if (!string.IsNullOrEmpty(recRaw)) recommend = recRaw == "1" ? 1 : 0;
            int tmp;
            var excludeRaw = Attr(node, ctx, "excludeId");
            if (!string.IsNullOrEmpty(excludeRaw) && int.TryParse(excludeRaw, out tmp)) excludeId = tmp;

            var paged = AttrBool(node, ctx, "page", false);
            var limit = ParseInt(Attr(node, ctx, "limit"), 12);
            if (limit <= 0) limit = 12;
            if (!paged && limit > 200) limit = 200;
            var page = paged ? ParseInt(GetQuery(ctx, "page"), 1) : 1;
            if (page < 1) page = 1;

            var result = _s.Products.Query(categoryIds, keyword, 1, recommend, excludeId, Attr(node, ctx, "order"), new PageQuery(page, limit));
            if (paged) SetPager(ctx, page, limit, result.Total);
            return RenderLoop(result.Records, node.Children, ctx);
        }

        private string RenderCategoryList(TemplateNode node, RenderContext ctx)
        {
            var channel = Attr(node, ctx, "channel") ?? "article";
            var parent = ParseInt(Attr(node, ctx, "parent"), 0);
            var limit = ParseInt(Attr(node, ctx, "limit"), 0);
            var items = _s.Categories.ListAll(channel, 1).Where(c => c.ParentId == parent);
            if (limit > 0) items = items.Take(limit);
            return RenderLoop(items, node.Children, ctx);
        }

        private string RenderSingleList(TemplateNode node, RenderContext ctx)
        {
            var limit = ParseInt(Attr(node, ctx, "limit"), 10);
            IEnumerable<SinglePage> items = _s.SinglePages.ListAll(1);
            if (limit > 0) items = items.Take(limit);
            return RenderLoop(items, node.Children, ctx);
        }

        private string RenderBanner(TemplateNode node, RenderContext ctx)
        {
            var group = Attr(node, ctx, "group") ?? "home";
            var limit = ParseInt(Attr(node, ctx, "limit"), 10);
            if (limit <= 0) limit = 10;
            return RenderLoop(_s.Banners.ListActive(group, limit), node.Children, ctx);
        }

        private string RenderLink(TemplateNode node, RenderContext ctx)
        {
            var limit = ParseInt(Attr(node, ctx, "limit"), 50);
            if (limit <= 0) limit = 50;
            return RenderLoop(_s.Links.ListActive(limit), node.Children, ctx);
        }

        private string RenderLoop<T>(IEnumerable<T> items, List<TemplateNode> children, RenderContext ctx)
        {
            var sb = new StringBuilder();
            foreach (var item in items)
            {
                ctx.Scopes.Push(item);
                try
                {
                    RenderNodes(children, ctx, sb);
                }
                finally
                {
                    ctx.Scopes.Pop();
                }
            }
            return sb.ToString();
        }

        private string RenderInclude(TemplateNode node, RenderContext ctx)
        {
            var code = Attr(node, ctx, "code");
            if (string.IsNullOrEmpty(code)) return "";
            if (ctx.IncludeDepth >= 10) return "";
            string content;
            if (!ctx.TemplateCache.TryGetValue(code, out content))
            {
                var tpl = _s.Templates.GetByCode(code.Trim());
                content = tpl == null ? "" : tpl.Content;
                ctx.TemplateCache[code] = content;
            }
            if (string.IsNullOrEmpty(content)) return "";
            ctx.IncludeDepth++;
            try
            {
                return Render(content, ctx);
            }
            finally
            {
                ctx.IncludeDepth--;
            }
        }

        // ------------------------------------------------------------------ 字段解析与格式化

        private object ResolveMember(object obj, string name)
        {
            if (obj == null || string.IsNullOrEmpty(name)) return null;

            // 计算字段：url / params_html / gallery_html
            if (string.Equals(name, "url", StringComparison.OrdinalIgnoreCase))
            {
                var article = obj as Article;
                if (article != null) return "/article/" + article.Id;
                var product = obj as Product;
                if (product != null) return "/product/" + product.Id;
                var category = obj as Category;
                if (category != null) return "/list/" + (string.IsNullOrEmpty(category.Slug) ? category.Id.ToString(CultureInfo.InvariantCulture) : category.Slug);
                var page = obj as SinglePage;
                if (page != null) return "/page/" + page.Code;
            }
            var p = obj as Product;
            if (p != null && string.Equals(name, "params_html", StringComparison.OrdinalIgnoreCase))
                return BuildParamsHtml(p.Params);
            if (p != null && string.Equals(name, "gallery_html", StringComparison.OrdinalIgnoreCase))
                return BuildGalleryHtml(p.Images);

            var map = PropCache.GetOrAdd(obj.GetType(), BuildPropertyMap);
            PropertyInfo pi;
            if (map.TryGetValue(name, out pi)) return pi.GetValue(obj, null);
            // 模板里使用下划线字段名（published_at / category_id / view_count）时映射到 PascalCase 属性
            if (name.IndexOf('_') >= 0 && map.TryGetValue(name.Replace("_", ""), out pi))
                return pi.GetValue(obj, null);
            return null;
        }

        private static Dictionary<string, PropertyInfo> BuildPropertyMap(Type type)
        {
            var dict = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
                dict[p.Name] = p;
            }
            return dict;
        }

        private string FormatValue(object value, TemplateNode node, RenderContext ctx, string fieldName)
        {
            if (value == null) return Attr(node, ctx, "default") ?? "";

            string text;
            var dt = value as DateTime?;
            if (dt.HasValue)
            {
                var fmt = Attr(node, ctx, "format");
                if (string.IsNullOrEmpty(fmt)) fmt = "yyyy-MM-dd";
                text = dt.Value.ToString(fmt, CultureInfo.InvariantCulture);
            }
            else
            {
                text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            }

            if (text.Length == 0)
            {
                var def = Attr(node, ctx, "default");
                if (def != null) return def;
                return "";
            }

            var lenRaw = Attr(node, ctx, "len");
            int len;
            if (!string.IsNullOrEmpty(lenRaw) && int.TryParse(lenRaw, out len) && len > 0 && !dt.HasValue)
                text = TruncateText(text, len);

            bool raw = RawFields.Contains(fieldName)
                       || string.Equals(Attr(node, ctx, "raw"), "true", StringComparison.OrdinalIgnoreCase);
            return raw ? text : WebUtility.HtmlEncode(text);
        }

        private static string TruncateText(string text, int len)
        {
            var plain = text.IndexOf('<') >= 0 ? TagRegex.Replace(text, "") : text;
            plain = WebUtility.HtmlDecode(plain).Trim();
            if (plain.Length <= len) return plain;
            return plain.Substring(0, len) + "…";
        }

        /// <summary>
        /// {cms:crumb/} 面包屑：默认输出上下文的 crumb_html；可带 sep（分隔符，默认 »）、home（首页文案）属性重新拼装，
        /// 别名 {cms:breadcrumb/}、{cms:position/}。
        /// </summary>
        private string BuildCrumbTag(TemplateNode node, RenderContext ctx)
        {
            object raw;
            var items = ctx.Vars.TryGetValue("crumb_items", out raw)
                ? raw as List<KeyValuePair<string, string>>
                : null;
            var sep = Attr(node, ctx, "sep");
            var home = Attr(node, ctx, "home");
            if (items == null || items.Count == 0 || (sep == null && home == null))
                return VarStr(ctx, "crumb_html");
            if (string.IsNullOrEmpty(sep)) sep = "»";

            var sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var text = i == 0 && !string.IsNullOrEmpty(home) ? home : item.Key;
                if (i > 0) sb.Append("<span class=\"sep\">").Append(WebUtility.HtmlEncode(sep)).Append("</span>");
                if (string.IsNullOrEmpty(item.Value))
                    sb.Append("<span>").Append(WebUtility.HtmlEncode(text)).Append("</span>");
                else
                    sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(item.Value)).Append("\">")
                      .Append(WebUtility.HtmlEncode(text)).Append("</a>");
            }
            return sb.ToString();
        }

        private static string BuildParamsHtml(string paramsJson)
        {
            if (string.IsNullOrWhiteSpace(paramsJson)) return "";
            try
            {
                var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<ProductParam>>(paramsJson);
                if (list == null || list.Count == 0) return "";
                var sb = new StringBuilder("<table class=\"param-table\">");
                foreach (var item in list)
                {
                    if (item == null) continue;
                    sb.Append("<tr><td>").Append(WebUtility.HtmlEncode(item.Name ?? ""))
                      .Append("</td><td>").Append(WebUtility.HtmlEncode(item.Value ?? "")).Append("</td></tr>");
                }
                sb.Append("</table>");
                return sb.ToString();
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static string BuildGalleryHtml(string imagesJson)
        {
            if (string.IsNullOrWhiteSpace(imagesJson)) return "";
            try
            {
                var list = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(imagesJson);
                if (list == null || list.Count == 0) return "";
                var sb = new StringBuilder();
                foreach (var img in list)
                {
                    if (string.IsNullOrWhiteSpace(img)) continue;
                    sb.Append("<img src=\"").Append(WebUtility.HtmlEncode(img)).Append("\" alt=\"\">");
                }
                return sb.ToString();
            }
            catch (Exception)
            {
                return "";
            }
        }

        // ------------------------------------------------------------------ 属性 / 工具

        /// <summary>读取属性值；值里若内嵌 {cms:xxx} 标签会先渲染解析</summary>
        private string Attr(TemplateNode node, RenderContext ctx, string name)
        {
            string raw;
            if (!node.Attributes.TryGetValue(name, out raw) || raw == null) return null;
            if (raw.IndexOf('{') >= 0) return Render(raw, ctx);
            return raw;
        }

        private bool AttrBool(TemplateNode node, RenderContext ctx, string name, bool defaultValue)
        {
            var raw = Attr(node, ctx, name);
            if (string.IsNullOrEmpty(raw)) return defaultValue;
            raw = raw.Trim();
            return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) || raw == "1" || string.Equals(raw, "yes", StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseInt(string raw, int defaultValue)
        {
            int value;
            return int.TryParse((raw ?? "").Trim(), out value) ? value : defaultValue;
        }

        private static string GetQuery(RenderContext ctx, string key)
        {
            string value;
            return ctx.Query.TryGetValue(key, out value) ? value : "";
        }

        private static string VarStr(RenderContext ctx, string key)
        {
            object value;
            if (!ctx.Vars.TryGetValue(key, out value) || value == null) return "";
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }

        private int? ResolveCategoryId(string raw, string channel)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            raw = raw.Trim();
            int id;
            if (int.TryParse(raw, out id)) return id > 0 ? (int?)id : null;
            var cat = _s.Categories.GetBySlug(channel, raw);
            return cat != null ? (int?)cat.Id : null;
        }

        private static void SetPager(RenderContext ctx, int page, int pageSize, int total)
        {
            var totalPages = total <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
            ctx.Pager = new PagerInfo
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                TotalPages = totalPages,
                UrlBuilder = p => BuildPageUrl(ctx, p)
            };
        }

        private static string BuildPageUrl(RenderContext ctx, int page)
        {
            var qs = new List<string>();
            foreach (var kv in ctx.Query)
            {
                if (string.Equals(kv.Key, "page", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrEmpty(kv.Value)) continue;
                qs.Add(Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value));
            }
            qs.Add("page=" + page.ToString(CultureInfo.InvariantCulture));
            var path = string.IsNullOrEmpty(ctx.Path) ? "/" : ctx.Path;
            return path + "?" + string.Join("&", qs);
        }

        private static string BuildPagerHtml(PagerInfo pager)
        {
            if (pager == null || pager.TotalPages <= 1) return "";
            var sb = new StringBuilder("<div class=\"pagination\">");
            if (pager.Page > 1)
                sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(pager.UrlBuilder(pager.Page - 1))).Append("\">上一页</a>");

            var start = Math.Max(1, pager.Page - 2);
            var end = Math.Min(pager.TotalPages, pager.Page + 2);
            if (start > 1)
            {
                sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(pager.UrlBuilder(1))).Append("\">1</a>");
                if (start > 2) sb.Append("<span>…</span>");
            }
            for (int i = start; i <= end; i++)
            {
                if (i == pager.Page)
                    sb.Append("<span class=\"current\">").Append(i).Append("</span>");
                else
                    sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(pager.UrlBuilder(i))).Append("\">").Append(i).Append("</a>");
            }
            if (end < pager.TotalPages)
            {
                if (end < pager.TotalPages - 1) sb.Append("<span>…</span>");
                sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(pager.UrlBuilder(pager.TotalPages))).Append("\">").Append(pager.TotalPages).Append("</a>");
            }
            if (pager.Page < pager.TotalPages)
                sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(pager.UrlBuilder(pager.Page + 1))).Append("\">下一页</a>");
            sb.Append("</div>");
            return sb.ToString();
        }

        /// <summary>{cms:messageform/} 输出的留言表单（自带异步提交脚本）</summary>
        private const string MessageFormHtml =
@"<form class=""msg-form"" id=""cms-msg-form"">
  <input type=""text"" name=""name"" placeholder=""您的姓名（必填）"" maxlength=""50"">
  <input type=""text"" name=""phone"" placeholder=""联系电话"" maxlength=""30"">
  <input type=""email"" name=""email"" placeholder=""电子邮箱"" maxlength=""100"">
  <input type=""text"" name=""company"" placeholder=""公司名称"" maxlength=""100"">
  <input type=""text"" name=""subject"" placeholder=""留言主题"" maxlength=""200"" style=""grid-column:1/-1"">
  <textarea name=""content"" placeholder=""留言内容（必填）"" maxlength=""2000""></textarea>
  <button class=""btn"" type=""submit"">提交留言</button>
  <div id=""cms-msg-tip"" style=""grid-column:1/-1;font-size:13px;color:#6b7280""></div>
</form>
<script>
(function () {
  var f = document.getElementById('cms-msg-form');
  if (!f) return;
  f.addEventListener('submit', function (e) {
    e.preventDefault();
    var data = {};
    ['name', 'phone', 'email', 'company', 'subject', 'content'].forEach(function (k) {
      data[k] = ((f.elements[k] && f.elements[k].value) || '').trim();
    });
    var tip = document.getElementById('cms-msg-tip');
    if (!data.name || !data.content) { tip.style.color = '#dc2626'; tip.textContent = '请填写姓名和留言内容'; return; }
    tip.style.color = '#6b7280'; tip.textContent = '提交中…';
    fetch('/api/portal/message', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data) })
      .then(function (r) { return r.json(); })
      .then(function (res) {
        if (res.code === '0000') { f.reset(); tip.style.color = '#059669'; tip.textContent = '留言提交成功，我们会尽快与您联系！'; }
        else { tip.style.color = '#dc2626'; tip.textContent = res.msg || '提交失败，请稍后再试'; }
      })
      .catch(function () { tip.style.color = '#dc2626'; tip.textContent = '网络异常，请稍后重试'; });
  });
})();
</script>";
    }
}
