using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Cms.Templates
{
    /// <summary>
    /// 渲染后的菜单高亮后处理：根据 RenderContext 里的 active_paths，给顶部导航（ul.nav）与左侧菜单（.side-menu）
    /// 中指向当前页面或所属栏目的链接追加 active 类。模板作者无需写条件判断，任何模板结构只要用这两个容器即可自动高亮。
    /// </summary>
    public static class ActiveNavHighlighter
    {
        private static readonly Regex NavBlock = new Regex(
            "<ul\\b[^>]*class\\s*=\\s*\"[^\"]*\\bnav\\b[^\"]*\"[^>]*>[\\s\\S]*?</ul>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SideBlock = new Regex(
            "<div\\b[^>]*class\\s*=\\s*\"[^\"]*\\bside-menu\\b[^\"]*\"[^>]*>[\\s\\S]*?</div>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Anchor = new Regex("<a\\b([^>]*)>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex LiBlock = new Regex("<li\\b[^>]*>[\\s\\S]*?</li>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex HrefAttr = new Regex(
            "\\bhref\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)')",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ClassAttr = new Regex(
            "\\bclass\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)')",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>给 html 中的导航 / 侧栏链接加上 active 类；没有 active_paths 上下文时原样返回</summary>
        public static string Mark(string html, RenderContext ctx)
        {
            if (string.IsNullOrEmpty(html) || ctx == null) return html;
            var menuActive = ReadPaths(ctx, "active_paths");
            var navActive = ReadPaths(ctx, "active_nav");
            if (navActive.Count == 0) navActive = menuActive;
            if (navActive.Count > 0)
                html = NavBlock.Replace(html, m => MarkNav(m.Value, navActive));
            if (menuActive.Count > 0)
                html = SideBlock.Replace(html, m => MarkMenu(m.Value, menuActive));
            return html;
        }

        private static HashSet<string> ReadPaths(RenderContext ctx, string key)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            object raw;
            if (!ctx.Vars.TryGetValue(key, out raw) || raw == null) return set;
            var paths = raw as IEnumerable<string>;
            if (paths == null) return set;
            foreach (var p in paths)
            {
                var n = Normalize(p);
                if (n.Length > 0) set.Add(n);
            }
            return set;
        }

        private static string Normalize(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            var u = url.Trim();
            var q = u.IndexOfAny(new[] { '?', '#' });
            if (q >= 0) u = u.Substring(0, q);
            if (u.Length == 0) return "";
            if (u[0] != '/') u = "/" + u;
            if (u.Length > 1) u = u.TrimEnd('/');
            return u;
        }

        /// <summary>顶部导航：命中项高亮；若子菜单里有命中项，则它所属的一级栏目链接也高亮</summary>
        private static string MarkNav(string block, HashSet<string> active)
        {
            return LiBlock.Replace(block, li =>
            {
                bool hit = false;
                var marked = Anchor.Replace(li.Value, m =>
                {
                    if (!IsActive(m.Groups[1].Value, active)) return m.Value;
                    hit = true;
                    return AddActive(m);
                });
                if (!hit) return li.Value;

                // 一级栏目链接（li 内第一个 <a>）也加上 active
                bool first = true;
                return Anchor.Replace(marked, m =>
                {
                    if (!first) return m.Value;
                    first = false;
                    return AddActive(m);
                });
            });
        }

        /// <summary>左侧菜单：仅高亮 href 与当前栏目/页面一致的链接</summary>
        private static string MarkMenu(string block, HashSet<string> active)
        {
            return Anchor.Replace(block, m =>
                IsActive(m.Groups[1].Value, active) ? AddActive(m) : m.Value);
        }

        private static bool IsActive(string attrs, HashSet<string> active)
        {
            var hm = HrefAttr.Match(attrs);
            if (!hm.Success) return false;
            var href = hm.Groups[1].Success ? hm.Groups[1].Value : hm.Groups[2].Value;
            return active.Contains(Normalize(href));
        }

        private static string AddActive(Match anchor)
        {
            var attrs = anchor.Groups[1].Value;
            var cm = ClassAttr.Match(attrs);
            if (cm.Success)
            {
                var cls = cm.Groups[1].Success ? cm.Groups[1].Value : cm.Groups[2].Value;
                var parts = cls.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (Array.Exists(parts, x => string.Equals(x, "active", StringComparison.OrdinalIgnoreCase)))
                    return anchor.Value;
                var newAttrs = attrs.Substring(0, cm.Index) + "class=\"" + cls.Trim() + " active\"" +
                               attrs.Substring(cm.Index + cm.Length);
                return "<a" + newAttrs + ">";
            }
            return "<a" + attrs.TrimEnd() + " class=\"active\">";
        }
    }
}
