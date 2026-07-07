using Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsAppTest
{
    public partial class FormTest : Form
    {
        private static DbUtilsClient _clientDB;
        public FormTest()
        {
            InitializeComponent();
            var binding = new BasicHttpBinding();
            var endpoint = new EndpointAddress("http://localhost:5000/httpdb");
            _clientDB = new DbUtilsClient(binding, endpoint);
            _clientDB.OnTokenExpired += OnTokenExpired;
        }
        static void OnTokenExpired(object sender, EventArgs e)
        {
            Console.WriteLine("Token已过期，请重新登录");
            // 重新登录
            Console.Write("用户名: ");
            string user = "admin";
            Console.Write("密码: ");
            string pwd = "123456";
            try
            {
                _clientDB.Login(user, pwd);
                Console.WriteLine("重新登录成功");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"重新登录失败: {ex.Message}");
                Environment.Exit(1);
            }
        }
        private void button1_Click(object sender, EventArgs e)
        {
            // 登录
            Console.Write("用户名: ");
            string user = "admin";
            Console.Write("密码: ");
            string pwd = "123456";
            try
            {
                _clientDB.Login(user, pwd);
                Console.WriteLine("登录成功，Token已获取");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"登录失败: {ex.Message}");
                return;
            }
            try
            {
                Stopwatch stopWatch = new Stopwatch();
                stopWatch.Start();
                var param = new DbParameterInfo
                {
                    ParameterName = "@USER_CODE",
                    Value = "0000",
                    DbType = (int)DbType.String
                };
                DataTable dt = _clientDB.ExecuteDataTable("DefaultDB", CommandType.Text,
                            "SELECT * FROM eis_user_dict WHERE USER_CODE = @USER_CODE", new[] { param });
                richTextBox1.AppendText($"查询到 {dt.Rows.Count} 行");
                richTextBox1.AppendText("\n");
                foreach (DataRow row in dt.Rows)
                    richTextBox1.AppendText($"Id={row["USER_CODE"]}, Name={row["USER_NAME"]}");
                richTextBox1.AppendText("\n");
                DataSet ds = _clientDB.ExecuteDataSet("DefaultDB", CommandType.Text,
                            "SELECT * FROM eis_user_dict WHERE USER_CODE = @USER_CODE", new[] { param });
                richTextBox1.AppendText($"查询到 {ds.Tables[0].Rows.Count} 行");
                richTextBox1.AppendText("\n");
                foreach (DataRow row in ds.Tables[0].Rows)
                    richTextBox1.AppendText($"Id={row["USER_CODE"]}, Name={row["USER_NAME"]}");
                richTextBox1.AppendText("\n");
                TimeSpan ts = stopWatch.Elapsed;
                // Format and display the TimeSpan value.
                string elapsedTime = String.Format("{0:00}:{1:00}:{2:00}.{3:00}",
                   ts.Hours, ts.Minutes, ts.Seconds,
                   ts.Milliseconds / 10);
                richTextBox1.AppendText("RunTime " + elapsedTime);
                stopWatch.Stop();
                richTextBox1.AppendText("\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"查询失败: {ex.Message}");
            }
        }
    }
}
