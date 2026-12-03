using System.Threading;
using System.Threading.Tasks;
using KROTraining.Models;

namespace KROTraining.Services;

public interface IConfiguracionGeneralService
{
    Task<ConfiguracionGeneralViewModel> ObtenerAsync(CancellationToken cancellationToken = default);

    Task<bool> GuardarAsync(
        ConfiguracionGeneralViewModel model,
        int administradorId,
        CancellationToken cancellationToken = default);
}
