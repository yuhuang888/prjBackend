using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;

namespace prjBackend.Services
{
    public class JwtServices
    {
        private readonly SymmetricSecurityKey _key;
        private readonly IMemoryCache _cache;

        public JwtServices(SymmetricSecurityKey key,IMemoryCache cache)
        {
            _key = key;
            _cache = cache;
        }
        public static string Issuer => "prjBackend";
        public static string Audience => "prjBackend-api";


        public string Create(int userId)
        {
            var jwtid = Guid.NewGuid().ToString("N");
            var expires = DateTime.UtcNow.AddMinutes(15);

            var token = new JwtSecurityToken(
                issuer: Issuer,
                audience: Audience,
                claims: new[]
                {
                new Claim("Uid", userId.ToString()),
                new Claim("jid", jwtid)
                },
                expires: expires,
                signingCredentials: new SigningCredentials(
                    _key, SecurityAlgorithms.HmacSha256));

            var encoded = new JwtSecurityTokenHandler().WriteToken(token);
            _cache.Set($"login:{jwtid}", true, new DateTimeOffset(expires));
            return encoded;
        }
        public void Revoke(string jwtid) => _cache.Remove($"login:{jwtid}");
    }
}
