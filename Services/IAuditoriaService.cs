using System.Threading;
using System.Threading.Tasks;

namespace KROTraining.Services;

public interface IAuditoriaService
{
    Task RegistrarAsync(
        int usuarioId,
        string accion,
        string modulo,
        string descripcion,
        string resultado,
        CancellationToken cancellationToken = default);
}
