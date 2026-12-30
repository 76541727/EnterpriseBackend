using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cms.Data
{
    /// <summary>
    /// 把数据库 jsonb 文本字段直接映射成 JSON 输出，同时兼容前端传入数组 / 对象 / 字符串三种形式。
    /// 用于 cms_product.images / cms_product.params 等 jsonb 列。
    /// </summary>
    public class RawJsonConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(string);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            if (reader.TokenType == JsonToken.String) return (string)reader.Value;
            var token = Newtonsoft.Json.Linq.JToken.Load(reader);
            return token.ToString(Formatting.None);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var text = value as string;
            if (string.IsNullOrWhiteSpace(text))
            {
                writer.WriteRawValue("[]");
                return;
            }
            var trimmed = text.TrimStart();
            if (trimmed.StartsWith("[") || trimmed.StartsWith("{"))
                writer.WriteRawValue(text);
            else
                writer.WriteValue(text);
        }
    }

    /// <summary>管理员</summary>
    public class Admin
    {
        public int Id { get; set; }
        public string Username { get; set; }
        [JsonIgnore]
        public string PasswordHash { get; set; }
        public string Nickname { get; set; }
        public string Role { get; set; }
        public int Status { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public string LastLoginIp { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>网站设置 KV</summary>
    public class SiteSetting
    {
        public string SettingKey { get; set; }
        public string SettingValue { get; set; }
        public string SettingGroup { get; set; }
        public string Remark { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>单页面</summary>
    public class SinglePage
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string SeoTitle { get; set; }
        public string SeoKeywords { get; set; }
        public string SeoDescription { get; set; }
        public int Status { get; set; }
        public int SortOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>栏目（多层级）</summary>
    public class Category
    {
        public int Id { get; set; }
        public int ParentId { get; set; }
        public string Channel { get; set; }
        public string Name { get; set; }
        public string Slug { get; set; }
        public string Summary { get; set; }
        public string Cover { get; set; }
        public string SeoTitle { get; set; }
        public string SeoKeywords { get; set; }
        public string SeoDescription { get; set; }
        public int SortOrder { get; set; }
        public int Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        /// <summary>管理端树形展示：子栏目</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<Category> Children { get; set; }

        /// <summary>管理端列表展示：栏目下内容数量</summary>
        public int ContentCount { get; set; }
    }

    /// <summary>文章 / 新闻资讯</summary>
    public class Article
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Summary { get; set; }
        public string Cover { get; set; }
        public string Author { get; set; }
        public string Source { get; set; }
        public string Tags { get; set; }
        public string Content { get; set; }
        public string SeoTitle { get; set; }
        public string SeoKeywords { get; set; }
        public string SeoDescription { get; set; }
        public int IsTop { get; set; }
        public int IsRecommend { get; set; }
        public int Status { get; set; }
        public int ViewCount { get; set; }
        public int SortOrder { get; set; }
        public DateTime PublishedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>产品</summary>
    public class Product
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Name { get; set; }
        public string Model { get; set; }
        public string Price { get; set; }
        public string Summary { get; set; }
        public string Cover { get; set; }
        [JsonConverter(typeof(RawJsonConverter))]
        public string Images { get; set; }
        [JsonConverter(typeof(RawJsonConverter))]
        public string Params { get; set; }
        public string Content { get; set; }
        public string SeoTitle { get; set; }
        public string SeoKeywords { get; set; }
        public string SeoDescription { get; set; }
        public int IsRecommend { get; set; }
        public int Status { get; set; }
        public int ViewCount { get; set; }
        public int SortOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>Banner 广告图</summary>
    public class Banner
    {
        public int Id { get; set; }
        public string GroupCode { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string Image { get; set; }
        public string LinkUrl { get; set; }
        public string Target { get; set; }
        public int SortOrder { get; set; }
        public int Status { get; set; }
        public DateTime? StartAt { get; set; }
        public DateTime? EndAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>友情链接</summary>
    public class Link
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Url { get; set; }
        public string Logo { get; set; }
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public int Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>留言</summary>
    public class Message
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Company { get; set; }
        public string Subject { get; set; }
        public string Content { get; set; }
        public string Ip { get; set; }
        public string UserAgent { get; set; }
        public int Status { get; set; }
        public string Reply { get; set; }
        public DateTime? RepliedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>模板</summary>
    public class TemplateEntity
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string FileName { get; set; }
        public string Description { get; set; }
        public string Content { get; set; }
        /// <summary>列表接口返回的模板内容长度（不返回正文，减少流量）</summary>
        public int ContentLength { get; set; }
        public int Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>上传文件记录</summary>
    public class UploadRecord
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public string OriginalName { get; set; }
        public string Ext { get; set; }
        public string Mime { get; set; }
        public long SizeBytes { get; set; }
        public string Url { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>产品参数项（params jsonb 内的结构）</summary>
    public class ProductParam
    {
        public string Name { get; set; }
        public string Value { get; set; }
    }
}
