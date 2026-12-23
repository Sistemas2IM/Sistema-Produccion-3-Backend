using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sistema_Produccion_3_Backend.DTO.LoginAuth;
using Sistema_Produccion_3_Backend.Models;
using Sistema_Produccion_3_Backend.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Sistema_Produccion_3_Backend.Controllers.LoginAuth
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly base_nuevaContext _context;


        public AuthController(IAuthService authService, base_nuevaContext context)
        {
            _authService = authService;
            _context = context;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto login)
        {
            var authResult = await _authService.AuthResponse(login);

            if (authResult == null)
            {
                return NotFound(new { message = "Usuario no encontrado" });
            }
            if (!authResult.result)
            {
                return Unauthorized(authResult);
            }

            return Ok(authResult);
        }

        [HttpPost("refreshtoken")]
        public async Task<IActionResult> RefreshToken([FromBody] TokenDto token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenExpiradoSupuestamente = tokenHandler.ReadJwtToken(token.Token);

            if (tokenExpiradoSupuestamente.ValidTo > DateTime.UtcNow)
                return BadRequest(new AuthResponse { result = false, message = "Token no ha expirado" });

            // El token guarda el usuario en ClaimTypes.NameIdentifier, que en el JWT se escribe como "nameid".
            string? idUsuario = tokenExpiradoSupuestamente.Claims.FirstOrDefault(x =>
                x.Type == JwtRegisteredClaimNames.NameId || x.Type == ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(idUsuario) || idUsuario != token.User)
                return BadRequest(new AuthResponse { result = false, message = "Token no válido" });

            var autorizacionResponse = await _authService.RefreshTokenResponse(token, idUsuario);

            if (autorizacionResponse.result)
                return Ok(autorizacionResponse);
            else
                return BadRequest(autorizacionResponse);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto register)
        {

            var registerResult = await _authService.RegisterUser(register);


            if (!registerResult.result)
            {
                return BadRequest(registerResult);
            }

            return Ok(registerResult);
        }

        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UpdateUserDto update)
        {
            if (update == null || string.IsNullOrEmpty(update.User))
            {
                return BadRequest(new { result = false, message = "El identificador del usuario es obligatorio." });
            }

            var registerResult = await _authService.UpdateUser(update);

            if (!registerResult.result)
            {
                return BadRequest(registerResult);
            }

            return Ok(registerResult);
        }


        [HttpDelete("revoke")]
        public async Task<IActionResult> Revoke([FromBody] string? id)
        {
            // Si la petición trae un token válido (app móvil), se cierra la sesión de ese usuario y se ignora el cuerpo.
            // Sin token se mantiene el comportamiento anterior (escritorio). Deuda: exigir el token cuando el escritorio lo envíe.
            var usuarioToken = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(usuarioToken)) id = usuarioToken;
            if (string.IsNullOrEmpty(id)) return BadRequest(new { message = "El usuario es obligatorio." });

            var usuario = await _context.refreshToken.Where(f => f.user == id).ToListAsync();

            if (usuario == null)
            {
                return NotFound("Usuario no encontrado");
            }

            _context.refreshToken.RemoveRange(usuario);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Log Out" });
        }
    }
}
