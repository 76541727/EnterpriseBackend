using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using Dapper;

namespace Cms.Data
{
    /// <summary>管理员仓储</summary>
    public class AdminRepository
    {
        private readonly CmsDb _db;
        public AdminRepository(CmsDb db) { _db = db; }

        public Admin GetByUsername(string username)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Admin>("select * from cms_admin where username=@username", new { username });
        }

        public Admin GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Admin>("select * from cms_admin where id=@id", new { id });
        }

        public void UpdateLogin(int id, string ip)
        {
            using (var conn = _db.Open())
                conn.Execute("update cms_admin set last_login_at=now(), last_login_ip=@ip where id=@id", new { id, ip = ip ?? "" });
        }

        public void UpdatePassword(int id, string passwordHash)
        {
            using (var conn = _db.Open())
                conn.Execute("update cms_admin set password_hash=@passwordHash, updated_at=now() where id=@id", new { id, passwordHash });
        }
    }

    /// <summary>网站设置仓储</summary>
    public class SettingRepository
    {
        private readonly CmsDb _db;
        public SettingRepository(CmsDb db) { _db = db; }

        public List<SiteSetting> ListAll()
        {
            using (var conn = _db.Open())
                return conn.Query<SiteSetting>("select * from cms_site_setting order by setting_group asc, setting_key asc").ToList();
        }

        public Dictionary<string, string> GetDict()
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var conn = _db.Open())
            {
                var rows = conn.Query<SiteSetting>("select * from cms_site_setting");
                foreach (var row in rows) dict[row.SettingKey] = row.SettingValue ?? "";
            }
            return dict;
        }

        public string GetValue(string key)
        {
            using (var conn = _db.Open())
                return conn.ExecuteScalar<string>("select setting_value from cms_site_setting where setting_key=@key", new { key }) ?? "";
        }

        /// <summary>批量保存：已存在的 key 只更新值，新 key 自动新增</summary>
        public void SaveBatch(IEnumerable<SiteSetting> settings)
        {
            using (var conn = _db.Open())
            using (var tx = conn.BeginTransaction())
            {
                foreach (var s in settings)
                {
                    if (string.IsNullOrWhiteSpace(s.SettingKey)) continue;
                    conn.Execute(
                        @"insert into cms_site_setting (setting_key, setting_value, setting_group, remark, updated_at)
                          values (@SettingKey, @SettingValue, @SettingGroup, @Remark, now())
                          on conflict (setting_key) do update set setting_value = excluded.setting_value, updated_at = now()",
                        new
                        {
                            SettingKey = s.SettingKey.Trim(),
                            SettingValue = s.SettingValue ?? "",
                            SettingGroup = string.IsNullOrWhiteSpace(s.SettingGroup) ? "basic" : s.SettingGroup.Trim(),
                            Remark = s.Remark ?? ""
                        }, tx);
                }
                tx.Commit();
            }
        }
    }

    /// <summary>模板仓储</summary>
    public class TemplateRepository
    {
        private readonly CmsDb _db;
        public TemplateRepository(CmsDb db) { _db = db; }

        public List<TemplateEntity> ListAll()
        {
            using (var conn = _db.Open())
                return conn.Query<TemplateEntity>(
                    @"select id, code, name, file_name, description, status, created_at, updated_at,
                             length(content) as content_length from cms_template order by id asc").ToList();
        }

        public TemplateEntity GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<TemplateEntity>("select * from cms_template where id=@id", new { id });
        }

        public TemplateEntity GetByCode(string code)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<TemplateEntity>("select * from cms_template where code=@code and status=1", new { code });
        }

        public int Insert(TemplateEntity m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_template (code, name, file_name, description, content, status, created_at, updated_at)
                      values (@Code, @Name, @FileName, @Description, @Content, @Status, now(), now()) returning id",
                    new { Code = (m.Code ?? "").Trim(), Name = m.Name ?? "", FileName = m.FileName ?? "", Description = m.Description ?? "", Content = m.Content ?? "", m.Status });
            }
        }

        public void Update(TemplateEntity m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_template set name=@Name, file_name=@FileName, description=@Description, content=@Content, status=@Status, updated_at=now() where id=@Id",
                    new { m.Id, Name = m.Name ?? "", FileName = m.FileName ?? "", Description = m.Description ?? "", Content = m.Content ?? "", m.Status });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_template where id=@id", new { id }) > 0;
        }

        public bool CodeExists(string code, int excludeId = 0)
        {
            using (var conn = _db.Open())
                return conn.ExecuteScalar<int>("select count(1) from cms_template where code=@code and id<>@excludeId", new { code, excludeId }) > 0;
        }
    }

    /// <summary>上传记录仓储</summary>
    public class UploadRepository
    {
        private readonly CmsDb _db;
        public UploadRepository(CmsDb db) { _db = db; }

        public int Insert(UploadRecord m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_upload (file_name, original_name, ext, mime, size_bytes, url, created_at)
                      values (@FileName, @OriginalName, @Ext, @Mime, @SizeBytes, @Url, now()) returning id",
                    new { FileName = m.FileName ?? "", OriginalName = m.OriginalName ?? "", Ext = m.Ext ?? "", Mime = m.Mime ?? "", m.SizeBytes, Url = m.Url ?? "" });
            }
        }

        public PageResult<UploadRecord> Query(string keyword, string[] exts, string[] notExts, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where.Append(" and (original_name ilike @kw or file_name ilike @kw or ext = lower(@kwtrim))");
                p.Add("kw", "%" + keyword.Trim() + "%");
                p.Add("kwtrim", keyword.Trim());
            }
            if (exts != null && exts.Length > 0)
            {
                where.Append(" and ext = any(@exts)");
                p.Add("exts", exts);
            }
            if (notExts != null && notExts.Length > 0)
            {
                where.Append(" and not (ext = any(@notExts))");
                p.Add("notExts", notExts);
            }
            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_upload" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var rows = conn.Query<UploadRecord>("select * from cms_upload" + where + " order by id desc limit @limit offset @offset", p).ToList();
                return new PageResult<UploadRecord>(rows, total, page);
            }
        }

        public UploadRecord GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<UploadRecord>("select * from cms_upload where id=@id", new { id });
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_upload where id=@id", new { id }) > 0;
        }
    }

    /// <summary>仪表盘统计</summary>
    public class DashboardSummary
    {
        public int ArticleCount { get; set; }
        public int ArticlePublishedCount { get; set; }
        public int ProductCount { get; set; }
        public int CategoryCount { get; set; }
        public int SinglePageCount { get; set; }
        public int BannerCount { get; set; }
        public int LinkCount { get; set; }
        public int TemplateCount { get; set; }
        public int MessageCount { get; set; }
        public int MessageUnreadCount { get; set; }
        public int TotalViewCount { get; set; }
        public List<Message> RecentMessages { get; set; }
        public List<Article> RecentArticles { get; set; }
    }

    public class DashboardRepository
    {
        private readonly CmsDb _db;
        public DashboardRepository(CmsDb db) { _db = db; }

        public DashboardSummary GetSummary()
        {
            using (var conn = _db.Open())
            {
                var summary = conn.QueryFirst<DashboardSummary>(
                    @"select
                        (select count(1) from cms_article) as article_count,
                        (select count(1) from cms_article where status = 1) as article_published_count,
                        (select count(1) from cms_product) as product_count,
                        (select count(1) from cms_category) as category_count,
                        (select count(1) from cms_single_page) as single_page_count,
                        (select count(1) from cms_banner) as banner_count,
                        (select count(1) from cms_link) as link_count,
                        (select count(1) from cms_template) as template_count,
                        (select count(1) from cms_message) as message_count,
                        (select count(1) from cms_message where status = 0) as message_unread_count,
                        (select coalesce(sum(view_count), 0) from cms_article) as total_view_count");
                summary.RecentMessages = conn.Query<Message>("select * from cms_message order by created_at desc, id desc limit 5").ToList();
                summary.RecentArticles = conn.Query<Article>(
                    @"select a.id, a.title, a.status, a.category_id, a.published_at, a.view_count, c.name as category_name
                      from cms_article a left join cms_category c on c.id = a.category_id
                      order by a.id desc limit 5").ToList();
                return summary;
            }
        }
    }
}
