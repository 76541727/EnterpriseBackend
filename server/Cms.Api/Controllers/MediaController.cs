using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>媒体库 / 上传记录：列表查询、删除（同时清理磁盘文件）</summary>
    [CmsAuthorize, RoutePrefix("api/media")]
    public class MediaController : CmsControllerBase
    {
        private static readonly string[] ImageExts = { "jpg", "jpeg", "png", "gif", "webp", "svg", "ico", "bmp" };
        private static readonly string[] DocExts = { "pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt", "csv", "zip", "rar" };

        /// <summary>上传记录分页列表</summary>
        /// <param name="keyword">文件名 / 扩展名关键词</param>
        /// <param name="type">image（图片）/ doc（文档）/ other（其他），留空为全部</param>
        [HttpGet, Route("")]
        public ApiResult List()
        {
            var keyword = Qs("keyword");
            var type = Qs("type").Trim().ToLowerInvariant();
            string[] exts = null;
            string[] notExts = null;
            if (type == "image") exts = ImageExts;
            else if (type == "doc") exts = DocExts;
            else if (type == "other") notExts = ImageExts.Concat(DocExts).ToArray();

            var page = S.Uploads.Query(keyword, exts, notExts, GetPageQuery());
            return Ok(page);
        }

        /// <summary>删除单条上传记录并删除磁盘文件</summary>
        [HttpDelete, Route("{id:int}")]
        public ApiResult Delete(int id)
        {
            var record = S.Uploads.GetById(id);
            if (record == null) return ApiResult.Fail(ApiResult.NotFoundCode, "记录不存在");
            S.Uploads.Delete(id);
            DeletePhysicalFile(record.Url);
            return Ok(new { id });
        }

        public class IdsInput
        {
            public List<int> Ids { get; set; }
        }

        /// <summary>批量删除</summary>
        [HttpPost, Route("batch-delete")]
        public ApiResult BatchDelete(IdsInput input)
        {
            var ids = (input != null && input.Ids != null) ? input.Ids.Distinct().ToList() : new List<int>();
            if (ids.Count == 0) return Ok(new { count = 0 });
            var deleted = 0;
            foreach (var id in ids)
            {
                var record = S.Uploads.GetById(id);
                if (record == null) continue;
                if (S.Uploads.Delete(id)) deleted++;
                DeletePhysicalFile(record.Url);
            }
            return Ok(new { count = deleted });
        }

        /// <summary>把 /uploads/... 映射回磁盘路径，校验越界后删除</summary>
        private void DeletePhysicalFile(string url)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(url)) return;
                var rel = url;
                if (rel.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)) rel = rel.Substring("/uploads/".Length);
                else if (rel.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)) rel = rel.Substring("uploads/".Length);
                else return;
                rel = rel.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                if (rel.IndexOf("..", StringComparison.Ordinal) >= 0) return;

                var root = Path.GetFullPath(S.UploadPath);
                var full = Path.GetFullPath(Path.Combine(root, rel));
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return;
                if (File.Exists(full)) File.Delete(full);
            }
            catch (Exception)
            {
                // 文件删除失败不影响记录删除结果
            }
        }
    }
}
