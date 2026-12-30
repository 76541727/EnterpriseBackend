using System.Web.Http;
using Microsoft.Owin;
using Microsoft.Owin.Cors;
using Microsoft.Owin.FileSystems;
using Microsoft.Owin.StaticFiles;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Owin;

namespace Cms.Api
{
    /// <summary>
    /// OWIN 管线：
    ///   CORS → /uploads 静态文件 → 前台页面渲染中间件 → Web API（/api/*）
    /// </summary>
    public class Startup
    {
        public static void Build(IAppBuilder app, AppServices services)
        {
            app.UseCors(CorsOptions.AllowAll);

            // 上传文件（/uploads 映射到 wwwroot/uploads）
            app.UseStaticFiles(new StaticFileOptions
            {
                RequestPath = new PathString("/uploads"),
                FileSystem = new PhysicalFileSystem(services.UploadPath),
                ServeUnknownFileTypes = true,
                DefaultContentType = "application/octet-stream"
            });

            // 前台站点：非 /api、非 /uploads 的 GET 请求，用 CMS 模板渲染 HTML
            app.Use<FrontSiteMiddleware>(services);

            // Web API
            app.UseWebApi(CreateHttpConfiguration());
        }

        private static HttpConfiguration CreateHttpConfiguration()
        {
            var config = new HttpConfiguration();
            config.MapHttpAttributeRoutes();
            config.IncludeErrorDetailPolicy = IncludeErrorDetailPolicy.Always;

            config.Filters.Add(new ExceptionHandlingAttribute());
            config.Filters.Add(new ValidateModelAttribute());

            var json = config.Formatters.JsonFormatter;
            json.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
            json.SerializerSettings.DateFormatString = "yyyy-MM-dd HH:mm:ss";
            json.SerializerSettings.NullValueHandling = NullValueHandling.Include;
            config.Formatters.Remove(config.Formatters.XmlFormatter);
            return config;
        }
    }
}
