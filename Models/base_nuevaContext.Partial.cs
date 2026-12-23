using Microsoft.EntityFrameworkCore;

namespace Sistema_Produccion_3_Backend.Models;

// Configuración manual del contexto. Va aquí y no en base_nuevaContext.cs porque
// EF Core Power Tools reescribe ese archivo cada vez que se regeneran los modelos.
public partial class base_nuevaContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // La tabla no tiene llave primaria en la base, y sin llave EF no permite agregar ni borrar
        // (bobinasAsignadasController lo necesita).
        modelBuilder.Entity<bobinasAsignadas>()
            .HasKey(b => new { b.idProceso, b.codigoBobina });
    }
}
