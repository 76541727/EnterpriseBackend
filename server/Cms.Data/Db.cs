using System;
using System.Collections.Generic;
using System.Data;
using Npgsql;

namespace Cms.Data
{
    /// <summary>
    /// 数据库连接工厂：每次请求打开一个 Npgsql 连接（连接池由 Npgsql 管理）
    /// </summary>
    public class CmsDb
    {
        private readonly string _connectionString;

        static CmsDb()
        {
            // 让 Dapper 自动把 snake_case 列名映射到 PascalCase 属性（category_id -> CategoryId）
            Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
        }

        public CmsDb(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString 不能为空", "connectionString");
            _connectionString = connectionString;
        }

        public string ConnectionString { get { return _connectionString; } }

        public NpgsqlConnection Open()
        {
            var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            return conn;
        }
    }

    /// <summary>分页查询参数</summary>
    public class PageQuery
    {
        public int Page { get; set; }
        public int PageSize { get; set; }

        public PageQuery(int page = 1, int pageSize = 10)
        {
            Page = page < 1 ? 1 : page;
            PageSize = pageSize < 1 ? 10 : (pageSize > 200 ? 200 : pageSize);
        }

        public int Offset { get { return (Page - 1) * PageSize; } }
        public int Limit { get { return PageSize; } }
    }

    /// <summary>分页结果（与前端 Soybean Admin 约定的结构一致）</summary>
    public class PageResult<T>
    {
        public List<T> Records { get; set; }
        public int Current { get; set; }
        public int Size { get; set; }
        public int Total { get; set; }

        public PageResult()
        {
            Records = new List<T>();
        }

        public PageResult(List<T> records, int total, PageQuery query)
        {
            Records = records ?? new List<T>();
            Total = total;
            Current = query.Page;
            Size = query.PageSize;
        }
    }
}
