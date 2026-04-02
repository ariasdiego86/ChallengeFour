namespace AdventureWorksRestDemo.Model;

public record ProductDto(
    int ProductID,
    string Name,
    string ProductNumber,
    decimal ListPrice
);

public record ProductPaginationResponseDto(
    int Pagina,
    int CantidadSolicitada,
    int TotalRegistros,
    int TotalPaginas,
    int CantidadDevuelta,
    List<ProductDto> Data
);
