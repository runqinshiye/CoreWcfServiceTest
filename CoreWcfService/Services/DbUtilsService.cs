using Common;
using CommonDbHelper;
using CoreWCF;
using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;

namespace CoreWcfService.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single)]
    public class DbUtilsService : IDbUtilsService
    {
        private readonly ConcurrentDictionary<string, DbTransaction> _transactions =
            new ConcurrentDictionary<string, DbTransaction>();

        // AccessToken 有效期1小时
        private const int AccessTokenExpireHours = 1;
        // RefreshToken 有效期7天
        private const int RefreshTokenExpireDays = 7;      

        // ---- 登录 ----
        public TokenResponse Login(string usercode, string password)
        {
            if (!ValidateUser(usercode, password))
                throw new FaultException("用户代码或密码错误");
            return GenerateTokenPair(usercode);
        }

        // ---- 刷新令牌 ----
        public TokenResponse RefreshToken(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken))
                throw new FaultException("无效的刷新令牌");

            var tokenInfo = RefreshTokenStore.Get(refreshToken);
            if (tokenInfo == null)
                throw new FaultException("刷新令牌不存在");

            if (tokenInfo.RefreshExpireTime < DateTime.Now)
            {
                RefreshTokenStore.Remove(refreshToken);
                CleanAccessTokenByUsername(tokenInfo.UserCode);
                throw new FaultException("刷新令牌已过期，请重新登录");
            }

            // 生成新的 Token 对（轮换）
            string oldRefresh = refreshToken;
            var newTokenPair = GenerateTokenPair(tokenInfo.UserCode);
            RefreshTokenStore.Remove(oldRefresh);
            CleanAccessTokenByUsername(tokenInfo.UserCode);

            return newTokenPair;
        }

        // ---- 数据源管理 ----
        public bool AddDataSource(string name, string providerName, string connectionString, string memoNote)
            => DbUtils.AddDataSource(name, providerName, connectionString, memoNote);

        public bool RemoveDataSource(string name)
            => DbUtils.RemoveDataSource(name);

        public bool HasDataSource(string name)
            => DbUtils.HasDataSource(name);

        // ---- 事务管理 ----
        public string BeginTransaction(string datasourceName)
            => BeginTransactionWithLevel(datasourceName, IsolationLevel.Unspecified);

        public string BeginTransactionWithLevel(string datasourceName, IsolationLevel level)
        {
            try
            {
                DbTransaction transaction = DbUtils.GetTransaction(datasourceName, level);
                string id = Guid.NewGuid().ToString();
                if (!_transactions.TryAdd(id, transaction))
                    throw new Exception("无法生成事务令牌，请重试");
                return id;
            }
            catch (Exception ex)
            {
                throw new FaultException($"开启事务失败：{ex.Message}");
            }
        }

        public void CommitTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId))
                throw new FaultException("无效的事务令牌");

            if (_transactions.TryRemove(transactionId, out DbTransaction transaction))
            {
                try
                {
                    DbUtils.CommitTransaction(transaction);
                }
                catch (Exception ex)
                {
                    throw new FaultException($"提交事务失败：{ex.Message}");
                }
            }
            else
            {
                throw new FaultException("事务令牌不存在或已结束");
            }
        }

        public void RollbackTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId))
                throw new FaultException("无效的事务令牌");

            if (_transactions.TryRemove(transactionId, out DbTransaction transaction))
            {
                try
                {
                    DbUtils.RollbackTransaction(transaction);
                }
                catch (Exception ex)
                {
                    throw new FaultException($"回滚事务失败：{ex.Message}");
                }
            }
            else
            {
                throw new FaultException("事务令牌不存在或已结束");
            }
        }

        // ---- 无事务执行 ----
        public int ExecuteNonQuery(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbParameter[] dbParams = ConvertToDbParameters(datasourceName, parameters);
            return DbUtils.ExecuteNonQuery(datasourceName, commandType, commandText, dbParams);
        }

        public object ExecuteScalar(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbParameter[] dbParams = ConvertToDbParameters(datasourceName, parameters);
            return DbUtils.ExecuteScalar(datasourceName, commandType, commandText, dbParams);
        }

        public DataTable ExecuteDataTable(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbParameter[] dbParams = ConvertToDbParameters(datasourceName, parameters);
            return DbUtils.ExecuteDataTable(datasourceName, commandType, commandText, dbParams);
        }

        public DataSet ExecuteDataSet(string datasourceName, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbParameter[] dbParams = ConvertToDbParameters(datasourceName, parameters);
            return DbUtils.ExecuteDataSet(datasourceName, commandType, commandText, dbParams);
        }

        // ---- 带事务执行 ----
        public int ExecuteNonQueryWithTransaction(string transactionId, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbTransaction transaction = GetTransaction(transactionId);
            DbParameter[] dbParams = ConvertToDbParameters(transaction.Connection, parameters);
            return DbUtils.ExecuteNonQueryWithTransaction(transaction, commandType, commandText, dbParams);
        }

        public object ExecuteScalarWithTransaction(string transactionId, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbTransaction transaction = GetTransaction(transactionId);
            DbParameter[] dbParams = ConvertToDbParameters(transaction.Connection, parameters);
            return DbUtils.ExecuteScalarWithTransaction(transaction, commandType, commandText, dbParams);
        }

        public DataTable ExecuteDataTableWithTransaction(string transactionId, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbTransaction transaction = GetTransaction(transactionId);
            DbParameter[] dbParams = ConvertToDbParameters(transaction.Connection, parameters);
            return DbUtils.ExecuteDataTableWithTransaction(transaction, commandType, commandText, dbParams);
        }

        public DataSet ExecuteDataSetWithTransaction(string transactionId, CommandType commandType,
            string commandText, DbParameterInfo[] parameters)
        {
            DbTransaction transaction = GetTransaction(transactionId);
            DbParameter[] dbParams = ConvertToDbParameters(transaction.Connection, parameters);
            return DbUtils.ExecuteDataSetWithTransaction(transaction, commandType, commandText, dbParams);
        }

        // ---- 辅助方法 ----
        private bool ValidateUser(string usercode, string password)
        {
            // 模拟验证，可改为数据库校验
            return usercode == "admin" && password == "123456";
        }

        private TokenResponse GenerateTokenPair(string usercode)
        {
            string accessToken = Guid.NewGuid().ToString().Replace("-", "");
            string refreshToken = Guid.NewGuid().ToString().Replace("-", "");

            var now = DateTime.Now;
            var info = new TokenInfo
            {
                UserCode = usercode,
                CreatedTime = now,
                ExpireTime = now.AddHours(AccessTokenExpireHours),
                RefreshToken = refreshToken,
                RefreshExpireTime = now.AddDays(RefreshTokenExpireDays)
            };

            TokenAuthorizationManager.ValidTokens[accessToken] = info;
            RefreshTokenStore.AddOrUpdate(refreshToken, info);

            return new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresIn = AccessTokenExpireHours * 3600,
                RefreshExpiresIn = RefreshTokenExpireDays * 24 * 3600
            };
        }

        private void CleanAccessTokenByUsername(string username)
        {
            foreach (var kv in TokenAuthorizationManager.ValidTokens)
            {
                if (kv.Value.UserCode == username)
                    TokenAuthorizationManager.ValidTokens.TryRemove(kv.Key, out _);
            }
        }

        private DbTransaction GetTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId))
                throw new FaultException("无效的事务令牌");

            if (!_transactions.TryGetValue(transactionId, out DbTransaction transaction))
                throw new FaultException("事务令牌不存在或已结束");

            return transaction;
        }

        private DbParameter[] ConvertToDbParameters(string datasourceName, DbParameterInfo[] infos)
        {
            if (infos == null || infos.Length == 0)
                return null;

            DbParameter[] result = new DbParameter[infos.Length];
            for (int i = 0; i < infos.Length; i++)
            {
                var info = infos[i];
                DbParameter param = DbUtils.CreateParam(datasourceName, info.ParameterName, info.Value);
                param.DbType = (DbType)info.DbType;
                param.Direction = (ParameterDirection)info.Direction;
                if (info.Size > 0)
                    param.Size = info.Size;
                result[i] = param;
            }
            return result;
        }

        private DbParameter[] ConvertToDbParameters(DbConnection connection, DbParameterInfo[] infos)
        {
            if (infos == null || infos.Length == 0)
                return null;

            DbProviderFactory factory = DbProviderFactories.GetFactory(connection);
            DbParameter[] result = new DbParameter[infos.Length];
            for (int i = 0; i < infos.Length; i++)
            {
                var info = infos[i];
                DbParameter param = factory.CreateParameter();
                param.ParameterName = info.ParameterName;
                param.Value = info.Value ?? System.DBNull.Value;
                param.DbType = (DbType)info.DbType;
                param.Direction = (ParameterDirection)info.Direction;
                if (info.Size > 0)
                    param.Size = info.Size;
                result[i] = param;
            }
            return result;
        }
    }
}
