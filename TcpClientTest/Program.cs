using Common;
using System.Diagnostics;
using System.ServiceModel;
class Program
{
    static void Main()
    {
        Console.WriteLine("NetTcpBinding");

        var binding = new NetTcpBinding();
        var endpoint = new EndpointAddress("net.tcp://localhost:8090/tcp");
       
        var factory = new ChannelFactory<ICalcService>(binding, endpoint);
        var client = factory.CreateChannel();
        Stopwatch stopWatch = new Stopwatch();
        stopWatch.Start();
        Console.WriteLine(client.Add(10, 5));
        Console.WriteLine(client.Ping("Hello TCP"));
        TimeSpan ts = stopWatch.Elapsed;
        // Format and display the TimeSpan value.
        string elapsedTime = String.Format("{0:00}:{1:00}:{2:00}.{3:00}",
            ts.Hours, ts.Minutes, ts.Seconds,
            ts.Milliseconds / 10);
        Console.WriteLine("RunTime " + elapsedTime);
        stopWatch.Restart();
        Console.WriteLine(client.Add(10, 5));
        Console.WriteLine(client.Ping("Hello TCP"));
         ts = stopWatch.Elapsed;
        // Format and display the TimeSpan value.
         elapsedTime = String.Format("{0:00}:{1:00}:{2:00}.{3:00}",
            ts.Hours, ts.Minutes, ts.Seconds,
            ts.Milliseconds / 10);
        Console.WriteLine("RunTime " + elapsedTime);
        stopWatch.Stop();
        Common.User model = new Common.User();
        Console.WriteLine(client.AddUser(model).Name);
        Console.Read();
    }
}
