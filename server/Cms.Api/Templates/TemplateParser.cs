using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Cms.Templates
{
    public enum TemplateNodeKind
    {
        Text,
        Field,
        Tag,
        Block
    }

    /// <summary>模板语法树节点</summary>
    public class TemplateNode
    {
        public TemplateNodeKind Kind { get; set; }
        /// <summary>文本内容（Text 节点）</summary>
        public string Text { get; set; }
        /// <summary>标签名，如 articlelist / site / title</summary>
        public string Name { get; set; }
        /// <summary>属性集合（值保持原始文本，渲染时再解析内嵌标签）</summary>
        public Dictionary<string, string> Attributes { get; set; }
        public List<TemplateNode> Children { get; set; }
        /// <summary>是否自我闭合，如 {cms:site name="site_name"/}</summary>
        public bool SelfClosing { get; set; }

        public TemplateNode()
        {
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Children = new List<TemplateNode>();
        }
    }

    /// <summary>
    /// CMS 标签解析器。
    /// 支持三类标记：
    ///   {cms:标签名 属性="值" ... /}   自闭合标签 或 {cms:标签名 ...}...{/cms:标签名} 成对标签
    ///   {field:字段名 修饰="值" /}     循环/上下文内的字段输出（可省略结尾斜杠）
    ///   {cms:include code="part_header"/}
    /// 其余花括号（如 CSS、JS 中的 {}）原样保留为文本。
    /// </summary>
    public static class TemplateParser
    {
        private static readonly Regex AttrRegex = new Regex(
            "([A-Za-z_][A-Za-z0-9_-]*)\\s*=\\s*(?:\"([^\"]*)\"|'([^']*)')",
            RegexOptions.Compiled);

        public static List<TemplateNode> Parse(string template)
        {
            var root = new List<TemplateNode>();
            if (string.IsNullOrEmpty(template)) return root;

            var stack = new Stack<TemplateNode>();
            var current = root;
            int pos = 0;
            int len = template.Length;
            var text = new StringBuilder();

            while (pos < len)
            {
                int brace = template.IndexOf('{', pos);
                if (brace < 0)
                {
                    text.Append(template, pos, len - pos);
                    break;
                }
                text.Append(template, pos, brace - pos);

                int tagEnd = FindTagEnd(template, brace);
                if (tagEnd < 0)
                {
                    // 该 '{' 不是合法标签起始（例如单独的 '{' 或未闭合），按普通文本处理，继续向后扫描
                    text.Append('{');
                    pos = brace + 1;
                    continue;
                }

                string inner = template.Substring(brace + 1, tagEnd - brace - 1);
                int kind; // 1 = cms open/self, 2 = cms close, 3 = field
                if (inner.StartsWith("cms:", StringComparison.OrdinalIgnoreCase)) kind = 1;
                else if (inner.StartsWith("/cms:", StringComparison.OrdinalIgnoreCase)) kind = 2;
                else if (inner.StartsWith("field:", StringComparison.OrdinalIgnoreCase)) kind = 3;
                else
                {
                    // 不是 CMS 标签：{ 作为普通文本，继续从下一个字符扫描
                    text.Append(template, brace, tagEnd - brace + 1);
                    pos = tagEnd + 1;
                    continue;
                }

                // 输出已累积的文本
                if (text.Length > 0)
                {
                    current.Add(new TemplateNode { Kind = TemplateNodeKind.Text, Text = text.ToString() });
                    text.Length = 0;
                }

                string body = kind == 1 ? inner.Substring(4)
                            : kind == 2 ? inner.Substring(5)
                            : inner.Substring(6);
                body = body.Trim();

                if (kind == 2)
                {
                    // 闭合标签：{/cms:xxx}
                    if (stack.Count > 0 && string.Equals(stack.Peek().Name, body, StringComparison.OrdinalIgnoreCase))
                    {
                        stack.Pop();
                        current = stack.Count > 0 ? stack.Peek().Children : root;
                    }
                    // 没有匹配的开始标签则忽略
                    pos = tagEnd + 1;
                    continue;
                }

                bool selfClosing = body.EndsWith("/", StringComparison.Ordinal);
                if (selfClosing) body = body.Substring(0, body.Length - 1).Trim();

                int space = IndexOfWhitespace(body);
                string name = space < 0 ? body : body.Substring(0, space);
                string attrPart = space < 0 ? "" : body.Substring(space + 1);

                if (string.IsNullOrEmpty(name))
                {
                    pos = tagEnd + 1;
                    continue;
                }

                var node = new TemplateNode
                {
                    Name = name,
                    Attributes = ParseAttributes(attrPart),
                    SelfClosing = selfClosing || kind == 3
                };
                if (kind == 3)
                {
                    node.Kind = TemplateNodeKind.Field;
                    current.Add(node);
                }
                else if (selfClosing)
                {
                    node.Kind = TemplateNodeKind.Tag;
                    current.Add(node);
                }
                else if (!HasClosingTag(template, tagEnd + 1, name))
                {
                    // 没有对应的 {/cms:xxx} 闭合标签：按自闭合标签处理（{cms:article field="title"} 这类写法更省事）
                    node.Kind = TemplateNodeKind.Tag;
                    node.SelfClosing = true;
                    current.Add(node);
                }
                else
                {
                    node.Kind = TemplateNodeKind.Block;
                    current.Add(node);
                    stack.Push(node);
                    current = node.Children;
                }

                pos = tagEnd + 1;
            }

            if (text.Length > 0)
            {
                current.Add(new TemplateNode { Kind = TemplateNodeKind.Text, Text = text.ToString() });
            }
            return root;
        }

        /// <summary>从 start 开始是否还存在该标签的闭合标记 {/cms:name}</summary>
        private static bool HasClosingTag(string template, int start, string name)
        {
            if (start >= template.Length) return false;
            return template.IndexOf("{/cms:" + name + "}", start, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>从 '{' 开始找到与之匹配的 '}'，忽略引号内的 '}'</summary>
        private static int FindTagEnd(string template, int openIndex)
        {
            char quote = '\0';
            for (int i = openIndex + 1; i < template.Length; i++)
            {
                char c = template[i];
                if (quote != '\0')
                {
                    if (c == quote) quote = '\0';
                    continue;
                }
                if (c == '"' || c == '\'') { quote = c; continue; }
                if (c == '}') return i;
                // 标签内不允许出现 '{'，遇到说明这不是标签（例如 CSS 里的 {color:red}）
                if (c == '{') return -1;
            }
            return -1;
        }

        public static Dictionary<string, string> ParseAttributes(string attrPart)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(attrPart)) return dict;
            foreach (Match m in AttrRegex.Matches(attrPart))
            {
                var key = m.Groups[1].Value;
                var value = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value;
                dict[key] = value;
            }
            return dict;
        }

        private static int IndexOfWhitespace(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (char.IsWhiteSpace(s[i])) return i;
            return -1;
        }
    }
}
