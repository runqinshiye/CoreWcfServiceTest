

using System.ServiceModel;

namespace Common
{
    [ServiceContract]
    public interface ICalcService
    {
        [OperationContract]
        int Add(int a, int b);

        [OperationContract]
        string Ping(string text);

        [OperationContract]
        User AddUser(User user);
    }
}
