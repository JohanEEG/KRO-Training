using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace KROTraining.Models;

// HU-39: parámetros configurables del motor de recomendaciones.
public class ParametrosRecomendacionViewModel
{
    [Required(ErrorMessage = "Ingrese el peso del criterio objetivo.")]
    [Range(0, 100, ErrorMessage = "El peso del objetivo debe estar entre 0 y 100.")]
    [Display(Name = "Peso: coincidencia de objetivo (%)")]
    public int? PesoObjetivo { get; set; }

    [Required(ErrorMessage = "Ingrese el peso del criterio nivel.")]
    [Range(0, 100, ErrorMessage = "El peso del nivel debe estar entre 0 y 100.")]
    [Display(Name = "Peso: coincidencia de nivel (%)")]
    public int? PesoNivel { get; set; }

    [Required(ErrorMessage = "Ingrese el peso del criterio calificaciones.")]
    [Range(0, 100, ErrorMessage = "El peso de las calificaciones debe estar entre 0 y 100.")]
    [Display(Name = "Peso: calificaciones de clientes (%)")]
    public int? PesoCalificacion { get; set; }

    [Required(ErrorMessage = "Ingrese el puntaje mínimo.")]
    [Range(0, 100, ErrorMessage = "El puntaje mínimo debe estar entre 0 y 100.")]
    [Display(Name = "Puntaje mínimo para recomendar")]
    public int? PuntajeMinimo { get; set; }

    [Required(ErrorMessage = "Ingrese la cantidad máxima de recomendaciones.")]
    [Range(1, 10, ErrorMessage = "La cantidad máxima de recomendaciones debe estar entre 1 y 10.")]
    [Display(Name = "Máximo de recomendaciones por generación")]
    public int? MaxRecomendaciones { get; set; }

    [Display(Name = "Excluir rutinas que el cliente ya tiene asignadas")]
    public bool ExcluirAsignadas { get; set; }

    // Informativo para la vista.
    public bool UsaValoresPorDefecto { get; set; }

    public bool MismosValores(ParametrosRecomendacionViewModel otro) =>
        PesoObjetivo == otro.PesoObjetivo &&
        PesoNivel == otro.PesoNivel &&
        PesoCalificacion == otro.PesoCalificacion &&
        PuntajeMinimo == otro.PuntajeMinimo &&
        MaxRecomendaciones == otro.MaxRecomendaciones &&
        ExcluirAsignadas == otro.ExcluirAsignadas;
}

public class EvaluacionRutina
{
    public int RutinaId { get; set; }
    public string Nombre { get; set; } = "";
    public string? Objetivo { get; set; }
    public string? Nivel { get; set; }
    public int CantidadEjercicios { get; set; }
    public int Puntaje { get; set; }
    public List<string> Motivos { get; set; } = new();
}

// HU-38 / HU-39 / HU-40: motor que puntúa rutinas para un cliente.
public static class RecomendacionMotor
{
    public const string ParamPesoObjetivo = "PESO_OBJETIVO";
    public const string ParamPesoNivel = "PESO_NIVEL";
    public const string ParamPesoCalificacion = "PESO_CALIFICACION";
    public const string ParamPuntajeMinimo = "PUNTAJE_MINIMO";
    public const string ParamMaxRecomendaciones = "MAX_RECOMENDACIONES";
    public const string ParamExcluirAsignadas = "EXCLUIR_ASIGNADAS";

    // Días de asistencia usados para inferir el nivel cuando el cliente no lo tiene registrado.
    private const int DiasHistorialNivel = 90;

    private static readonly string[] Niveles = { "PRINCIPIANTE", "INTERMEDIO", "AVANZADO" };

    public static ParametrosRecomendacionViewModel ValoresPorDefecto() => new()
    {
        PesoObjetivo = 40,
        PesoNivel = 35,
        PesoCalificacion = 25,
        PuntajeMinimo = 50,
        MaxRecomendaciones = 3,
        ExcluirAsignadas = true,
        UsaValoresPorDefecto = true
    };

    public static async Task<ParametrosRecomendacionViewModel> CargarParametrosAsync(KroTrainingContext context)
    {
        var filas = await context.ParametroRecomendacions
            .AsNoTracking()
            .OrderBy(p => p.ParametroId)
            .Select(p => new { p.Nombre, p.Valor })
            .ToListAsync();

        var valores = filas
            .GroupBy(f => f.Nombre.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => g.Last().Valor?.Trim());

        var def = ValoresPorDefecto();

        int Entero(string nombre, int porDefecto, int min, int max) =>
            valores.TryGetValue(nombre, out var v) &&
            int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) &&
            n >= min && n <= max
                ? n
                : porDefecto;

