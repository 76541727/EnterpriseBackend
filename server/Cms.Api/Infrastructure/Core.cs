using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Web.Http;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Cms.Data;
using Cms.Templates;
using Microsoft.Owin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cms.Api
{
    /// <summary>极简 JSON 配置读取（appsettings.json），路径使用 "a:b:c" 冒号分隔</summary>
    public class AppConfig
    {
        private readonly JObject _root;

        private AppConfig(JObject root) { _root = root; }

        public static AppConfig Load(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("找不到配置文件: " + filePath);
            return new AppConfig(JObject.Parse(File.ReadAllText(filePath, Encoding.UTF8)));
        }

        public string Get(string path, string defaultValue = "")
        {
            var token = _root.SelectToken(path.Replace(':', '.'));
            if (token == null || token.Type == JTokenType.Null) return defaultValue;
            return token.Type == JTokenType.String ? (string)token : token.ToString(Formatting.None);
        }

        public int GetInt(string path, int defaultValue)
        {
            int value;
            return int.TryParse(Get(path, ""), out value) ? value : defaultValue;
        }

        public List<string> GetList(string path)
        {
            var result = new List<string>();
            var token = _root.SelectToken(path.Replace(':', '.'));
            if (token is JArray)
            {
                foreach (var item in (JArray)token) result.Add(item.ToString());
            }
            return result;
        }
    }

    /// <summary>应用级单例服务容器（OWIN 自宿主下集中初始化）</summary>
    public class AppServices
    {
        public static AppServices Instance;

        public AppConfig Config { get; private set; }
        public CmsDb Db { get; private set; }
        public TokenService Tokens { get; private set; }
        public PasswordHasher Hasher { get; private set; }
        public string WebRootPath { get; private set; }
        public string UploadPath { get; private set; }

        private SettingRepository _settings;
        private SinglePageRepository _singlePages;
        private CategoryRepository _categories;
        private ArticleRepository _articles;
        private ProductRepository _products;
        private BannerRepository _banners;
        private LinkRepository _links;
        private MessageRepository _messages;
        private TemplateRepository _templates;
        private UploadRepository _uploads;
        private AdminRepository _admins;
        private DashboardRepository _dashboard;
        private TemplateEngine _engine;
        private TemplatePreviewService _preview;

        public SettingRepository Settings { get { return _settings ?? (_settings = new SettingRepository(Db)); } }
        public SinglePageRepository SinglePages { get { return _singlePages ?? (_singlePages = new SinglePageRepository(Db)); } }
        public CategoryRepository Categories { get { return _categories ?? (_categories = new CategoryRepository(Db)); } }
        public ArticleRepository Articles { get { return _articles ?? (_articles = new ArticleRepository(Db)); } }
        public ProductRepository Products { get { return _products ?? (_products = new ProductRepository(Db)); } }
        public BannerRepository Banners { get { return _banners ?? (_banners = new BannerRepository(Db)); } }
        public LinkRepository Links { get { return _links ?? (_links = new LinkRepository(Db)); } }
        public MessageRepository Messages { get { return _messages ?? (_messages = new MessageRepository(Db)); } }
        public TemplateRepository Templates { get { return _templates ?? (_templates = new TemplateRepository(Db)); } }
        public UploadRepository Uploads { get { return _uploads ?? (_uploads = new UploadRepository(Db)); } }
        public AdminRepository Admins { get { return _admins ?? (_admins = new AdminRepository(Db)); } }
        public DashboardRepository Dashboard { get { return _dashboard ?? (_dashboard = new DashboardRepository(Db)); } }
        public TemplateEngine Engine { get { return _engine ?? (_engine = new TemplateEngine(this)); } }
        public TemplatePreviewService Preview { get { return _preview ?? (_preview = new TemplatePreviewService(this)); } }

        public static AppServices Create(AppConfig config, string webRootPath)
        {
            var services = new AppServices
            {
                Config = config,
                Db = new CmsDb(config.Get("database:connectionString")),
                Hasher = new PasswordHasher(),
                WebRootPath = webRootPath,
                UploadPath = Path.Combine(webRootPath, "uploads")
            };
            services.Tokens = new TokenService(
                config.Get("auth:secret"),
                config.GetInt("auth:tokenExpireMinutes", 120),
                config.GetInt("auth:refreshTokenExpireMinutes", 10080));
            Directory.CreateDirectory(services.UploadPath);
            return services;
        }
    }

    /// <summary>统一响应信封：{ code, msg, data }，code = "0000" 表示成功</summary>
    public class ApiResult
    {
        public string Code { get; set; }
        public string Msg { get; set; }
        public object Data { get; set; }

        public const string SuccessCode = "0000";
        public const string AuthFailCode = "8888";
        public const string ParamErrorCode = "4000";
        public const string NotFoundCode = "4004";
        public const string ServerErrorCode = "5000";

        public static ApiResult Ok(object data = null)
        {
            return new ApiResult { Code = SuccessCode, Msg = "ok", Data = data };
        }

        public static ApiResult Fail(string code, string msg, object data = null)
        {
            return new ApiResult { Code = code, Msg = msg, Data = data };
        }
    }

    /// <summary>业务异常：会被全局异常过滤器转换为统一响应</summary>
    public class ApiException : Exception
    {
        public string Code { get; private set; }

        public ApiException(string message, string code = ApiResult.ParamErrorCode) : base(message)
        {
            Code = code;
        }

        public static ApiException NotFound(string message)
        {
            return new ApiException(message, ApiResult.NotFoundCode);
        }

        public static ApiException Param(string message)
        {
            return new ApiException(message, ApiResult.ParamErrorCode);
        }
    }

    /// <summary>PBKDF2-SHA1 密码哈希：pbkdf2-sha1$迭代次数$盐Base64$哈希Base64</summary>
    public class PasswordHasher
    {
        private const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public string Hash(string password)
        {
            var salt = new byte[SaltSize];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(salt);
            var hash = Derive(password, salt, Iterations);
            return "pbkdf2-sha1$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        public bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored)) return false;
            var parts = stored.Split('$');
            if (parts.Length != 4) return false;
            int iterations;
            if (!int.TryParse(parts[1], out iterations)) return false;
            byte[] salt, expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException) { return false; }
            var actual = Derive(password, salt, iterations);
            return FixedTimeEquals(actual, expected);
        }

        private static byte[] Derive(string password, byte[] salt, int iterations)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password ?? "", salt, iterations))
                return pbkdf2.GetBytes(HashSize);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    public class TokenPayload
    {
        public int Uid { get; set; }
        public string Uname { get; set; }
        public string Role { get; set; }
        public long Exp { get; set; }
    }

    public class AuthTokens
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
    }

    /// <summary>自包含 HMAC-SHA256 令牌（不依赖第三方 JWT 库，.NET 4.5 可用）</summary>
    public class TokenService
    {
        private readonly byte[] _secret;
        private readonly int _tokenMinutes;
        private readonly int _refreshMinutes;

        public TokenService(string secret, int tokenMinutes, int refreshMinutes)
        {
            _secret = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(secret) ? "cms-default-secret" : secret);
            _tokenMinutes = tokenMinutes <= 0 ? 120 : tokenMinutes;
            _refreshMinutes = refreshMinutes <= 0 ? 10080 : refreshMinutes;
        }

        public AuthTokens Create(int adminId, string username, string role)
        {
            return new AuthTokens
            {
                Token = Sign(new TokenPayload { Uid = adminId, Uname = username, Role = role, Exp = NowSeconds() + _tokenMinutes * 60L }),
                RefreshToken = Sign(new TokenPayload { Uid = adminId, Uname = username, Role = role, Exp = NowSeconds() + _refreshMinutes * 60L })
            };
        }

        public TokenPayload Validate(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            var parts = token.Split('.');
            if (parts.Length != 2) return null;
            var expected = SignRaw(parts[0]);
            if (!SlowEquals(expected, parts[1])) return null;
            try
            {
                var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[0]));
                var payload = JsonConvert.DeserializeObject<TokenPayload>(json);
                if (payload == null) return null;
                if (payload.Exp < NowSeconds()) return null;
                return payload;
            }
            catch (Exception) { return null; }
        }

        private string Sign(TokenPayload payload)
        {
            var json = JsonConvert.SerializeObject(payload);
            var body = Base64UrlEncode(Encoding.UTF8.GetBytes(json));
            return body + "." + SignRaw(body);
        }

        private string SignRaw(string body)
        {
            using (var hmac = new HMACSHA256(_secret))
                return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(body)));
        }

        private static bool SlowEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static long NowSeconds()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private static string Base64UrlEncode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static byte[] Base64UrlDecode(string input)
        {
            var s = input.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }
    }

    /// <summary>后台鉴权过滤器：校验 Authorization: Bearer &lt;token&gt;</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class CmsAuthorizeAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            var services = AppServices.Instance;
            string header = null;
            IEnumerable<string> values;
            if (actionContext.Request.Headers.TryGetValues("Authorization", out values))
                header = values.FirstOrDefault();
            var token = header != null && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? header.Substring(7).Trim() : null;

            var payload = services.Tokens.Validate(token);
            if (payload == null)
            {
                actionContext.Response = actionContext.Request.CreateResponse(HttpStatusCode.OK, ApiResult.Fail(ApiResult.AuthFailCode, "登录状态已失效，请重新登录"));
                return;
            }
            actionContext.Request.Properties["CmsAdmin"] = payload;
        }
    }

    /// <summary>模型校验过滤器：把 ModelState 错误转成统一信封</summary>
    public class ValidateModelAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            if (actionContext.ModelState.IsValid) return;
            var error = actionContext.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m));
            if (string.IsNullOrEmpty(error))
            {
                var kv = actionContext.ModelState.FirstOrDefault(k => k.Value.Errors.Count > 0);
                error = "参数错误: " + kv.Key;
            }
            actionContext.Response = actionContext.Request.CreateResponse(HttpStatusCode.OK, ApiResult.Fail(ApiResult.ParamErrorCode, error));
        }
    }

    /// <summary>全局异常过滤器：统一输出 { code, msg, data }</summary>
    public class ExceptionHandlingAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            var apiException = context.Exception as ApiException;
            string code = apiException != null ? apiException.Code : ApiResult.ServerErrorCode;
            string message = apiException != null ? apiException.Message : "服务器内部错误：" + context.Exception.Message;
            Console.WriteLine("[ERROR] " + context.Request.RequestUri + " -> " + context.Exception);
            context.Response = context.Request.CreateResponse(HttpStatusCode.OK, ApiResult.Fail(code, message));
        }
    }

    /// <summary>控制器基类：统一返回结构与参数读取辅助</summary>
    public class CmsControllerBase : ApiController
    {
        protected AppServices S { get { return AppServices.Instance; } }

        protected TokenPayload CurrentAdmin
        {
            get
            {
                object value;
                return Request.Properties.TryGetValue("CmsAdmin", out value) ? value as TokenPayload : null;
            }
        }

        protected string ClientIp
        {
            get
            {
                var ctx = Request.GetOwinContext();
                return ctx.Request.RemoteIpAddress ?? "";
            }
        }

        protected string UserAgent
        {
            get
            {
                var ctx = Request.GetOwinContext();
                return (ctx.Request.Headers.Get("User-Agent") ?? "").Truncate(480);
            }
        }

        protected string Qs(string name, string defaultValue = "")
        {
            var value = Request.GetQueryNameValuePairs().Where(x => string.Equals(x.Key, name, StringComparison.OrdinalIgnoreCase)).Select(x => x.Value).FirstOrDefault();
            return value ?? defaultValue;
        }

        protected int QsInt(string name, int defaultValue)
        {
            int value;
            return int.TryParse(Qs(name), out value) ? value : defaultValue;
        }

        protected int? QsIntNull(string name)
        {
            int value;
            return int.TryParse(Qs(name), out value) ? (int?)value : null;
        }

        protected PageQuery GetPageQuery(int defaultSize = 10)
        {
            var page = QsInt("page", QsInt("current", 1));
            var size = QsInt("pageSize", QsInt("size", defaultSize));
            return new PageQuery(page, size);
        }

        protected ApiResult Ok(object data = null)
        {
            return ApiResult.Ok(data);
        }
    }

    public static class StringExtensions
    {
        public static string Truncate(this string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        public static string TrimTo(this string value, int maxLength)
        {
            return (value ?? "").Trim().Truncate(maxLength);
        }
    }
}
