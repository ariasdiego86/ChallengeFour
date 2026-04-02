namespace AdventureWorksRestDemo.Model;

public record ProductDescriptionDto(
    int ProductDescriptionID,
    string Description,
    Guid RowGuid,
    DateTime ModifiedDate
);

public record CreateProductDescriptionRequest(string Description);

public record UpdateProductDescriptionRequest(string Description);

public record PatchProductDescriptionRequest(string? Description);
