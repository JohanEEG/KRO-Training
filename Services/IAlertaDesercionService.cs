using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;

namespace KROTraining.Services;

public interface IAlertaDesercionService
{
    Task<bool> GenerarSiCorrespondeAsync(
        PrediccionDesercion prediccion,
        string motivo,
        CancellationToken cancellationToken = default);
}
