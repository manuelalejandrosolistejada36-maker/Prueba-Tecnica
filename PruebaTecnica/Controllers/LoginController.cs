using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PruebaTecnica.Models;

namespace PruebaTecnica.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _context;

        public LoginController(AppDbContext context) { _context = context; }

        public IActionResult Index() => View();

        [HttpPost]
        public async Task<IActionResult> Entrar(string correo, string clave)
        {
            var user = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

            if (user == null)
            {
                ViewBag.Error = "Usuario no encontrado.";
                return View("Index");
            }

            // --- LÓGICA DE FIGMA: ¿Está bloqueado? ---
            if (user.Bloqueado)
            {
                // ¿Ya pasaron los 30 segundos de "sobrecarga"?
                if (user.FechaBloqueo.HasValue && (DateTime.Now - user.FechaBloqueo.Value).TotalSeconds > 30)
                {
                    // CULMINÓ EL TIEMPO DE BLOQUEO (como dice tu diagrama)
                    user.Bloqueado = false;
                    user.Intentos = 0;
                    user.FechaBloqueo = null;
                    await _context.SaveChangesAsync();
                }
                else
                {
                    var segundosRestantes = 30 - (int)(DateTime.Now - user.FechaBloqueo.Value).TotalSeconds;
                    if (segundosRestantes < 0) segundosRestantes = 0;
                    ViewBag.Error = $"Cuenta bloqueada por exceso de intentos. Intente en {segundosRestantes} segundos.";
                    ViewBag.SegundosRestantes = segundosRestantes;
                    return View("Index");
                }
            }

            // --- VALIDACIÓN DE CREDENCIALES ---
            if (user.Clave == clave)
            {
                // Login exitoso
                user.Intentos = 0;
                user.FechaBloqueo = null;
                await _context.SaveChangesAsync();

                // Guardamos el nombre en sesión para el "Perfil de Usuario" del Figma
                HttpContext.Session.SetString("UsuarioNombre", user.Correo);

                return RedirectToAction("Index", "Home");
            }
            else
            {
                // Clave incorrecta: sumar intento
                user.Intentos++;

                if (user.Intentos >= 5)
                {
                    user.Bloqueado = true;
                    user.FechaBloqueo = DateTime.Now; // Empezamos a contar los 30 segundos
                    ViewBag.Error = "Has alcanzado el limite de intentos. Cuenta bloqueada.";
                }
                else
                {
                    ViewBag.Error = $"Clave incorrecta. Intentos fallidos: {user.Intentos}/5";
                }

                await _context.SaveChangesAsync();
                return View("Index");
            }
        }
    }
}