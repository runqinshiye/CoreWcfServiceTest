using Common;
using System;
using System.Data;
using System.ServiceModel;
using System.Threading;
namespace WindowsFormsAppTest
{
    public class DbUtilsClient : IDisposable
    {
        private readonly ChannelFactory<IDbUtilsService> _factory;
        private string _accessToken;
        private string _refreshToken;
        private DateTime _tokenExpireTime;
        private readonly object _lock = new object();
        private bool _isRefreshing = false;

        public DbUtilsClient(System.ServiceModel.Channels.Binding binding, EndpointAddress remoteAddress)
        {
            _factory = new ChannelFactory<IDbUtilsService>(binding, remoteAddress);
        }

        private void SafeClose(IClientChannel clientChannel)
        {
            if (clientChannel == null) return;
            if (clientChannel.State == CommunicationState.Faulted)
            {
                clientChannel.Abort();
            }
            else
            {
                try
                {
                    clientChannel.Close();
                }
                catch
                {
                    clientChannel.Abort();
                }
            }
        }

        public void Login(string usercode, string password)
        {
            var client = _factory.CreateChannel();
            var response = client.Login(usercode, password);
            IClientChannel clientChannel = client as IClientChannel;
            SafeClose(clientChannel);
            SetTokens(response);
        }

        private void SetTokens(TokenResponse response)
        {
            _accessToken = response.AccessToken;
            _refreshToken = response.RefreshToken;
            // 提前60秒刷新
            _tokenExpireTime = DateTime.Now.AddSeconds(response.ExpiresIn - 60);
            _isRefreshing = false;
        }

        private T ExecuteWithToken<T>(Func<IDbUtilsService, T> action)
        {
            // 如果 Token 即将过期，自动刷新
            if (IsTokenExpiring())
            {
                RefreshAccessToken();
            }
            var client = _factory.CreateChannel();
            try
            {
                using (new OperationContextScope((IClientChannel)client))
                {
                    AddAuthHeader(_accessToken);
                    T result = action(client);
                    return result;
                }
            }
            catch (FaultException ex) when (ex.Code?.ToString() == "AccessTokenExpired")
            {
                RefreshAccessToken();
                using (new OperationContextScope((IClientChannel)client))
                {
                    AddAuthHeader(_accessToken);
                    T result = action(client);
                    return result;
                }
            }
            catch (FaultException ex) when (ex.Message.Contains("刷新令牌已过期"))
            {
                OnRefreshTokenExpired();
                throw new InvalidOperationException("登录已过期，请重新登录", ex);
            }
            finally
            {
                IClientChannel clientChannel = client as IClientChannel;
                SafeClose(clientChannel);
            }
        }

        private bool IsTokenExpiring()
        {
            return DateTime.Now >= _tokenExpireTime;
        }

        private void RefreshAccessToken()
        {
            lock (_lock)
            {
                if (_isRefreshing)
                {
                    Monitor.Wait(_lock, 5000);
                    return;
                }
                var client = _factory.CreateChannel();
                try
                {
                    _isRefreshing = true;
                    var response = client.RefreshToken(_refreshToken);
                    SetTokens(response);
                    Console.WriteLine($"[{DateTime.Now}] AccessToken 已刷新");
                }
                finally
                {
                    _isRefreshing = false;
                    IClientChannel clientChannel = client as IClientChannel;
                    SafeClose(clientChannel);
                    Monitor.PulseAll(_lock);
                }
            }
        }

        private void AddAuthHeader(string token)
        {
            MessageHeader<string> header = new MessageHeader<string>(token);
            var untypedHeader = header.GetUntypedHeader("AuthToken", "http://tempuri.org/");
            OperationContext.Current.OutgoingMessageHeaders.Add(untypedHeader);
        }

        private void OnRefreshTokenExpired()
        {
            _accessToken = null;
            _refreshToken = null;
            OnTokenExpired?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler OnTokenExpired;

        // ---- 业务方法封装 ----
        public int ExecuteNonQuery(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            return ExecuteWithToken(proxy => proxy.ExecuteNonQuery(datasourceName, commandType, commandText, parameters));
        }

        public object ExecuteScalar(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            return ExecuteWithToken(proxy => proxy.ExecuteScalar(datasourceName, commandType, commandText, parameters));
        }

        public DataTable ExecuteDataTable(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            return ExecuteWithToken(proxy => proxy.ExecuteDataTable(datasourceName, commandType, commandText, parameters));
        }

        public DataSet ExecuteDataSet(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            return ExecuteWithToken(proxy => proxy.ExecuteDataSet(datasourceName, commandType, commandText, parameters));
        }

        public string BeginTransaction(string datasourceName)
        {
            return ExecuteWithToken(proxy => proxy.BeginTransaction(datasourceName));
        }

        public string BeginTransaction(string datasourceName, IsolationLevel level)
        {
            return ExecuteWithToken(proxy => proxy.BeginTransactionWithLevel(datasourceName, level));
        }

        public void CommitTransaction(string transactionId)
        {
            ExecuteWithToken(proxy => { proxy.CommitTransaction(transactionId); return 0; });
        }

        public void RollbackTransaction(string transactionId)
        {
            ExecuteWithToken(proxy => { proxy.RollbackTransaction(transactionId); return 0; });
        }

        public bool AddDataSource(string name, string providerName, string connectionString, string memoNote)
        {
            return ExecuteWithToken(proxy => proxy.AddDataSource(name, providerName, connectionString, memoNote));
        }

        public bool RemoveDataSource(string name)
        {
            return ExecuteWithToken(proxy => proxy.RemoveDataSource(name));
        }

        public bool HasDataSource(string name)
        {
            return ExecuteWithToken(proxy => proxy.HasDataSource(name));
        }

        public void Dispose()
        {
            _factory?.Close();
        }
    }
}
