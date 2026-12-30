using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dapper;

namespace Cms.Data
{
    /// <summary>Banner 仓储</summary>
    public class BannerRepository
    {
        private readonly CmsDb _db;
        public BannerRepository(CmsDb db) { _db = db; }

        public PageResult<Banner> Query(string groupCode, string keyword, int? status, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(groupCode)) { where.Append(" and group_code = @groupCode"); p.Add("groupCode", groupCode.Trim()); }
            if (!string.IsNullOrWhiteSpace(keyword)) { where.Append(" and (title ilike @kw or subtitle ilike @kw)"); p.Add("kw", "%" + keyword.Trim() + "%"); }
            if (status.HasValue) { where.Append(" and status = @status"); p.Add("status", status.Value); }
            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_banner" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var rows = conn.Query<Banner>("select * from cms_banner" + where + " order by sort_order asc, id desc limit @limit offset @offset", p).ToList();
                return new PageResult<Banner>(rows, total, page);
            }
        }

        /// <summary>前台生效中的 Banner（含投放时间判断）</summary>
        public List<Banner> ListActive(string groupCode = null, int limit = 10)
        {
            using (var conn = _db.Open())
            {
                var sql = @"select * from cms_banner
                            where status = 1
                              and (start_at is null or start_at <= now())
                              and (end_at is null or end_at >= now())";
                if (!string.IsNullOrWhiteSpace(groupCode)) sql += " and group_code = @groupCode";
                sql += " order by sort_order asc, id asc limit @limit";
                return conn.Query<Banner>(sql, new { groupCode, limit }).ToList();
            }
        }

        public Banner GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Banner>("select * from cms_banner where id=@id", new { id });
        }

        public int Insert(Banner m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_banner (group_code, title, subtitle, image, link_url, target, sort_order, status, start_at, end_at, created_at, updated_at)
                      values (@GroupCode, @Title, @Subtitle, @Image, @LinkUrl, @Target, @SortOrder, @Status, @StartAt, @EndAt, now(), now())
                      returning id",
                    new
                    {
                        GroupCode = string.IsNullOrWhiteSpace(m.GroupCode) ? "home" : m.GroupCode.Trim(),
                        Title = m.Title ?? "", Subtitle = m.Subtitle ?? "", Image = m.Image ?? "", LinkUrl = m.LinkUrl ?? "",
                        Target = string.IsNullOrWhiteSpace(m.Target) ? "_self" : m.Target, m.SortOrder, m.Status, m.StartAt, m.EndAt
                    });
            }
        }

        public void Update(Banner m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_banner set group_code=@GroupCode, title=@Title, subtitle=@Subtitle, image=@Image, link_url=@LinkUrl, target=@Target,
                        sort_order=@SortOrder, status=@Status, start_at=@StartAt, end_at=@EndAt, updated_at=now() where id=@Id",
                    new
                    {
                        m.Id, GroupCode = string.IsNullOrWhiteSpace(m.GroupCode) ? "home" : m.GroupCode.Trim(),
                        Title = m.Title ?? "", Subtitle = m.Subtitle ?? "", Image = m.Image ?? "", LinkUrl = m.LinkUrl ?? "",
                        Target = string.IsNullOrWhiteSpace(m.Target) ? "_self" : m.Target, m.SortOrder, m.Status, m.StartAt, m.EndAt
                    });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_banner where id=@id", new { id }) > 0;
        }
    }

    /// <summary>友情链接仓储</summary>
    public class LinkRepository
    {
        private readonly CmsDb _db;
        public LinkRepository(CmsDb db) { _db = db; }

        public PageResult<Link> Query(string keyword, int? status, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(keyword)) { where.Append(" and (name ilike @kw or url ilike @kw)"); p.Add("kw", "%" + keyword.Trim() + "%"); }
            if (status.HasValue) { where.Append(" and status = @status"); p.Add("status", status.Value); }
            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_link" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var rows = conn.Query<Link>("select * from cms_link" + where + " order by sort_order asc, id desc limit @limit offset @offset", p).ToList();
                return new PageResult<Link>(rows, total, page);
            }
        }

        public List<Link> ListActive(int limit = 50)
        {
            using (var conn = _db.Open())
                return conn.Query<Link>("select * from cms_link where status = 1 order by sort_order asc, id asc limit @limit", new { limit }).ToList();
        }

        public Link GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Link>("select * from cms_link where id=@id", new { id });
        }

        public int Insert(Link m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_link (name, url, logo, description, sort_order, status, created_at, updated_at)
                      values (@Name, @Url, @Logo, @Description, @SortOrder, @Status, now(), now()) returning id",
                    new { Name = m.Name ?? "", Url = m.Url ?? "", Logo = m.Logo ?? "", Description = m.Description ?? "", m.SortOrder, m.Status });
            }
        }

        public void Update(Link m)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_link set name=@Name, url=@Url, logo=@Logo, description=@Description, sort_order=@SortOrder, status=@Status, updated_at=now() where id=@Id",
                    new { m.Id, Name = m.Name ?? "", Url = m.Url ?? "", Logo = m.Logo ?? "", Description = m.Description ?? "", m.SortOrder, m.Status });
            }
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_link where id=@id", new { id }) > 0;
        }
    }

    /// <summary>留言仓储</summary>
    public class MessageRepository
    {
        private readonly CmsDb _db;
        public MessageRepository(CmsDb db) { _db = db; }

        public PageResult<Message> Query(string keyword, int? status, PageQuery page)
        {
            var where = new StringBuilder(" where 1=1");
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where.Append(" and (name ilike @kw or phone ilike @kw or company ilike @kw or subject ilike @kw or content ilike @kw)");
                p.Add("kw", "%" + keyword.Trim() + "%");
            }
            if (status.HasValue) { where.Append(" and status = @status"); p.Add("status", status.Value); }
            using (var conn = _db.Open())
            {
                var total = conn.ExecuteScalar<int>("select count(1) from cms_message" + where, p);
                p.Add("limit", page.Limit);
                p.Add("offset", page.Offset);
                var rows = conn.Query<Message>("select * from cms_message" + where + " order by created_at desc, id desc limit @limit offset @offset", p).ToList();
                return new PageResult<Message>(rows, total, page);
            }
        }

        public Message GetById(int id)
        {
            using (var conn = _db.Open())
                return conn.QueryFirstOrDefault<Message>("select * from cms_message where id=@id", new { id });
        }

        public int Insert(Message m)
        {
            using (var conn = _db.Open())
            {
                return conn.ExecuteScalar<int>(
                    @"insert into cms_message (name, phone, email, company, subject, content, ip, user_agent, status, created_at)
                      values (@Name, @Phone, @Email, @Company, @Subject, @Content, @Ip, @UserAgent, 0, now()) returning id",
                    new
                    {
                        Name = m.Name ?? "", Phone = m.Phone ?? "", Email = m.Email ?? "", Company = m.Company ?? "",
                        Subject = m.Subject ?? "", Content = m.Content ?? "", Ip = m.Ip ?? "", UserAgent = m.UserAgent ?? ""
                    });
            }
        }

        public void UpdateReply(int id, string reply, int status)
        {
            using (var conn = _db.Open())
            {
                conn.Execute(
                    @"update cms_message set reply=@reply, status=@status,
                      replied_at = case when @reply <> '' then now() else replied_at end where id=@id",
                    new { id, reply = reply ?? "", status });
            }
        }

        public void UpdateStatus(int id, int status)
        {
            using (var conn = _db.Open())
                conn.Execute("update cms_message set status=@status where id=@id", new { id, status });
        }

        public bool Delete(int id)
        {
            using (var conn = _db.Open())
                return conn.Execute("delete from cms_message where id=@id", new { id }) > 0;
        }

        public int CountUnread()
        {
            using (var conn = _db.Open())
                return conn.ExecuteScalar<int>("select count(1) from cms_message where status = 0");
        }
    }
}
