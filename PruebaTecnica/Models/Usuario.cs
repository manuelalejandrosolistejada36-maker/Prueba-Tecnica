using System.ComponentModel.DataAnnotations;

namespace PruebaTecnica.Models
{
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Correo { get; set; }

        [Required]
        public string Clave { get; set; }

        public int Intentos { get; set; } = 0;

        public bool Bloqueado { get; set; } = false;

        public DateTime? FechaBloqueo { get; set; }
    }
}