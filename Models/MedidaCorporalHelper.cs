using Microsoft.EntityFrameworkCore;

namespace KROTraining.Models;

// Regla de negocio: un cliente tiene como máximo UNA medida corporal por día.
// Las medidas del cliente (Mis medidas) y el peso/estatura de las evaluaciones del
// entrenador comparten el mismo historial (MEDIDA_CORPORAL), que es el que se ve en
// "Mis medidas" / "Mi evolución" y el que usan las metas de peso.
public static class MedidaCorporalHelper
{
    public static Task<MedidaCorporal?> ObtenerMedidaDeHoyAsync(
        KroTrainingContext context, int clienteId, bool seguimiento = false)
    {
        var hoy = DateTime.Today;
        var manana = hoy.AddDays(1);

        var consulta = context.MedidasCorporales
            .Where(m => m.ClienteId == clienteId && m.Fecha >= hoy && m.Fecha < manana);

        if (!seguimiento)
            consulta = consulta.AsNoTracking();

        return consulta
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.MedidaId)
            .FirstOrDefaultAsync();
    }

    // Usado por las evaluaciones del entrenador: si el cliente ya tiene la medida de hoy,
    // se actualizan su peso y estatura; si no, se crea. No llama a SaveChanges.
    // Devuelve true si actualizó una medida existente.
    // Guarda las medidas de la evaluación del entrenador en el historial del cliente.
    // Si ya existe la medida de hoy, se actualiza; si no, se crea. Calcula el IMC.
    // No llama a SaveChanges. Devuelve true si actualizó una medida existente.
    public static async Task<bool> GuardarMedidasDelDiaAsync(
        KroTrainingContext context,
        int clienteId,
        DateTime fecha,
        decimal peso,
        decimal estatura,
        MedidasDetalleViewModel detalle,
        int? edad = null)
    {
        var medida = await ObtenerMedidaDeHoyAsync(context, clienteId, seguimiento: true);
        var actualizada = medida != null;

        medida ??= new MedidaCorporal { ClienteId = clienteId, Fecha = fecha };

        medida.Peso = peso;
        medida.Estatura = estatura;
        medida.Imc = Math.Round(peso / (estatura * estatura), 2);
        if (edad.HasValue) medida.Edad = edad;

        medida.Cintura = detalle.Cintura;
        medida.Cadera = detalle.Cadera;
        medida.Pecho = detalle.Pecho;
        medida.Abdomen = detalle.Abdomen;
        medida.BrazoIzquierdo = detalle.BrazoIzquierdo;
        medida.BrazoDerecho = detalle.BrazoDerecho;
        medida.PiernaDerecha = detalle.PiernaDerecha;
        medida.PiernaIzquierda = detalle.PiernaIzquierda;
        medida.PantorrillaIzquierda = detalle.PantorrillaIzquierda;
        medida.PantorrillaDerecha = detalle.PantorrillaDerecha;
        medida.GrasaCorporalPorcentaje = detalle.GrasaCorporalPorcentaje;
        medida.MasaMuscularPorcentaje = detalle.MasaMuscularPorcentaje;
        medida.GrasaVisceralPorcentaje = detalle.GrasaVisceralPorcentaje;
        medida.EdadMetabolica = detalle.EdadMetabolica;

        if (!actualizada)
            context.MedidasCorporales.Add(medida);

        return actualizada;
    }

    // Última estatura registrada del cliente (la estatura solo se pide en la evaluación inicial).
    public static async Task<decimal?> ObtenerUltimaEstaturaAsync(KroTrainingContext context, int clienteId)
    {
        return await context.MedidasCorporales
            .AsNoTracking()
            .Where(m => m.ClienteId == clienteId)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.MedidaId)
            .Select(m => (decimal?)m.Estatura)
            .FirstOrDefaultAsync();
    }
}

public static class EntrenadorHelper
{
    // Entrenador activo con menos clientes activos asignados (desempate por id).
    public static async Task<int?> ElegirEntrenadorConMenosClientesAsync(KroTrainingContext context)
    {
        return await context.Entrenadors
            .AsNoTracking()
            .Where(e => e.Usuario.Estado == "ACTIVO" && e.Usuario.Rol.Nombre == "ENTRENADOR")
            .OrderBy(e => e.Clientes.Count(c => c.Usuario.Estado == "ACTIVO"))
            .ThenBy(e => e.UsuarioId)
            .Select(e => (int?)e.UsuarioId)
            .FirstOrDefaultAsync();
    }

    public static async Task<List<(int Id, string Nombre)>> ListarActivosAsync(KroTrainingContext context)
    {
        var lista = await context.Entrenadors
            .AsNoTracking()
            .Where(e => e.Usuario.Estado == "ACTIVO" && e.Usuario.Rol.Nombre == "ENTRENADOR")
            .OrderBy(e => e.Usuario.Nombre)
            .Select(e => new { e.UsuarioId, e.Usuario.Nombre })
            .ToListAsync();

        return lista.Select(x => (x.UsuarioId, x.Nombre)).ToList();
    }

