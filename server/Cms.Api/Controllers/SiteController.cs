using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>仪表盘</summary>
    [CmsAuthorize, RoutePrefix("api/dashboard")]
    public class DashboardController : CmsControllerBase
    {
        [HttpGet, Route("summary")]
        public ApiResult Summary()
        {
            return Ok(S.Dashboard.GetSummary());
        }
    }

    /// <summary>网站设置（网站名称、Logo、统计代码、备案号、SEO 等）</summary>
    [CmsAuthorize, RoutePrefix("api/site")]
    public class SiteController : CmsControllerBase
    {
        /// <summary>全部设置项（含分组与备注，后台按分组渲染表单）</summary>
        [HttpGet, Route("settings")]
        public ApiResult GetSettings()
        {
            return Ok(S.Settings.ListAll());
        }

        public class SaveSettingsInput
        {
            public List<SiteSetting> Items { get; set; }
        }

        /// <summary>批量保存设置（只更新已存在 key 的值，新 key 会自动创建）</summary>
        [HttpPut, Route("settings")]
        public ApiResult SaveSettings([FromBody] SaveSettingsInput input)
        {
            if (input == null || input.Items == null || input.Items.Count == 0)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "没有需要保存的设置项");

            var list = input.Items.Where(x => x != null && !string.IsNullOrWhiteSpace(x.SettingKey)).ToList();
            foreach (var item in list) item.SettingKey = item.SettingKey.Trim();

            // 新 key 必须带分组，避免产生无分组设置项
            var existing = S.Settings.ListAll().Select(x => x.SettingKey).ToList();
            foreach (var item in list.Where(x => !existing.Contains(x.SettingKey)))
            {
                if (string.IsNullOrWhiteSpace(item.SettingGroup)) item.SettingGroup = "basic";
            }
            S.Settings.SaveBatch(list);
            return Ok(new { count = list.Count });
        }
    }

    /// <summary>上传（Logo、封面图、Banner、产品图等）</summary>
    [CmsAuthorize, RoutePrefix("api/upload")]
    public class UploadController : CmsControllerBase
    {
        [HttpPost, Route("")]
        public System.Threading.Tasks.Task<ApiResult> Upload()
        {
            return UploadCore();
        }

        private async System.Threading.Tasks.Task<ApiResult> UploadCore()
        {
            if (!Request.Content.IsMimeMultipartContent())
                return ApiResult.Fail(ApiResult.ParamErrorCode, "请使用 multipart/form-data 上传文件");

            var provider = new MultipartMemoryStreamProvider();
            try
            {
                await Request.Content.ReadAsMultipartAsync(provider);
            }
            catch (Exception)
            {
                return ApiResult.Fail(ApiResult.ParamErrorCode, "文件上传失败，请重试");
            }

            var file = provider.Contents.FirstOrDefault(c => c.Headers.ContentDisposition != null &&
                (c.Headers.ContentDisposition.FileName != null || c.Headers.ContentDisposition.FileNameStar != null));
            if (file == null || file.Headers.ContentDisposition.FileName == null && file.Headers.ContentDisposition.FileNameStar == null)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "未找到上传的文件");

            var fileName = file.Headers.ContentDisposition.FileName ?? file.Headers.ContentDisposition.FileNameStar ?? "";
            var originalName = fileName.Trim('"');
            if (originalName.IndexOf('\\') >= 0 || originalName.IndexOf('/') >= 0)
                originalName = System.IO.Path.GetFileName(originalName.Replace('\\', '/'));

            var ext = (System.IO.Path.GetExtension(originalName) ?? "").TrimStart('.').ToLowerInvariant();
            var allowed = S.Config.GetList("upload:allowedExtensions");
            if (allowed.Count > 0 && !allowed.Contains(ext))
                return ApiResult.Fail(ApiResult.ParamErrorCode, "不支持的文件类型：" + ext + "，仅允许 " + string.Join("/", allowed));

            var maxSizeMb = S.Config.GetInt("upload:maxSizeMB", 10);
            var bytes = await file.ReadAsByteArrayAsync();
            if (bytes.Length == 0)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "文件内容为空");
            if (bytes.Length > maxSizeMb * 1024L * 1024L)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "文件大小不能超过 " + maxSizeMb + "MB");

            var folder = DateTime.Now.ToString("yyyyMM");
            var dir = System.IO.Path.Combine(S.UploadPath, folder);
            System.IO.Directory.CreateDirectory(dir);

            var storedName = Guid.NewGuid().ToString("N") + (ext.Length > 0 ? "." + ext : "");
            var physicalPath = System.IO.Path.Combine(dir, storedName);
            System.IO.File.WriteAllBytes(physicalPath, bytes);

            var record = new UploadRecord
            {
                FileName = storedName,
                OriginalName = originalName.Truncate(250),
                Ext = ext,
                Mime = file.Headers.ContentType != null ? (file.Headers.ContentType.MediaType ?? "") : "",
                SizeBytes = bytes.Length,
                Url = "/uploads/" + folder + "/" + storedName
            };
            var id = S.Uploads.Insert(record);
            record.Id = id;
            return Ok(S.Uploads.GetById(id) ?? record);
        }
    }
}
