using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PruebaTecnica.Models;

namespace PruebaTecnica.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<LoginController> _logger;

        public LoginController(AppDbContext context, ILogger<LoginController> logger) 
        { 
            _context = context;
            _logger = logger;
        }

        public IActionResult Index() => View();

        [HttpPost]
        public async Task<IActionResult> Entrar(string correo, string clave)
        {
            try
            {
                _logger.LogInformation($"Intento de login para: {correo}");

                if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
                {
                    ViewBag.Error = "Por favor ingrese correo y contraseña.";
                    return View("Index");
                }

                var user = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

                if (user == null)
                {
                    _logger.LogWarning($"Usuario no encontrado: {correo}");
                    ViewBag.Error = "Usuario no encontrado.";
                    return View("Index");
                }

                _logger.LogInformation($"Usuario encontrado: {user.Correo}, Bloqueado: {user.Bloqueado}, Intentos: {user.Intentos}");

                // --- LÓGICA DE FIGMA: ¿Está bloqueado? ---
                if (user.Bloqueado)
                {
                    // ¿Ya pasaron los 30 segundos de "sobrecarga"?
                    if (user.FechaBloqueo.HasValue && (DateTime.Now - user.FechaBloqueo.Value).TotalSeconds > 30)
                    {
                        _logger.LogInformation("Tiempo de bloqueo culminado, desbloqueando usuario");
                        // CULMINÓ EL TIEMPO DE BLOQUEO (como dice tu diagrama)
                        user.Bloqueado = false;
                        user.Intentos = 0;
                        user.FechaBloqueo = null;
                        // NO hacemos SaveChanges aún, continuamos con la validación
                    }
                    else
                    {
                        var segundosRestantes = 30 - (int)(DateTime.Now - user.FechaBloqueo.Value).TotalSeconds;
                        if (segundosRestantes < 0) segundosRestantes = 0;
                        _logger.LogWarning($"Usuario aún bloqueado, segundos restantes: {segundosRestantes}");
                        ViewBag.Error = $"Cuenta bloqueada por exceso de intentos. Intente en {segundosRestantes} segundos.";
                        ViewBag.SegundosRestantes = segundosRestantes;
                        return View("Index");
                    }
                }

                // --- VALIDACIÓN DE CREDENCIALES ---
                if (user.Clave == clave)
                {
                    _logger.LogInformation("Credenciales correctas, procesando login exitoso");

                    // Login exitoso
                    user.Intentos = 0;
                    user.Bloqueado = false;
                    user.FechaBloqueo = null;

                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Cambios guardados en BD correctamente");

                    // Guardamos el nombre en sesión para el "Perfil de Usuario" del Figma
                    HttpContext.Session.SetString("UsuarioNombre", user.Correo);
                    HttpContext.Session.SetString("UsuarioId", user.Id.ToString());
                    _logger.LogInformation("Sesión creada correctamente");

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    _logger.LogWarning($"Clave incorrecta para usuario: {correo}");

                    // Clave incorrecta: sumar intento
                    user.Intentos++;

                    if (user.Intentos >= 5)
                    {
                        user.Bloqueado = true;
                        user.FechaBloqueo = DateTime.Now; // Empezamos a contar los 30 segundos
                        ViewBag.Error = "Has alcanzado el limite de intentos. Cuenta bloqueada.";
                        _logger.LogWarning($"Usuario bloqueado por exceso de intentos: {correo}");
                    }
                    else
                    {
                        ViewBag.Error = $"Clave incorrecta. Intentos fallidos: {user.Intentos}/5";
                    }

                    await _context.SaveChangesAsync();
                    return View("Index");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error en proceso de login para: {correo}");
                ViewBag.Error = "Error al procesar el login. Por favor intente nuevamente.";
                return View("Index");
            }
        }
    }
}