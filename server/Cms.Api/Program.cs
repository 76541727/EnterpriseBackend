using System;
using System.IO;
using System.Threading;
using Microsoft.Owin.Hosting;

namespace Cms.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var config = AppConfig.Load(Path.Combine(baseDir, "appsettings.json"));
            var url = config.Get("server:url", "http://127.0.0.1:5080");
            if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])) url = args[0].Trim();

            var services = AppServices.Create(config, Path.Combine(baseDir, "wwwroot"));
            AppServices.Instance = services;

            using (WebApp.Start(url, app => Startup.Build(app, services)))
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine("Cms.Api 已启动");
                Console.WriteLine("  后台 API : " + url + "/api");
                Console.WriteLine("  前台站点 : " + url + "/");
                Console.WriteLine("  上传目录 : " + services.UploadPath);
                Console.WriteLine("  数据库   : " + config.Get("database:connectionString"));
                Console.WriteLine("按 Ctrl+C 退出");

                var quit = new ManualResetEvent(false);
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; quit.Set(); };
                quit.WaitOne();
            }
        }
    }
}
