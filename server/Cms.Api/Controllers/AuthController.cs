using System;
using System.Web.Http;
using Cms.Data;

namespace Cms.Api.Controllers
{
    /// <summary>后台登录 / 用户信息 / 令牌刷新 / 修改密码</summary>
    [RoutePrefix("api/auth")]
    public class AuthController : CmsControllerBase
    {
        public class LoginInput
        {
            public string UserName { get; set; }
            public string Password { get; set; }
        }

        public class RefreshInput
        {
            public string RefreshToken { get; set; }
        }

        public class ChangePasswordInput
        {
            public string OldPassword { get; set; }
            public string NewPassword { get; set; }
        }

        [HttpPost, Route("login")]
        public ApiResult Login([FromBody] LoginInput input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.UserName) || string.IsNullOrEmpty(input.Password))
                return ApiResult.Fail(ApiResult.ParamErrorCode, "请输入账号和密码");

            var admin = S.Admins.GetByUsername(input.UserName.Trim());
            if (admin == null || !S.Hasher.Verify(input.Password, admin.PasswordHash))
                return ApiResult.Fail("4001", "账号或密码错误");
            if (admin.Status != 1)
                return ApiResult.Fail("4001", "账号已被禁用，请联系管理员");

            S.Admins.UpdateLogin(admin.Id, ClientIp);
            var tokens = S.Tokens.Create(admin.Id, admin.Username, admin.Role);
            return Ok(new { token = tokens.Token, refreshToken = tokens.RefreshToken });
        }

        [CmsAuthorize, HttpGet, Route("getUserInfo")]
        public ApiResult GetUserInfo()
        {
            var admin = S.Admins.GetById(CurrentAdmin.Uid);
            if (admin == null || admin.Status != 1)
                return ApiResult.Fail(ApiResult.AuthFailCode, "账号不存在或已被禁用");

            return Ok(new
            {
                userId = admin.Id.ToString(),
                userName = admin.Username,
                nickname = admin.Nickname,
                roles = new[] { "R_SUPER" },
                buttons = new string[0]
            });
        }

        [HttpPost, Route("refreshToken")]
        public ApiResult RefreshToken([FromBody] RefreshInput input)
        {
            var payload = input == null ? null : S.Tokens.Validate(input.RefreshToken);
            if (payload == null)
                return ApiResult.Fail(ApiResult.AuthFailCode, "登录已过期，请重新登录");
            var admin = S.Admins.GetById(payload.Uid);
            if (admin == null || admin.Status != 1)
                return ApiResult.Fail(ApiResult.AuthFailCode, "账号不存在或已被禁用");

            var tokens = S.Tokens.Create(admin.Id, admin.Username, admin.Role);
            return Ok(new { token = tokens.Token, refreshToken = tokens.RefreshToken });
        }

        [CmsAuthorize, HttpPost, Route("changePassword")]
        public ApiResult ChangePassword([FromBody] ChangePasswordInput input)
        {
            if (input == null || string.IsNullOrEmpty(input.OldPassword) || string.IsNullOrEmpty(input.NewPassword))
                return ApiResult.Fail(ApiResult.ParamErrorCode, "请填写原密码和新密码");
            if (input.NewPassword.Length < 6)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "新密码长度不能少于 6 位");
            if (input.NewPassword.Length > 50)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "新密码长度不能超过 50 位");

            var admin = S.Admins.GetById(CurrentAdmin.Uid);
            if (admin == null || !S.Hasher.Verify(input.OldPassword, admin.PasswordHash))
                return ApiResult.Fail("4001", "原密码不正确");
            if (input.NewPassword == input.OldPassword)
                return ApiResult.Fail(ApiResult.ParamErrorCode, "新密码不能与原密码相同");

            S.Admins.UpdatePassword(admin.Id, S.Hasher.Hash(input.NewPassword));
            return Ok();
        }
    }
}
