using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>模板管理 + 模板预览 + CMS 标签速查</summary>
    [CmsAuthorize, RoutePrefix("api/templates")]
    public class TemplateController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            return Ok(S.Templates.ListAll().Select(x => new
            {
                x.Id, x.Code, x.Name, x.FileName, x.Description, x.ContentLength, x.Status, x.CreatedAt, x.UpdatedAt
            }));
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var tpl = S.Templates.GetById(id);
            if (tpl == null) throw ApiException.NotFound("模板不存在");
            return Ok(tpl);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] TemplateEntity input)
        {
            Validate(input);
            if (S.Templates.CodeExists(input.Code)) throw ApiException.Param("模板标识 code 已存在：" + input.Code);
            var id = S.Templates.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] TemplateEntity input)
        {
            var exists = S.Templates.GetById(id);
            if (exists == null) throw ApiException.NotFound("模板不存在");
            Validate(input);
            input.Id = id;
            S.Templates.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Templates.Delete(id)) throw ApiException.NotFound("模板不存在");
            return Ok(new { id });
        }

        public class PreviewInput
        {
            /// <summary>模板标识，如 index / list_article / detail_article</summary>
            public string Code { get; set; }
            /// <summary>未保存的模板内容；为空表示使用数据库中已保存的内容</summary>
            public string Content { get; set; }
            /// <summary>样例数据 ID：列表页为栏目 ID，详情页为文章/产品 ID，单页面为页面 ID</summary>
            public int? SampleId { get; set; }
        }

        /// <summary>模板预览：返回渲染后的完整 HTML（后台用 iframe srcdoc 展示）</summary>
        [HttpPost, Route("preview")]
        public ApiResult Preview([FromBody] PreviewInput input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.Code))
                throw ApiException.Param("缺少模板标识 code");
            var html = S.Preview.Render(input.Code.Trim(), input.Content, input.SampleId);
            return Ok(new { html });
        }

        /// <summary>CMS 标签速查文档（后台模板编辑页右侧标签面板的数据源）</summary>
        [HttpGet, Route("tags")]
        public ApiResult Tags()
        {
            return Ok(TagGroups);
        }

        private static void Validate(TemplateEntity input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Code)) throw ApiException.Param("请填写模板标识 code");
            input.Code = input.Code.Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(input.Code, "^[a-zA-Z][a-zA-Z0-9_]{0,49}$"))
                throw ApiException.Param("模板标识只能由字母、数字、下划线组成，且以字母开头");
            if (string.IsNullOrWhiteSpace(input.Name)) throw ApiException.Param("请填写模板名称");
            if (input.Status != 0 && input.Status != 1) input.Status = 1;
        }

        public class TagItem
        {
            public string Tag { get; set; }
            public string Desc { get; set; }
        }

        public class TagGroup
        {
            public string Name { get; set; }
            public List<TagItem> Items { get; set; }
        }

        private static readonly List<TagGroup> TagGroups = new List<TagGroup>
        {
            new TagGroup
            {
                Name = "站点与公共",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:site name=\"site_name\"/}", Desc = "输出网站设置项，常用 key：site_name / site_logo / icp_no / police_no / analytics_code / contact_phone / contact_email / contact_address" },
                    new TagItem { Tag = "{cms:logo/}", Desc = "输出网站 Logo 图片标签（读取网站设置 site_logo，未上传 Logo 时输出空串）" },
                    new TagItem { Tag = "{cms:page_title/}", Desc = "当前页面 SEO 标题（自动带站点名后缀）" },
                    new TagItem { Tag = "{cms:page_keywords/}", Desc = "当前页面 SEO 关键词" },
                    new TagItem { Tag = "{cms:page_description/}", Desc = "当前页面 SEO 描述" },
                    new TagItem { Tag = "{cms:crumb/}", Desc = "当前页面面包屑导航（首页 » 栏目 » 当前位置）；可加 sep=\" > \" 换分隔符、home=\"首页\" 换首页文案；别名 {cms:breadcrumb/}、{cms:position/}" },
                    new TagItem { Tag = "{cms:include code=\"part_header\"/}", Desc = "引入公共片段模板（如 part_header、part_footer）" },
                    new TagItem { Tag = "{cms:query name=\"keyword\" default=\"\"/}", Desc = "输出地址栏查询参数（已做 HTML 转义）" },
                    new TagItem { Tag = "{cms:context field=\"category_id\" default=\"0\"/}", Desc = "输出上下文变量：category_id / category_name / keyword" },
                    new TagItem { Tag = "{cms:pagelist/}", Desc = "输出分页条，配合列表标签 page=\"true\" 使用" },
                    new TagItem { Tag = "{cms:messageform/}", Desc = "输出在线留言表单（自带异步提交脚本，提交至 /api/portal/message）" }
                }
            },
            new TagGroup
            {
                Name = "单页面",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:page code=\"about\" field=\"content\"/}", Desc = "输出指定单页面的字段，field 可选 title / content / seo_title / url；在单页模板中可省略 code" },
                    new TagItem { Tag = "{cms:singlelist limit=\"5\"}{field:title}{/cms:singlelist}", Desc = "循环输出已启用的单页面，字段：id / code / title / url" }
                }
            },
            new TagGroup
            {
                Name = "栏目",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:category id=\"1\" field=\"name\"/}", Desc = "输出栏目字段：name / slug / url / summary / cover / seo_title" },
                    new TagItem { Tag = "{cms:categorylist channel=\"article\" parent=\"0\"}{field:url}|{field:name}{/cms:categorylist}", Desc = "循环栏目：channel=article|product，parent 为上级栏目 ID（0 表示顶级），limit 限制数量；可配合 {cms:context field=\"category_id\"} 输出子栏目" }
                }
            },
            new TagGroup
            {
                Name = "文章 / 新闻资讯",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:articlelist category=\"2\" includeChildren=\"true\" page=\"true\" limit=\"6\" order=\"published_at desc\"}{field:title}{/cms:articlelist}", Desc = "循环文章。category 可为栏目 ID 或 slug；可选 recommend=\"1\" 推荐、top=\"1\" 置顶、keyword 关键词、excludeId 排除；order 支持 published_at desc / view_count desc / sort_order asc；page=\"true\" 开启分页" },
                    new TagItem { Tag = "字段：{field:title} {field:url} {field:summary len=\"80\"} {field:cover} {field:published_at format=\"yyyy-MM-dd\"}", Desc = "文章可用字段：id / title / subtitle / summary / cover / url / author / source / tags / category_id / category_name / view_count / is_top / is_recommend / published_at / content" },
                    new TagItem { Tag = "{cms:article id=\"5\" field=\"title\" default=\"\" len=\"\" format=\"\" raw=\"\"/}", Desc = "输出单篇文章字段；省略 id 表示当前详情页文章；field 默认 content（原样输出 HTML）" }
                }
            },
            new TagGroup
            {
                Name = "产品",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:productlist category=\"4\" includeChildren=\"true\" page=\"true\" limit=\"6\" order=\"sort_order asc\"}{field:name}{/cms:productlist}", Desc = "循环产品。参数同 articlelist：category / includeChildren / page / limit / order / recommend / keyword / excludeId" },
                    new TagItem { Tag = "字段：{field:name} {field:url} {field:model} {field:price} {field:summary len=\"50\"} {field:cover} {field:params_html}", Desc = "产品可用字段：id / name / model / price / summary / cover / url / images / params / params_html（参数表格 HTML）/ gallery_html（图集 HTML）/ category_name / view_count" },
                    new TagItem { Tag = "{cms:product id=\"3\" field=\"params_html\"/}", Desc = "输出单个产品字段；省略 id 表示当前详情页产品" }
                }
            },
            new TagGroup
            {
                Name = "运营位",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "{cms:banner group=\"home\" limit=\"5\"}{field:image}{/cms:banner}", Desc = "循环广告位图片，字段：id / title / subtitle / image / link_url / target" },
                    new TagItem { Tag = "{cms:link limit=\"20\"}{field:name}{/cms:link}", Desc = "循环友情链接，字段：id / name / url / logo / description" }
                }
            },
            new TagGroup
            {
                Name = "通用修饰符",
                Items = new List<TagItem>
                {
                    new TagItem { Tag = "len=\"80\"", Desc = "截断文本并追加省略号（仅文本字段）" },
                    new TagItem { Tag = "format=\"yyyy-MM-dd HH:mm\"", Desc = "日期字段格式化，默认 yyyy-MM-dd" },
                    new TagItem { Tag = "default=\"-\"", Desc = "字段为空时的默认输出" },
                    new TagItem { Tag = "raw=\"true\"", Desc = "关闭 HTML 编码、原样输出（content 等富文本字段默认原样输出）" },
                    new TagItem { Tag = "属性内嵌标签", Desc = "属性值里可以写标签，如 category=\"{cms:article field='category_id'}\"、parent=\"{cms:context field='category_id'}\"（内层请用单引号）" }
                }
            }
        };
    }
}
