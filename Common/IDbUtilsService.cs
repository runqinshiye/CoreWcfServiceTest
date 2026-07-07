using System.Data;
using System.Runtime.Serialization;
using System.ServiceModel;

namespace Common
{
    // ---------- 参数传输对象 ----------
    [DataContract]
    public class DbParameterInfo
    {
        [DataMember]
        public string ParameterName { get; set; }

        [DataMember]
        public object Value { get; set; }

        [DataMember]
        public int DbType { get; set; } = (int)System.Data.DbType.Object;

        [DataMember]
        public int Direction { get; set; } = (int)System.Data.ParameterDirection.Input;

        [DataMember]
        public int Size { get; set; } = 0;
    }

    // ---------- Token 响应 ----------
    [DataContract]
    public class TokenResponse
    {
        [DataMember]
        public string AccessToken { get; set; }

        [DataMember]
        public string RefreshToken { get; set; }

        [DataMember]
        public int ExpiresIn { get; set; }

        [DataMember]
        public int RefreshExpiresIn { get; set; }
    }

    // ---------- 服务契约 ----------
    [ServiceContract]
    public interface IDbUtilsService
    {
        // ---- 认证 ----
        [OperationContract]
        TokenResponse Login(string usercode, string password);

        [OperationContract]
        TokenResponse RefreshToken(string refreshToken);

        // ---- 数据源管理 ----
        [OperationContract]
        bool AddDataSource(string name, string providerName, string connectionString, string memoNote);

        [OperationContract]
        bool RemoveDataSource(string name);

        [OperationContract]
        bool HasDataSource(string name);

        // ---- 事务管理 ----
        [OperationContract]
        string BeginTransaction(string datasourceName);

        [OperationContract]
        string BeginTransactionWithLevel(string datasourceName, IsolationLevel level);

        [OperationContract]
        void CommitTransaction(string transactionId);

        [OperationContract]
        void RollbackTransaction(string transactionId);

        // ---- 无事务执行 ----
        [OperationContract]
        int ExecuteNonQuery(string datasourceName, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        object ExecuteScalar(string datasourceName, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        DataTable ExecuteDataTable(string datasourceName, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        DataSet ExecuteDataSet(string datasourceName, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        // ---- 带事务执行 ----
        [OperationContract]
        int ExecuteNonQueryWithTransaction(string transactionId, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        object ExecuteScalarWithTransaction(string transactionId, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        DataTable ExecuteDataTableWithTransaction(string transactionId, CommandType commandType, string commandText, DbParameterInfo[] parameters);

        [OperationContract]
        DataSet ExecuteDataSetWithTransaction(string transactionId, CommandType commandType, string commandText, DbParameterInfo[] parameters);
    }
}
