using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BookLibraryApi.Models;

namespace BookLibraryApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IConfiguration _config;

    public AuthController(UserManager<AppUser> userManager, IConfiguration config)
    {
        _userManager = userManager;
        _config = config;
    }

[HttpPost("signup")]
public async Task<IActionResult> Signup([FromBody] RegisterModel model)
{
  if (string.IsNullOrWhiteSpace(model.Name))
  {
    return BadRequest(new { Message = "Name is required" });
  }
  
  if (string.IsNullOrWhiteSpace(model.Email))
  {
    return BadRequest(new { Message = "Email is required" });
  }
  
  if (string.IsNullOrWhiteSpace(model.Password))
  {
    return BadRequest(new { Message = "Password is required" });
  }

  // Check if user already exists
  var existingUser = await _userManager.FindByEmailAsync(model.Email);
  if (existingUser != null)
  {
    return BadRequest(new { Message = "User with this email already exists" });
  }

  var user = new AppUser 
  { 
    UserName = model.Email,
    Email = model.Email,
    Name = model.Name
  };

  // Use CreateAsync which automatically hashes the password
  var result = await _userManager.CreateAsync(user, model.Password);
  if (result.Succeeded) 
  {
    return Ok(new { Message = "User created successfully", Name = user.Name });
  }
  
  // Return detailed error messages
  var errors = result.Errors.Select(e => e.Description).ToList();
  return BadRequest(new { Message = string.Join(", ", errors) });
}

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Password))
        {
            return BadRequest(new { Message = "Email and password are required" });
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null) return Unauthorized(new { Message = "Invalid credentials" });

        // Use CheckPasswordAsync for JWT authentication instead of PasswordSignInAsync
        var result = await _userManager.CheckPasswordAsync(user, model.Password);
        if (!result) return Unauthorized(new { Message = "Invalid credentials" });
        
        var token = GenerateJwtToken(user);
        return Ok(new { Token = token, UserId = user.Id, Name = user.Name });
    }

    private string GenerateJwtToken(AppUser user)
    {
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id) };
        var jwtKey = _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not found in configuration.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_config["Jwt:Issuer"], _config["Jwt:Audience"], claims, expires: DateTime.Now.AddHours(1), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
public class RegisterModel 
{
    public required string Name { get; set; }  // New field
    public required string Email { get; set; }
    public required string Password { get; set; }
}
    
    public class LoginModel 
    { 
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}