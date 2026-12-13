namespace TablonNotas.Datos;

/// <summary>Dónde está una nota. Se guarda como número en la base de datos: no cambies los valores.</summary>
public enum EstadoNota
{
    Activa = 0,      // en su tablón
    Archivada = 1,   // guardada aparte, sin borrarla
    EnPapelera = 2,  // se elimina definitivamente a los 30 días
}