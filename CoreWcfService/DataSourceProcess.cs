using CommonDbHelper;
using System.Xml.Linq;

namespace CoreWcfService
{
    public class DataSourceProcess
    {
        // ---------- 辅助方法 ----------
        public static void RegisterProviders()
        {
            try
            {
                // 注册 MySQL (官方驱动)
                //DbUtils.RegisterDbProvider("MySql.Data.MySqlClient", "MySql.Data.MySqlClient.MySqlClientFactory, MySql.Data");
                //Console.WriteLine("已注册 MySql.Data.MySqlClient");

                // 注册 MySQL (MySqlConnector 驱动)
                DbUtils.RegisterDbProvider("MySqlConnector", "MySqlConnector.MySqlConnectorFactory, MySqlConnector");
                Console.WriteLine("已注册 MySqlConnector");

                // 注册 SQL Server
                //DbUtils.RegisterDbProvider("System.Data.SqlClient", "System.Data.SqlClient.SqlClientFactory, System.Data.SqlClient");
                //Console.WriteLine("已注册 System.Data.SqlClient");

                // 注册 PostgreSQL (Npgsql)
                //DbUtils.RegisterDbProvider("Npgsql", "Npgsql.NpgsqlFactory, Npgsql");
                //Console.WriteLine("已注册 Npgsql");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"注册数据库提供者时发生错误：{ex.Message}");
            }
        }

        public static void LoadDataSourcesFromXml(string filePath)
        {
            XDocument doc = XDocument.Load(filePath);
            foreach (var element in doc.Descendants("DataSource"))
            {
                string name = element.Element("Name")?.Value?.Trim();
                string provider = element.Element("ProviderName")?.Value?.Trim();
                string connStr = element.Element("ConnectionString")?.Value?.Trim();
                string memoNote = element.Element("MemoNote")?.Value?.Trim();
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(provider) || string.IsNullOrEmpty(connStr))
                {
                    Console.WriteLine($"跳过无效的数据源条目：Name='{name}', Provider='{provider}'");
                    continue;
                }

                bool success = DbUtils.AddDataSource(name, provider, connStr, memoNote);
                Console.WriteLine($"注册数据源 {name}-{memoNote}: {(success ? "成功" : "已存在或失败")}");
            }
        }
    }
}
