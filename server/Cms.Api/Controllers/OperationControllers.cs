using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>Banner 广告图管理</summary>
    [CmsAuthorize, RoutePrefix("api/banners")]
    public class BannerController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            return Ok(S.Banners.Query(Qs("groupCode"), Qs("keyword"), QsIntNull("status"), GetPageQuery()));
        }

        /// <summary>已使用的广告位分组（下拉选择）</summary>
        [HttpGet, Route("groups")]
        public ApiResult Groups()
        {
            var groups = S.Banners.Query(null, null, null, new PageQuery(1, 200)).Records
                .Select(x => x.GroupCode).Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x).ToList();
            return Ok(groups);
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var banner = S.Banners.GetById(id);
            if (banner == null) throw ApiException.NotFound("Banner 不存在");
            return Ok(banner);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] Banner input)
        {
            Validate(input);
            var id = S.Banners.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] Banner input)
        {
            if (S.Banners.GetById(id) == null) throw ApiException.NotFound("Banner 不存在");
            Validate(input);
            input.Id = id;
            S.Banners.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Banners.Delete(id)) throw ApiException.NotFound("Banner 不存在");
            return Ok(new { id });
        }

        private static void Validate(Banner input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Image)) throw ApiException.Param("请上传 Banner 图片");
            if (input.StartAt.HasValue && input.EndAt.HasValue && input.EndAt.Value < input.StartAt.Value)
                throw ApiException.Param("结束时间不能早于开始时间");
            if (input.Status != 0 && input.Status != 1) input.Status = 1;
            if (input.Target != "_blank") input.Target = "_self";
        }
    }

    /// <summary>友情链接管理</summary>
    [CmsAuthorize, RoutePrefix("api/links")]
    public class LinkController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            return Ok(S.Links.Query(Qs("keyword"), QsIntNull("status"), GetPageQuery()));
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var link = S.Links.GetById(id);
            if (link == null) throw ApiException.NotFound("友情链接不存在");
            return Ok(link);
        }

        [HttpPost, Route("")]
        public ApiResult Create([FromBody] Link input)
        {
            Validate(input);
            var id = S.Links.Insert(input);
            return Ok(new { id });
        }

        [HttpPut, Route("{id:int}")]
        public ApiResult Update(int id, [FromBody] Link input)
        {
            if (S.Links.GetById(id) == null) throw ApiException.NotFound("友情链接不存在");
            Validate(input);
            input.Id = id;
            S.Links.Update(input);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Links.Delete(id)) throw ApiException.NotFound("友情链接不存在");
            return Ok(new { id });
        }

        private static void Validate(Link input)
        {
            if (input == null) throw ApiException.Param("参数不能为空");
            if (string.IsNullOrWhiteSpace(input.Name)) throw ApiException.Param("请填写链接名称");
            if (string.IsNullOrWhiteSpace(input.Url)) throw ApiException.Param("请填写链接地址");
            Uri uri;
            if (!Uri.TryCreate(input.Url.Trim(), UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
                throw ApiException.Param("链接地址必须以 http:// 或 https:// 开头");
            if (input.Status != 0 && input.Status != 1) input.Status = 1;
        }
    }

    /// <summary>留言板管理</summary>
    [CmsAuthorize, RoutePrefix("api/messages")]
    public class MessageController : CmsControllerBase
    {
        [HttpGet, Route("")]
        public ApiResult List()
        {
            return Ok(S.Messages.Query(Qs("keyword"), QsIntNull("status"), GetPageQuery()));
        }

        [HttpGet, Route("unread-count")]
        public ApiResult UnreadCount()
        {
            return Ok(new { count = S.Messages.CountUnread() });
        }

        [HttpGet, Route("{id:int}")]
        public ApiResult Get(int id)
        {
            var message = S.Messages.GetById(id);
            if (message == null) throw ApiException.NotFound("留言不存在");
            return Ok(message);
        }

        public class ReplyInput
        {
            public string Reply { get; set; }
        }

        [HttpPut, Route("{id:int}/reply")]
        public ApiResult Reply(int id, [FromBody] ReplyInput input)
        {
            if (S.Messages.GetById(id) == null) throw ApiException.NotFound("留言不存在");
            S.Messages.UpdateReply(id, input == null ? "" : input.Reply, 1);
            return Ok(new { id });
        }

        public class StatusInput
        {
            public int Status { get; set; }
        }

        [HttpPut, Route("{id:int}/status")]
        public ApiResult SetStatus(int id, [FromBody] StatusInput input)
        {
            if (S.Messages.GetById(id) == null) throw ApiException.NotFound("留言不存在");
            S.Messages.UpdateStatus(id, input != null && input.Status == 1 ? 1 : 0);
            return Ok(new { id });
        }

        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            if (!S.Messages.Delete(id)) throw ApiException.NotFound("留言不存在");
            return Ok(new { id });
        }
    }

    /// <summary>前台公开接口（无需登录）</summary>
    [RoutePrefix("api/portal")]
    public class PortalController : CmsControllerBase
    {
        private static readonly ConcurrentDictionary<string, DateTime> LastSubmit = new ConcurrentDictionary<string, DateTime>();

        public class MessageInput
        {
            public string Name { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string Company { get; set; }
            public string Subject { get; set; }
            public string Content { get; set; }
        }

        /// <summary>前台留言板提交（{cms:messageform/} 表单调用）</summary>
        [HttpPost, Route("message")]
        public ApiResult SubmitMessage([FromBody] MessageInput input)
        {
            if (input == null) return ApiResult.Fail(ApiResult.ParamErrorCode, "请填写留言信息");
            var name = (input.Name ?? "").Trim();
            var content = (input.Content ?? "").Trim();
            if (name.Length == 0) return ApiResult.Fail(ApiResult.ParamErrorCode, "请填写您的姓名");
            if (name.Length > 50) return ApiResult.Fail(ApiResult.ParamErrorCode, "姓名不能超过 50 个字");
            if (content.Length < 2) return ApiResult.Fail(ApiResult.ParamErrorCode, "请填写留言内容");
            if (content.Length > 2000) return ApiResult.Fail(ApiResult.ParamErrorCode, "留言内容不能超过 2000 个字");

            var phone = (input.Phone ?? "").Trim();
            if (phone.Length > 30) return ApiResult.Fail(ApiResult.ParamErrorCode, "联系电话格式不正确");
            var email = (input.Email ?? "").Trim();
            if (email.Length > 0 && (email.Length > 100 || email.IndexOf('@') <= 0))
                return ApiResult.Fail(ApiResult.ParamErrorCode, "邮箱格式不正确");

            // 简易防刷：同一 IP 10 秒内只能提交一次
            var ip = ClientIp ?? "";
            DateTime last;
            if (LastSubmit.TryGetValue(ip, out last) && (DateTime.UtcNow - last).TotalSeconds < 10)
                return ApiResult.Fail("4001", "提交过于频繁，请稍后再试");
            LastSubmit[ip] = DateTime.UtcNow;

            var id = S.Messages.Insert(new Message
            {
                Name = name,
                Phone = phone,
                Email = email,
                Company = (input.Company ?? "").Trim().Truncate(100),
                Subject = (input.Subject ?? "").Trim().Truncate(200),
                Content = content,
                Ip = ip,
                UserAgent = UserAgent
            });
            return Ok(new { id });
        }
    }
}
