using Common;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWcfService;
using CoreWcfService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000);
});
builder.WebHost.UseNetTcp(8090);
var app = builder.Build();

// ---------- 1. 注册数据库提供者 ----------
DataSourceProcess.RegisterProviders();

// ---------- 2. 加载数据源配置 ----------
try
{
    string configPath = "datasources.xml";
    if (File.Exists(configPath))
        DataSourceProcess.LoadDataSourcesFromXml(configPath);
    else
        Console.WriteLine($"警告：配置文件 {configPath} 不存在，跳过数据源注册。");
}
catch (Exception ex)
{
    Console.WriteLine($"加载数据源配置文件失败：{ex.Message}");
}

// ---------- 3. 配置 WCF 服务 ----------
app.UseServiceModel(serviceBuilder =>
{

    serviceBuilder.AddService<CalcService>();
    serviceBuilder.AddService<DbUtilsService>();

    // HTTP endpoint
    serviceBuilder.AddServiceEndpoint<CalcService, ICalcService>(
        new BasicHttpBinding(),
        "/http");

    // TCP endpoint
    serviceBuilder.AddServiceEndpoint<CalcService, ICalcService>(
        new NetTcpBinding(),
        "/tcp");

    serviceBuilder.AddServiceEndpoint<DbUtilsService, IDbUtilsService>(
        new BasicHttpBinding(),
        "/httpdb");

    serviceBuilder.AddServiceEndpoint<DbUtilsService, IDbUtilsService>(
        new NetTcpBinding(),
        "/tcpdb");

    // 配置授权管理器
    serviceBuilder.ConfigureServiceHostBase<DbUtilsService>(host =>
    {
        host.Authorization.ServiceAuthorizationManager = new TokenAuthorizationManager();
    });

});

app.Run();