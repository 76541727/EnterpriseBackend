using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>单页面管理（公司介绍、联系我们等）</summary>
    [CmsAuthorize, RoutePrefix("api/single-pages")]
    public class SinglePageController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            return Ok(S.SinglePages.Query(Qs("keyword"), QsIntNull("status"), GetPageQuery()));
        }

        /// <summary>全部启用中的单页面（下拉选择用）</summary>
        [HttpGet, Route("all")]
        public ApiResult All()
        {
            return Ok(S.SinglePages.ListAll().Select(x => new { x.Id, x.Code, x.Title, x.Status, x.SortOrder }));
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var page = S.SinglePages.GetById(id);
            if (page == null) throw ApiException.NotFound("单页面不存在");
            return Ok(page);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] SinglePage input)
        {
            Validate(input);
            if (S.SinglePages.CodeExists(input.Code)) throw ApiException.Param("页面标识 code 已存在：" + input.Code);
            var id = S.SinglePages.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] SinglePage input)
        {
            if (S.SinglePages.GetById(id) == null) throw ApiException.NotFound("单页面不存在");
            Validate(input);
            if (S.SinglePages.CodeExists(input.Code, id)) throw ApiException.Param("页面标识 code 已存在：" + input.Code);
            input.Id = id;
            S.SinglePages.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.SinglePages.Delete(id)) throw ApiException.NotFound("单页面不存在");
            return Ok(new { id });
        }

        private static void Validate(SinglePage input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Title)) throw ApiException.Param("请填写页面标题");
            if (string.IsNullOrWhiteSpace(input.Code)) throw ApiException.Param("请填写页面标识 code");
            if (!System.Text.RegularExpressions.Regex.IsMatch(input.Code.Trim(), "^[a-zA-Z][a-zA-Z0-9_-]{0,63}$"))
                throw ApiException.Param("页面标识只能由字母、数字、下划线、中划线组成，且以字母开头");
        }
    }

    /// <summary>栏目管理（多层级，文章/产品两个频道）</summary>
    [CmsAuthorize, RoutePrefix("api/categories")]
    public class CategoryController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            var tree = Qs("tree", "1") != "0";
            if (tree) return Ok(S.Categories.Tree(Qs("channel", null)));
            return Ok(S.Categories.ListAll(Qs("channel", null), QsIntNull("status")));
        }

        /// <summary>扁平列表（下拉框用）</summary>
        [HttpGet, Route("all")]
        public ApiResult All()
        {
            return Ok(S.Categories.ListAll(Qs("channel", null), 1));
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var category = S.Categories.GetById(id);
            if (category == null) throw ApiException.NotFound("栏目不存在");
            return Ok(category);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] Category input)
        {
            Validate(input, 0);
            var id = S.Categories.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] Category input)
        {
            if (S.Categories.GetById(id) == null) throw ApiException.NotFound("栏目不存在");
            Validate(input, id);
            input.Id = id;
            S.Categories.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            var category = S.Categories.GetById(id);
            if (category == null) throw ApiException.NotFound("栏目不存在");
            if (S.Categories.CountChildren(id) > 0) throw ApiException.Param("该栏目下还有子栏目，请先删除子栏目");
            if (S.Categories.CountContent(category.Channel, id) > 0) throw ApiException.Param("该栏目下还有内容，请先移除或删除内容");
            S.Categories.Delete(id);
            return Ok(new { id });
        }

        private void Validate(Category input, int editingId)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Name)) throw ApiException.Param("请填写栏目名称");
            if (input.Channel != "article" && input.Channel != "product") input.Channel = "article";
            if (input.ParentId < 0) input.ParentId = 0;
            if (input.Slug == null) input.Slug = "";
            input.Slug = input.Slug.Trim().ToLowerInvariant();
            if (input.Slug.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(input.Slug, "^[a-z0-9][a-z0-9_-]{0,99}$"))
                throw ApiException.Param("栏目别名（slug）只能由小写字母、数字、中划线、下划线组成");

            if (input.ParentId > 0)
            {
                if (input.ParentId == editingId) throw ApiException.Param("上级栏目不能是自己");
                var parent = S.Categories.GetById(input.ParentId);
                if (parent == null) throw ApiException.Param("上级栏目不存在");
                if (parent.Channel != input.Channel) throw ApiException.Param("上级栏目必须属于同一频道（文章/产品）");
                // 防止把栏目挂到自己的子孙栏目下形成环
                if (editingId > 0)
                {
                    var cursor = parent;
                    int guard = 0;
                    while (cursor != null && guard++ < 50)
                    {
                        if (cursor.Id == editingId) throw ApiException.Param("不能将栏目移动到自己的子栏目下");
                        cursor = cursor.ParentId > 0 ? S.Categories.GetById(cursor.ParentId) : null;
                    }
                }
            }
            if (input.Slug.Length > 0 && S.Categories.SlugExists(input.Channel, input.Slug, editingId))
                throw ApiException.Param("栏目别名（slug）已存在：" + input.Slug);
        }
    }

    /// <summary>文章 / 新闻资讯管理</summary>
    [CmsAuthorize, RoutePrefix("api/articles")]
    public class ArticleController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            List<int> ids = null;
            var categoryId = QsIntNull("categoryId");
            if (categoryId.HasValue)
            {
                ids = Qs("includeChildren", "1") != "0"
                    ? S.Categories.GetSelfAndDescendantIds(categoryId.Value)
                    : new List<int> { categoryId.Value };
            }
            var recommend = QsIntNull("isRecommend");
            var top = QsIntNull("isTop");
            var status = QsIntNull("status");
            var result = S.Articles.Query(ids, Qs("keyword"), status, recommend, top, null, "id desc", GetPageQuery());
            return Ok(result);
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var article = S.Articles.GetById(id);
            if (article == null) throw ApiException.NotFound("文章不存在");
            return Ok(article);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] Article input)
        {
            Validate(input);
            var id = S.Articles.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] Article input)
        {
            if (S.Articles.GetById(id) == null) throw ApiException.NotFound("文章不存在");
            Validate(input);
            input.Id = id;
            S.Articles.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Articles.Delete(id)) throw ApiException.NotFound("文章不存在");
            return Ok(new { id });
        }

        public class BatchInput
        {
            public int[] Ids { get; set; }
        }

        [HttpPost, Route("batch-delete")]
        public ApiResult BatchDelete([FromBody] BatchInput input)
        {
            if (input == null || input.Ids == null || input.Ids.Length == 0)
                throw ApiException.Param("请选择要删除的文章");
            var count = S.Articles.DeleteBatch(input.Ids);
            return Ok(new { count });
        }

        private void Validate(Article input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Title)) throw ApiException.Param("请填写文章标题");
            if (input.CategoryId <= 0) throw ApiException.Param("请选择所属栏目");
            var category = S.Categories.GetById(input.CategoryId);
            if (category == null) throw ApiException.Param("所属栏目不存在");
            if (category.Channel != "article") throw ApiException.Param("所属栏目必须是文章频道（新闻资讯）的栏目");
            if (input.Status != 0 && input.Status != 1) input.Status = 1;
            if (input.IsTop != 1) input.IsTop = 0;
            if (input.IsRecommend != 1) input.IsRecommend = 0;
        }
    }

    /// <summary>产品管理</summary>
    [CmsAuthorize, RoutePrefix("api/products")]
    public class ProductController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            List<int> ids = null;
            var categoryId = QsIntNull("categoryId");
            if (categoryId.HasValue)
            {
                ids = Qs("includeChildren", "1") != "0"
                    ? S.Categories.GetSelfAndDescendantIds(categoryId.Value)
                    : new List<int> { categoryId.Value };
            }
            var result = S.Products.Query(ids, Qs("keyword"), QsIntNull("status"), QsIntNull("isRecommend"), null, "id desc", GetPageQuery());
            return Ok(result);
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var product = S.Products.GetById(id);
            if (product == null) throw ApiException.NotFound("产品不存在");
            return Ok(product);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] Product input)
        {
            Validate(input);
            var id = S.Products.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] Product input)
        {
            if (S.Products.GetById(id) == null) throw ApiException.NotFound("产品不存在");
            Validate(input);
            input.Id = id;
            S.Products.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Products.Delete(id)) throw ApiException.NotFound("产品不存在");
            return Ok(new { id });
        }

        [HttpPost, Route("batch-delete")]
        public ApiResult BatchDelete([FromBody] ArticleController.BatchInput input)
        {
            if (input == null || input.Ids == null || input.Ids.Length == 0)
                throw ApiException.Param("请选择要删除的产品");
            var count = S.Products.DeleteBatch(input.Ids);
            return Ok(new { count });
        }

        private void Validate(Product input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Name)) throw ApiException.Param("请填写产品名称");
            if (input.CategoryId <= 0) throw ApiException.Param("请选择所属栏目");
            var category = S.Categories.GetById(input.CategoryId);
            if (category == null) throw ApiException.Param("所属栏目不存在");
            if (category.Channel != "product") throw ApiException.Param("所属栏目必须是产品频道的栏目");
            if (input.Status != 0 && input.Status != 1) input.Status = 1;
            if (input.IsRecommend != 1) input.IsRecommend = 0;
        }
    }
}
