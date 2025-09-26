using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using login_using_jwt.Model;
using login_using_jwt.Data;
using Microsoft.AspNetCore.Identity;

namespace login_using_jwt.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AuthenticationDbContext _context;
        private readonly IConfiguration _config;
        private readonly IPasswordHasher<User> _hasher;

        public AuthController(AuthenticationDbContext context, IConfiguration config,IPasswordHasher<User> hasher)
        {
            _context = context;
            _config = config;
            _hasher = hasher;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(User user)
        {
            if (_context.Users.Any(u => u.Email == user.Email))
                return BadRequest("Username already exists");

            user.Password = _hasher.HashPassword(user,user.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return Ok("Registered");
        }

        [HttpPost("login")]
        public IActionResult Login(LoginRequestModel userLogin)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == userLogin.Email);
            if (user == null) return Unauthorized("Invalid");

            var res = _hasher.VerifyHashedPassword(user,user.Password, userLogin.Password);
            if(res == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Invalid");
            }

            var token = GenerateToken(user);
            return Ok(new { token });
        }

        private string GenerateToken(User user)
        {
            var claims = new[] {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.Email)
        };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