        var p = new ParametrosRecomendacionViewModel
        {
            PesoObjetivo = Entero(ParamPesoObjetivo, def.PesoObjetivo!.Value, 0, 100),
            PesoNivel = Entero(ParamPesoNivel, def.PesoNivel!.Value, 0, 100),
            PesoCalificacion = Entero(ParamPesoCalificacion, def.PesoCalificacion!.Value, 0, 100),
            PuntajeMinimo = Entero(ParamPuntajeMinimo, def.PuntajeMinimo!.Value, 0, 100),
            MaxRecomendaciones = Entero(ParamMaxRecomendaciones, def.MaxRecomendaciones!.Value, 1, 10),
            ExcluirAsignadas = valores.TryGetValue(ParamExcluirAsignadas, out var ex)
                ? ex?.ToUpperInvariant() is "SI" or "SÍ" or "TRUE" or "1"
                : def.ExcluirAsignadas,
            UsaValoresPorDefecto = filas.Count == 0
        };

        // Si los pesos guardados no suman 100 se usan los valores por defecto.
        if (p.PesoObjetivo + p.PesoNivel + p.PesoCalificacion != 100)
        {
            p.PesoObjetivo = def.PesoObjetivo;
            p.PesoNivel = def.PesoNivel;
            p.PesoCalificacion = def.PesoCalificacion;
        }

