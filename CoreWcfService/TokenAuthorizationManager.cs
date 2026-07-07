using Common;
using CoreWCF;
using System.Collections.Concurrent;

namespace CoreWcfService
{
    public class TokenAuthorizationManager : ServiceAuthorizationManager
    {
        internal static readonly ConcurrentDictionary<string, TokenInfo> ValidTokens =
            new ConcurrentDictionary<string, TokenInfo>();

        public override ValueTask<bool> CheckAccessAsync(OperationContext operationContext)
        {
            try
            {
                bool result = CheckAccessInternal(operationContext);
                return new ValueTask<bool>(result);
            }
            catch (Exception)
            {
               return new ValueTask<bool>(false);
            }
        }
        private bool CheckAccessInternal(OperationContext operationContext)
        {
            var action = operationContext.IncomingMessageHeaders.Action;
            if (action != null && (action.EndsWith("Login") || action.EndsWith("RefreshToken")))
                return true;

            string token = ExtractToken(operationContext);
            if (string.IsNullOrEmpty(token))
                throw new FaultException("缺少身份验证令牌");

            if (ValidTokens.TryGetValue(token, out TokenInfo info))
            {
                if (info.ExpireTime > DateTime.Now)
                    return true;
                else
                    throw new FaultException("访问令牌已过期", new FaultCode("AccessTokenExpired"));
            }
            throw new FaultException("无效的令牌");
        }

        private string ExtractToken(OperationContext operationContext)
        {
            var headers = operationContext.IncomingMessageHeaders;
            int idx = headers.FindHeader("AuthToken", "http://tempuri.org/");
            if (idx < 0) return null;
            return headers.GetHeader<string>("AuthToken", "http://tempuri.org/");
        }
    }
}
