namespace CasaEmpenos.Shared.Results;

public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int TamanioPagina)
{
    public int TotalPaginas => TamanioPagina == 0 ? 0 : (int)Math.Ceiling(Total / (double)TamanioPagina);
}