        return p;
    }

    public static Dictionary<string, string> ComoDiccionario(ParametrosRecomendacionViewModel p) => new()
    {
        [ParamPesoObjetivo] = p.PesoObjetivo!.Value.ToString(CultureInfo.InvariantCulture),
        [ParamPesoNivel] = p.PesoNivel!.Value.ToString(CultureInfo.InvariantCulture),
        [ParamPesoCalificacion] = p.PesoCalificacion!.Value.ToString(CultureInfo.InvariantCulture),
        [ParamPuntajeMinimo] = p.PuntajeMinimo!.Value.ToString(CultureInfo.InvariantCulture),
        [ParamMaxRecomendaciones] = p.MaxRecomendaciones!.Value.ToString(CultureInfo.InvariantCulture),
        [ParamExcluirAsignadas] = p.ExcluirAsignadas ? "SI" : "NO"
    };

    // Puntúa las rutinas activas (con ejercicios) para el cliente.
    // Si se indican rutinaIds, solo evalúa esas (para revisar recomendaciones existentes).
    public static async Task<List<EvaluacionRutina>> EvaluarAsync(
        KroTrainingContext context,
        int clienteId,
        ParametrosRecomendacionViewModel p,
        IEnumerable<int>? rutinaIds = null)
    {
        var cliente = await context.Clientes
            .AsNoTracking()
            .Where(c => c.UsuarioId == clienteId)
            .Select(c => new { c.Objetivo, c.Nivel })
            .SingleAsync();

        var nivelCliente = Normalizar(cliente.Nivel);
        var nivelInferido = false;

        if (!Niveles.Contains(nivelCliente))
        {
            var desde = DateOnly.FromDateTime(DateTime.Today.AddDays(-DiasHistorialNivel));
            var asistencias = await context.Asistencia
                .AsNoTracking()
                .CountAsync(a => a.ClienteId == clienteId && a.Fecha >= desde);

            nivelCliente = asistencias < 12 ? "PRINCIPIANTE"
                : asistencias < 36 ? "INTERMEDIO"
                : "AVANZADO";
            nivelInferido = true;
        }

        var objetivoCliente = Normalizar(cliente.Objetivo);

        var consulta = context.Rutinas
            .AsNoTracking()
            .Where(r => r.Estado == "ACTIVA" && r.RutinaEjercicios.Any());

        if (rutinaIds != null)
        {
            var ids = rutinaIds.ToList();
            consulta = context.Rutinas.AsNoTracking().Where(r => ids.Contains(r.RutinaId));
        }

        var rutinas = await consulta
            .Select(r => new
            {
                r.RutinaId,
                r.Nombre,
                r.Objetivo,
                r.Nivel,
                Ejercicios = r.RutinaEjercicios.Count,
                Promedio = r.Recomendacions
                    .Where(rc => rc.CalificacionRecomendacion != null)
                    .Average(rc => (double?)rc.CalificacionRecomendacion!.Valor),
                Calificaciones = r.Recomendacions.Count(rc => rc.CalificacionRecomendacion != null)
            })
            .ToListAsync();

        var resultado = new List<EvaluacionRutina>();

        foreach (var r in rutinas)
        {
            var ev = new EvaluacionRutina
            {
                RutinaId = r.RutinaId,
                Nombre = r.Nombre,
                Objetivo = r.Objetivo,
                Nivel = r.Nivel,
                CantidadEjercicios = r.Ejercicios
            };

            // 1. Objetivo
            double fObjetivo;
            var objRutina = Normalizar(r.Objetivo);
            if (string.IsNullOrEmpty(objetivoCliente))
            {
                fObjetivo = 0.5;
                ev.Motivos.Add("El cliente no tiene un objetivo registrado (criterio neutro).");
            }
            else if (string.IsNullOrEmpty(objRutina))
            {
                fObjetivo = 0.5;
                ev.Motivos.Add("La rutina no tiene objetivo definido (criterio neutro).");
            }
            else if (objRutina.Contains(objetivoCliente) || objetivoCliente.Contains(objRutina))
            {
                fObjetivo = 1;
                ev.Motivos.Add($"El objetivo coincide con el del cliente ({r.Objetivo}).");
            }
            else
            {
                fObjetivo = 0;
                ev.Motivos.Add($"El objetivo de la rutina ({r.Objetivo}) no coincide con el del cliente ({cliente.Objetivo}).");
            }

            // 2. Nivel
            double fNivel;
            var nivRutina = Normalizar(r.Nivel);
            var origenNivel = nivelInferido ? "estimado por su asistencia" : "registrado";
            if (!Niveles.Contains(nivRutina))
            {
                fNivel = 0.5;
                ev.Motivos.Add("La rutina no tiene nivel definido (criterio neutro).");
            }
            else
            {
                var dif = Math.Abs(Array.IndexOf(Niveles, nivRutina) - Array.IndexOf(Niveles, nivelCliente));
                fNivel = dif == 0 ? 1 : dif == 1 ? 0.5 : 0;
                ev.Motivos.Add(dif == 0
                    ? $"El nivel coincide con el del cliente ({Titulo(nivelCliente)}, {origenNivel})."
                    : $"Nivel de la rutina {Titulo(nivRutina)}; cliente {Titulo(nivelCliente)} ({origenNivel}).");
            }

            // 3. Calificaciones previas (HU-40)
            double fCalificacion;
            if (r.Promedio.HasValue)
            {
                fCalificacion = (r.Promedio.Value - 1) / 4.0;
                ev.Motivos.Add($"Calificación promedio de clientes: {r.Promedio.Value:0.0}/5 ({r.Calificaciones} calificación(es)).");
            }
            else
            {
                fCalificacion = 0.5;
                ev.Motivos.Add("Sin calificaciones previas (criterio neutro).");
            }

            var puntaje = p.PesoObjetivo!.Value * fObjetivo
                        + p.PesoNivel!.Value * fNivel
                        + p.PesoCalificacion!.Value * fCalificacion;

            ev.Puntaje = (int)Math.Round(Math.Clamp(puntaje, 0, 100));
            resultado.Add(ev);
        }

        return resultado
            .OrderByDescending(e => e.Puntaje)
            .ThenBy(e => e.Nombre)
            .ToList();
    }

    // Genera nuevas recomendaciones PENDIENTES; devuelve cuántas se crearon.
    public static async Task<int> GenerarAsync(KroTrainingContext context, int clienteId)
    {
        var p = await CargarParametrosAsync(context);

        // No se repiten rutinas ya recomendadas (pendientes, aprobadas o rechazadas).
        var yaRecomendadas = await context.Recomendacions
            .AsNoTracking()
            .Where(r => r.ClienteId == clienteId)
            .Select(r => r.RutinaSugeridaId)
            .ToListAsync();

        var asignadas = p.ExcluirAsignadas
            ? await context.AsignacionRutinas
                .AsNoTracking()
                .Where(a => a.ClienteId == clienteId && a.Estado == "ACTIVA")
                .Select(a => a.RutinaId)
                .ToListAsync()
            : new List<int>();

        var candidatas = (await EvaluarAsync(context, clienteId, p))
            .Where(e => !yaRecomendadas.Contains(e.RutinaId) && !asignadas.Contains(e.RutinaId))
            .Where(e => e.Puntaje >= p.PuntajeMinimo!.Value)
            .Take(p.MaxRecomendaciones!.Value)
            .ToList();

        foreach (var c in candidatas)
        {
            context.Recomendacions.Add(new Recomendacion
            {
                ClienteId = clienteId,
                RutinaSugeridaId = c.RutinaId,
                Fecha = DateTime.Now,
                Estado = "PENDIENTE"
            });
        }

        if (candidatas.Count > 0)
            await context.SaveChangesAsync();

        return candidatas.Count;
    }

    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "";

        var descompuesto = texto.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string Titulo(string nivel) =>
        nivel.Length == 0 ? nivel : nivel[0] + nivel[1..].ToLowerInvariant();
}
