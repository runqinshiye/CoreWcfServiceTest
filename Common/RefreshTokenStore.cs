using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace Common
{
    public static class RefreshTokenStore
    {
        // RefreshToken -> TokenInfo
        private static readonly ConcurrentDictionary<string, TokenInfo> _refreshTokens =
            new ConcurrentDictionary<string, TokenInfo>();

        public static TokenInfo GetByUsername(string username)
        {
            foreach (var kv in _refreshTokens)
                if (kv.Value.UserCode == username)
                    return kv.Value;
            return null;
        }

        public static void AddOrUpdate(string refreshToken, TokenInfo info)
        {
            _refreshTokens.AddOrUpdate(refreshToken, info, (k, old) => info);
        }

        public static TokenInfo Get(string refreshToken)
        {
            _refreshTokens.TryGetValue(refreshToken, out TokenInfo info);
            return info;
        }

        public static void Remove(string refreshToken)
        {
            _refreshTokens.TryRemove(refreshToken, out _);
        }

        public static void Cleanup()
        {
            foreach (var kv in _refreshTokens)
                if (kv.Value.RefreshExpireTime < DateTime.Now)
                    _refreshTokens.TryRemove(kv.Key, out _);
        }
    }
}
