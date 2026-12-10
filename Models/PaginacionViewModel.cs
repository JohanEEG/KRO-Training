namespace KROTraining.Models
{
    // Paginación del lado del servidor (listados que pueden crecer mucho, como Auditoría).
    // Se muestra con el partial _Paginacion, que conserva los filtros de la URL.
    public class PaginacionViewModel
    {
        public const int TamanoPorDefecto = 10;

        public int Pagina { get; init; } = 1;
        public int TotalPaginas { get; init; } = 1;
        public int TotalRegistros { get; init; }
        public int TamanoPagina { get; init; } = TamanoPorDefecto;

        public int Desde => TotalRegistros == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;
        public int Hasta => Math.Min(Pagina * TamanoPagina, TotalRegistros);

        public static PaginacionViewModel Crear(int totalRegistros, int paginaSolicitada, int tamanoPagina = TamanoPorDefecto)
        {
            int totalPaginas = Math.Max(1, (int)Math.Ceiling(totalRegistros / (double)tamanoPagina));
            return new PaginacionViewModel
            {
                Pagina = Math.Clamp(paginaSolicitada, 1, totalPaginas),
                TotalPaginas = totalPaginas,
                TotalRegistros = totalRegistros,
                TamanoPagina = tamanoPagina
            };
        }

        public int Saltar => (Pagina - 1) * TamanoPagina;
    }
}
