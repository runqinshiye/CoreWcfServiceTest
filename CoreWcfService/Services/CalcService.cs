using Common;

namespace CoreWcfService.Services
{
    public class CalcService : ICalcService
    {
        public int Add(int a, int b)
        {
            return a + b;
        }

        public string Ping(string text)
        {
            return $"Server: {text}";
        }

        public User AddUser(User user)
        {
            user.Name = "test";
            return user;
        }

    }
}