    // Reparte los clientes activos entre los entrenadores activos para que todos tengan
    // la misma cantidad (con diferencia máxima de 1). Mueve la menor cantidad posible:
    // los clientes bien asignados se quedan con su entrenador; solo se mueven los sobrantes
    // y los que no tienen entrenador o lo tienen inactivo / con otro rol.
    // Guarda los cambios y devuelve cuántos clientes cambiaron de entrenador.
    public static async Task<int> ReasignarClientesAsync(KroTrainingContext context)
    {
        var entrenadores = await context.Entrenadors
            .AsNoTracking()
            .Where(e => e.Usuario.Estado == "ACTIVO" && e.Usuario.Rol.Nombre == "ENTRENADOR")
            .Select(e => e.UsuarioId)
            .ToListAsync();

        if (entrenadores.Count == 0)
            return 0;

        var clientes = await context.Clientes
            .Where(c => c.Usuario.Estado == "ACTIVO" && c.Usuario.Rol.Nombre == "CLIENTE")
            .OrderBy(c => c.UsuarioId)
            .ToListAsync();

        var porEntrenador = entrenadores.ToDictionary(id => id, _ => new List<Cliente>());
        var sinAsignar = new List<Cliente>();

        foreach (var c in clientes)
        {
            if (c.EntrenadorId.HasValue && porEntrenador.TryGetValue(c.EntrenadorId.Value, out var lista))
                lista.Add(c);
            else
                sinAsignar.Add(c);
        }

        // Cupo por entrenador: base y, para los que más clientes tienen, base + 1.
        int total = clientes.Count, k = entrenadores.Count;
        int baseCupo = total / k, extra = total % k;

        var orden = porEntrenador
            .OrderByDescending(p => p.Value.Count)
            .ThenBy(p => p.Key)
            .Select(p => p.Key)
            .ToList();

        var cupo = new Dictionary<int, int>();
        for (int i = 0; i < orden.Count; i++)
            cupo[orden[i]] = baseCupo + (i < extra ? 1 : 0);

        // Los que exceden su cupo liberan a sus clientes más recientes.
        foreach (var id in orden)
        {
            var lista = porEntrenador[id];
            while (lista.Count > cupo[id])
            {
                var ultimo = lista[^1];
                lista.RemoveAt(lista.Count - 1);
                sinAsignar.Add(ultimo);
            }
        }

        // Se completan los cupos, empezando por el entrenador con menos clientes.
        int movidos = 0;
        foreach (var c in sinAsignar.OrderBy(c => c.UsuarioId))
        {
            var destino = porEntrenador
                .Where(p => p.Value.Count < cupo[p.Key])
                .OrderBy(p => p.Value.Count)
                .ThenBy(p => p.Key)
                .Select(p => p.Key)
                .First();

            if (c.EntrenadorId != destino)
            {
                c.EntrenadorId = destino;
                movidos++;
            }
            porEntrenador[destino].Add(c);
        }

        if (movidos > 0)
            await context.SaveChangesAsync();

        return movidos;
    }

    // Asigna SOLO a los clientes activos que no tienen entrenador activo (sin entrenador o con uno dado de baja)
    // al entrenador activo con menos clientes. No mueve a los clientes que ya tienen entrenador activo.
    // Úsese al dar de baja un entrenador o al crear clientes; nunca al agregar un entrenador nuevo.
    public static async Task<int> AsignarClientesSinEntrenadorAsync(KroTrainingContext context)
    {
        var entrenadores = await context.Entrenadors
            .AsNoTracking()
            .Where(e => e.Usuario.Estado == "ACTIVO" && e.Usuario.Rol.Nombre == "ENTRENADOR")
            .Select(e => e.UsuarioId)
            .ToListAsync();

        if (entrenadores.Count == 0)
            return 0;

        var clientes = await context.Clientes
            .Where(c => c.Usuario.Estado == "ACTIVO" && c.Usuario.Rol.Nombre == "CLIENTE")
            .OrderBy(c => c.UsuarioId)
            .ToListAsync();

        var carga = entrenadores.ToDictionary(id => id, _ => 0);
        foreach (var c in clientes)
        {
            if (c.EntrenadorId.HasValue && carga.ContainsKey(c.EntrenadorId.Value))
                carga[c.EntrenadorId.Value]++;
        }

        int movidos = 0;
        foreach (var c in clientes.Where(c => !c.EntrenadorId.HasValue || !carga.ContainsKey(c.EntrenadorId.Value)))
        {
            var destino = carga.OrderBy(p => p.Value).ThenBy(p => p.Key).First().Key;
            c.EntrenadorId = destino;
            carga[destino]++;
            movidos++;
        }

        if (movidos > 0)
            await context.SaveChangesAsync();

        return movidos;
    }

    public static Task<bool> EsEntrenadorActivoAsync(KroTrainingContext context, int id) =>
        context.Entrenadors.AnyAsync(e =>
            e.UsuarioId == id && e.Usuario.Estado == "ACTIVO" && e.Usuario.Rol.Nombre == "ENTRENADOR");
}
