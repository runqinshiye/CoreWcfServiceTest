using System;
using System.Collections.Generic;
using System.Text;

namespace Common
{
    public class TokenInfo
    {
        public string UserCode { get; set; }
        public DateTime CreatedTime { get; set; }
        // AccessToken 过期时间
        public DateTime ExpireTime { get; set; }        
        public string RefreshToken { get; set; }
        // RefreshToken 过期时间
        public DateTime RefreshExpireTime { get; set; } 
    }
}
