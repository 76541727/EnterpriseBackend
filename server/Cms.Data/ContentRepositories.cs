using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dapper;

namespace Cms.Data
{
    /// <summary>单页面仓储</summary>
    public class SinglePageRepository
    {
        private readonly CmsDb _db;
        public SinglePageRepository(CmsDb db) { _db = db; }

        public List<SinglePage> ListAll(int? status = null)
        {
            using (var conn = _db.Open())
            {
                var sql = "select * from cms_single_page";
                if (status.HasValue) sql += " where status = @status";
                sql += " order by sort_order asc, id asc";
                return conn.Query<SinglePage>(sql, new { status = status ?? 0 }).ToList();
            }
        }

        public PageResult<SinglePage> Query(string keyword, int? status, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where.Append(" and (title ilike @kw or code ilike @kw)");
                p.Add("kw", "%" + keyword.Trim() + "%");
            }
            if (status.HasValue)
            {
                where.Append(" and status = @status");
                p.Add("status", status.Value);
            }
            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_single_page" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var rows = conn.Query<SinglePage>(
                    "select * from cms_single_page" + where + " order by sort_order asc, id asc limit @limit offset @offset", p).ToList();
                return new PageResult<SinglePage>(rows, total, page);
            }
        }

        public SinglePage GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<SinglePage>("select * from cms_single_page where id = @id", new { id });
        }

        public SinglePage GetByCode(string code)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<SinglePage>("select * from cms_single_page where code = @code", new { code });
        }

        public int Insert(SinglePage m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_single_page (code, title, content, seo_title, seo_keywords, seo_description, status, sort_order, created_at, updated_at)
                      values (@Code, @Title, @Content, @SeoTitle, @SeoKeywords, @SeoDescription, @Status, @SortOrder, now(), now())
                      returning id",
                    new
                    {
                        Code = m.Code ?? "", Title = m.Title ?? "", Content = m.Content ?? "",
                        SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.Status, m.SortOrder
                    });
            }
        }

        public void Update(SinglePage m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_single_page set code=@Code, title=@Title, content=@Content, seo_title=@SeoTitle,
                      seo_keywords=@SeoKeywords, seo_description=@SeoDescription, status=@Status, sort_order=@SortOrder, updated_at=now()
                      where id=@Id",
                    new
                    {
                        m.Id, Code = m.Code ?? "", Title = m.Title ?? "", Content = m.Content ?? "",
                        SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.Status, m.SortOrder
                    });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_single_page where id=@id", new { id }) > 0;
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            using (var conn = _db.Open())
                return conn.ExecuteScalar<int>("select count(1) from cms_single_page where code=@code and id<>@excludeId", new { code, excludeId }) > 0;
        }
    }

    /// <summary>栏目仓储（多层级，parent_id 自关联）</summary>
    public class CategoryRepository
    {
        private readonly CmsDb _db;
        public CategoryRepository(CmsDb db) { _db = db; }

        public List<Category> ListAll(string channel = null, int? status = null)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrEmpty(channel)) { where.Append(" and c.channel = @channel"); p.Add("channel", channel); }
            if (status.HasValue) { where.Append(" and c.status = @status"); p.Add("status", status.Value); }
            using (var conn = _db.Open())
            {
                var sql = @"select c.*,
                    (case when c.channel = 'product' then (select count(1) from cms_product t where t.category_id = c.id)
                            else (select count(1) from cms_article a where a.category_id = c.id) end) as content_count
                    from cms_category c" + where + " order by c.sort_order asc, c.id asc";
                return conn.Query<Category>(sql, p).ToList();
            }
        }

        /// <summary>按父级构建树形结构（admin 端栏目管理用）</summary>
        public List<Category> Tree(string channel = null)
        {
            var all = ListAll(channel);
            var lookup = all.ToDictionary(x => x.Id);
            var roots = new List<Category>();
            foreach (var item in all)
            {
                item.Children = all.Where(x => x.ParentId == item.Id).ToList();
                if (item.Children.Count == 0) item.Children = null;
                if (item.ParentId == 0 || !lookup.ContainsKey(item.ParentId)) roots.Add(item);
            }
            return roots;
        }

        public Category GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Category>("select * from cms_category where id=@id", new { id });
        }

        public Category GetBySlug(string channel, string slug)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Category>("select * from cms_category where channel=@channel and slug=@slug", new { channel, slug });
        }

        /// <summary>取某栏目及其全部子孙栏目 id（用于列表包含子栏目内容）</summary>
        public List<int> GetSelfAndDescendantIds(int categoryId)
        {
            var all = ListAll(null, 1);
            var result = new List<int> { categoryId };
            var queue = new Queue<int>();
            queue.Enqueue(categoryId);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var child in all.Where(x => x.ParentId == current))
                {
                    if (!result.Contains(child.Id))
                    {
                        result.Add(child.Id);
                        queue.Enqueue(child.Id);
                    }
                }
            }
            return result;
        }

        public int Insert(Category m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_category (parent_id, channel, name, slug, summary, cover, seo_title, seo_keywords, seo_description, sort_order, status, created_at, updated_at)
                      values (@ParentId, @Channel, @Name, @Slug, @Summary, @Cover, @SeoTitle, @SeoKeywords, @SeoDescription, @SortOrder, @Status, now(), now())
                      returning id",
                    new
                    {
                        m.ParentId, Channel = m.Channel ?? "article", Name = m.Name ?? "", Slug = m.Slug ?? "", Summary = m.Summary ?? "",
                        Cover = m.Cover ?? "", SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.SortOrder, m.Status
                    });
            }
        }

        public void Update(Category m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_category set parent_id=@ParentId, channel=@Channel, name=@Name, slug=@Slug, summary=@Summary, cover=@Cover,
                      seo_title=@SeoTitle, seo_keywords=@SeoKeywords, seo_description=@SeoDescription, sort_order=@SortOrder, status=@Status, updated_at=now()
                      where id=@Id",
                    new
                    {
                        m.Id, m.ParentId, Channel = m.Channel ?? "article", Name = m.Name ?? "", Slug = m.Slug ?? "", Summary = m.Summary ?? "",
                        Cover = m.Cover ?? "", SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.SortOrder, m.Status
                    });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_category where id=@id", new { id }) > 0;
        }

        public bool SlugExists(string channel, string slug, int excludeId = 0)
        {
            if (string.IsNullOrWhiteSpace(slug)) return false;
            using (var conn = _db.Open())
                return conn.ExecuteScalar<int>("select count(1) from cms_category where channel=@channel and slug=@slug and id<>@excludeId", new { channel, slug, excludeId }) > 0;
        }

        public int CountChildren(int id)
        {
            using (var conn = _db.Open())
                return conn.ExecuteScalar<int>("select count(1) from cms_category where parent_id=@id", new { id });
        }

        public int CountContent(string channel, int id)
        {
            using (var conn = _db.Open())
            {
                var table = channel == "product" ? "cms_product" : "cms_article";
                return conn.ExecuteScalar<int>("select count(1) from " + table + " where category_id=@id", new { id });
            }
        }
    }

    /// <summary>文章仓储</summary>
    public class ArticleRepository
    {
        private static readonly Dictionary<string, string> OrderMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "published_at desc", "a.is_top desc, a.published_at desc, a.id desc" },
            { "published_at asc", "a.published_at asc, a.id asc" },
            { "view_count desc", "a.view_count desc" },
            { "sort_order asc", "a.sort_order asc, a.id desc" },
            { "id desc", "a.id desc" },
            { "id asc", "a.id asc" }
        };

        private readonly CmsDb _db;
        public ArticleRepository(CmsDb db) { _db = db; }

        public static string ResolveOrder(string order)
        {
            string sql;
            if (!string.IsNullOrWhiteSpace(order) && OrderMap.TryGetValue(order.Trim(), out sql)) return sql;
            return OrderMap["published_at desc"];
        }

        public PageResult<Article> Query(List<int> categoryIds, string keyword, int? status, int? isRecommend, int? isTop,
            int? excludeId, string order, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (categoryIds != null && categoryIds.Count > 0)
            {
                where.Append(" and a.category_id = any(@categoryIds)");
                p.Add("categoryIds", categoryIds.ToArray());
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where.Append(" and (a.title ilike @kw or a.summary ilike @kw or a.tags ilike @kw)");
                p.Add("kw", "%" + keyword.Trim() + "%");
            }
            if (status.HasValue) { where.Append(" and a.status = @status"); p.Add("status", status.Value); }
            if (isRecommend.HasValue) { where.Append(" and a.is_recommend = @isRecommend"); p.Add("isRecommend", isRecommend.Value); }
            if (isTop.HasValue) { where.Append(" and a.is_top = @isTop"); p.Add("isTop", isTop.Value); }
            if (excludeId.HasValue) { where.Append(" and a.id <> @excludeId"); p.Add("excludeId", excludeId.Value); }

            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_article a" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var sql = @"select a.*, c.name as category_name from cms_article a
                            left join cms_category c on c.id = a.category_id" + where +
                          " order by " + ResolveOrder(order) + " limit @limit offset @offset";
                var rows = conn.Query<Article>(sql, p).ToList();
                return new PageResult<Article>(rows, total, page);
            }
        }

        public Article GetById(int id)
        {
            using (var conn = _db.Open())
            {
                return conn.QueryFirstOrDefault<Article>(
                    @"select a.*, c.name as category_name from cms_article a
                      left join cms_category c on c.id = a.category_id where a.id = @id", new { id });
            }
        }

        public int Insert(Article m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_article (category_id, title, subtitle, summary, cover, author, source, tags, content,
                        seo_title, seo_keywords, seo_description, is_top, is_recommend, status, sort_order, published_at, created_at, updated_at)
                      values (@CategoryId, @Title, @Subtitle, @Summary, @Cover, @Author, @Source, @Tags, @Content,
                        @SeoTitle, @SeoKeywords, @SeoDescription, @IsTop, @IsRecommend, @Status, @SortOrder, @PublishedAt, now(), now())
                      returning id",
                    new
                    {
                        m.CategoryId, Title = m.Title ?? "", Subtitle = m.Subtitle ?? "", Summary = m.Summary ?? "", Cover = m.Cover ?? "",
                        Author = m.Author ?? "", Source = m.Source ?? "", Tags = m.Tags ?? "", Content = m.Content ?? "",
                        SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.IsTop, m.IsRecommend, m.Status, m.SortOrder,
                        PublishedAt = m.PublishedAt == default(DateTime) ? DateTime.Now : m.PublishedAt
                    });
            }
        }

        public void Update(Article m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_article set category_id=@CategoryId, title=@Title, subtitle=@Subtitle, summary=@Summary, cover=@Cover,
                        author=@Author, source=@Source, tags=@Tags, content=@Content, seo_title=@SeoTitle, seo_keywords=@SeoKeywords,
                        seo_description=@SeoDescription, is_top=@IsTop, is_recommend=@IsRecommend, status=@Status, sort_order=@SortOrder,
                        published_at=@PublishedAt, updated_at=now()
                      where id=@Id",
                    new
                    {
                        m.Id, m.CategoryId, Title = m.Title ?? "", Subtitle = m.Subtitle ?? "", Summary = m.Summary ?? "", Cover = m.Cover ?? "",
                        Author = m.Author ?? "", Source = m.Source ?? "", Tags = m.Tags ?? "", Content = m.Content ?? "",
                        SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.IsTop, m.IsRecommend, m.Status, m.SortOrder,
                        PublishedAt = m.PublishedAt == default(DateTime) ? DateTime.Now : m.PublishedAt
                    });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_article where id=@id", new { id }) > 0;
        }

        public int DeleteBatch(int[] ids)
        {
            if (ids == null || ids.Length == 0) return 0;
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_article where id = any(@ids)", new { ids });
        }

        public void IncrementView(int id)
        {
            using (var conn = _db.Open())
                conn.Execute("update cms_article set view_count = view_count + 1 where id=@id", new { id });
        }
    }

    /// <summary>产品仓储</summary>
    public class ProductRepository
    {
        private static readonly Dictionary<string, string> OrderMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "sort_order asc", "p.sort_order asc, p.id asc" },
            { "created_at desc", "p.created_at desc, p.id desc" },
            { "id desc", "p.id desc" },
            { "view_count desc", "p.view_count desc" }
        };

        private readonly CmsDb _db;
        public ProductRepository(CmsDb db) { _db = db; }

        public static string ResolveOrder(string order)
        {
            string sql;
            if (!string.IsNullOrWhiteSpace(order) && OrderMap.TryGetValue(order.Trim(), out sql)) return sql;
            return OrderMap["sort_order asc"];
        }

        public PageResult<Product> Query(List<int> categoryIds, string keyword, int? status, int? isRecommend, int? excludeId, string order, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (categoryIds != null && categoryIds.Count > 0) { where.Append(" and p.category_id = any(@categoryIds)"); p.Add("categoryIds", categoryIds.ToArray()); }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where.Append(" and (p.name ilike @kw or p.model ilike @kw or p.summary ilike @kw)");
                p.Add("kw", "%" + keyword.Trim() + "%");
            }
            if (status.HasValue) { where.Append(" and p.status = @status"); p.Add("status", status.Value); }
            if (isRecommend.HasValue) { where.Append(" and p.is_recommend = @isRecommend"); p.Add("isRecommend", isRecommend.Value); }
            if (excludeId.HasValue) { where.Append(" and p.id <> @excludeId"); p.Add("excludeId", excludeId.Value); }

            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_product p" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var sql = @"select p.*, c.name as category_name from cms_product p
                            left join cms_category c on c.id = p.category_id" + where +
                          " order by " + ResolveOrder(order) + " limit @limit offset @offset";
                var rows = conn.Query<Product>(sql, p).ToList();
                return new PageResult<Product>(rows, total, page);
            }
        }

        public Product GetById(int id)
        {
            using (var conn = _db.Open())
            {
                return conn.QueryFirstOrDefault<Product>(
                    @"select p.*, c.name as category_name from cms_product p
                      left join cms_category c on c.id = p.category_id where p.id = @id", new { id });
            }
        }

        public int Insert(Product m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_product (category_id, name, model, price, summary, cover, images, params, content,
                        seo_title, seo_keywords, seo_description, is_recommend, status, sort_order, created_at, updated_at)
                      values (@CategoryId, @Name, @Model, @Price, @Summary, @Cover, cast(@Images as jsonb), cast(@Params as jsonb), @Content,
                        @SeoTitle, @SeoKeywords, @SeoDescription, @IsRecommend, @Status, @SortOrder, now(), now())
                      returning id",
                    new
                    {
                        m.CategoryId, Name = m.Name ?? "", Model = m.Model ?? "", Price = m.Price ?? "", Summary = m.Summary ?? "", Cover = m.Cover ?? "",
                        Images = string.IsNullOrWhiteSpace(m.Images) ? "[]" : m.Images,
                        Params = string.IsNullOrWhiteSpace(m.Params) ? "[]" : m.Params,
                        Content = m.Content ?? "", SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.IsRecommend, m.Status, m.SortOrder
                    });
            }
        }

        public void Update(Product m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_product set category_id=@CategoryId, name=@Name, model=@Model, price=@Price, summary=@Summary, cover=@Cover,
                        images=cast(@Images as jsonb), params=cast(@Params as jsonb), content=@Content, seo_title=@SeoTitle, seo_keywords=@SeoKeywords,
                        seo_description=@SeoDescription, is_recommend=@IsRecommend, status=@Status, sort_order=@SortOrder, updated_at=now()
                      where id=@Id",
                    new
                    {
                        m.Id, m.CategoryId, Name = m.Name ?? "", Model = m.Model ?? "", Price = m.Price ?? "", Summary = m.Summary ?? "", Cover = m.Cover ?? "",
                        Images = string.IsNullOrWhiteSpace(m.Images) ? "[]" : m.Images,
                        Params = string.IsNullOrWhiteSpace(m.Params) ? "[]" : m.Params,
                        Content = m.Content ?? "", SeoTitle = m.SeoTitle ?? "", SeoKeywords = m.SeoKeywords ?? "", SeoDescription = m.SeoDescription ?? "",
                        m.IsRecommend, m.Status, m.SortOrder
                    });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_product where id=@id", new { id }) > 0;
        }

        public int DeleteBatch(int[] ids)
        {
            if (ids == null || ids.Length == 0) return 0;
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_product where id = any(@ids)", new { ids });
        }

        public void IncrementView(int id)
        {
            using (var conn = _db.Open())
                conn.Execute("update cms_product set view_count = view_count + 1 where id=@id", new { id });
        }
    }
}
