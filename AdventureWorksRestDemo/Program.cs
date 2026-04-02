using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using AdventureWorksRestDemo.Model;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/api/products/top/{top:int}", async (int top, HttpContext http) =>
{
   var connStr = app.Configuration.GetConnectionString("AdventureWorks");
   await using var conn = new SqlConnection(connStr);
   await conn.OpenAsync();
   // Use the connection string to query the database and return the top products
   await using var cmd = conn.CreateCommand();
   cmd.CommandText = @"select TOP(@Top)
                       ProductID, Name, ProductNumber, ListPrice
                       from Production.Product
                       WHERE ListPrice  > 0
                       ORDER BY ListPrice desc";

    cmd.Parameters.Add(new SqlParameter("@Top", System.Data.SqlDbType.Int){Value = top});
    await using var reader = await cmd.ExecuteReaderAsync();                   

    var items = new List<object>();
    while (await reader.ReadAsync())
    {
        items.Add(new
            {
                ProductID = reader.GetInt32(0),
                Name = reader.GetString(1),
                ProductNumber = reader.GetString(2),
                ListPrice = reader.GetDecimal(3)
            }
        );
    }

    return items;

});

app.MapPost("/api/categories", async(CreateCategoryRequest request, IConfiguration config) =>
{
    
    var connStr = app.Configuration.GetConnectionString("AdventureWorks");
   await using var conn = new SqlConnection(connStr);
   await conn.OpenAsync();
   // Use the connection string to query the database and return the top products
   await using var cmd = conn.CreateCommand();
   cmd.CommandText = @"insert into Production.ProductCategory (Name)
OUTPUT  INSERTED.ProductCategoryID, 
        INSERTED.Name, 
        INSERTED.rowguid, 
        INSERTED.ModifiedDate
VALUES (@Name)";

    cmd.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 50){Value = request.Name});
    await using var reader = await cmd.ExecuteReaderAsync();                   

    var items = new List<object>();
    while (await reader.ReadAsync())
    {
        var inserted = new
        {
            ProductCategoryID = reader.GetInt32(0),
            Name = reader.IsDBNull(1) ? null : reader.GetString(1),
            rowguid = reader.IsDBNull(2) ? (System.Guid?)null : reader.GetGuid(2),
            modifiedDate = reader.IsDBNull(3) ? (System.DateTime?)null : reader.GetDateTime(3)        
        };
         return Results.Json(inserted);
      }    
    return Results.Problem(title    : "Insert failed", statusCode: 500);
});

// PUT endpoint to update a category
app.MapPut("/api/categories/{id:int}", async (int id, UpdateCategoryRequest request, IConfiguration config) =>
{
    if (string.IsNullOrWhiteSpace(request?.Name))
    {
        return Results.BadRequest(new { message = "Name is required" });
    }

    try
    {
        var connStr = config.GetConnectionString("AdventureWorks");
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        // Check existence
        await using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = @"SELECT COUNT(1) FROM Production.ProductCategory WHERE ProductCategoryID = @Id";
        checkCmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });
        var scalar = await checkCmd.ExecuteScalarAsync();
        var exists = scalar != null && System.Convert.ToInt32(scalar) > 0;

        if (!exists)
        {
            return Results.NotFound(new { message = $"Category with id {id} was not found" });
        }

        // Update the category
        await using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = @"UPDATE Production.ProductCategory
SET Name = @Name, ModifiedDate = GETDATE()
WHERE ProductCategoryID = @Id";
        updateCmd.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar) { Value = request.Name });
        updateCmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });
        var affected = await updateCmd.ExecuteNonQueryAsync();

        // Read back the updated row
        await using var selectCmd = conn.CreateCommand();
        selectCmd.CommandText = @"SELECT ProductCategoryID, Name, RowGuid, ModifiedDate
FROM Production.ProductCategory
WHERE ProductCategoryID = @Id";
        selectCmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        await using var reader = await selectCmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var updated = new
            {
                ProductCategoryID = reader.GetInt32(0),
                Name = reader.IsDBNull(1) ? null : reader.GetString(1),
                RowGuid = reader.IsDBNull(2) ? (System.Guid?)null : reader.GetGuid(2),
                ModifiedDate = reader.IsDBNull(3) ? (System.DateTime?)null : reader.GetDateTime(3)
            };

            return Results.Json(updated);
        }

        return Results.Problem(title: "Update failed", detail: "Could not read updated row.", statusCode: 500);
    }
    catch (SqlException ex)
    {
        return Results.Problem(title: "Database update failed", detail: ex.Message, statusCode: 500);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Server error", detail: ex.Message, statusCode: 500);
    }
});

// DELETE endpoint to delete a category (checks existence)
app.MapDelete("/api/categories/{id:int}", async (int id, IConfiguration config) =>
{
    try
    {
        var connStr = config.GetConnectionString("AdventureWorks");
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT COUNT(1) FROM Production.ProductCategory WHERE ProductCategoryID = @Id";
        cmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        var scalar = await cmd.ExecuteScalarAsync();
        var exists = scalar != null && System.Convert.ToInt32(scalar) > 0;

        if (!exists)
        {
            return Results.NotFound(new { message = $"Category with id {id} was not found" });
        }

        // Delete the category
        await using var deleteCmd = conn.CreateCommand();
        deleteCmd.CommandText = @"DELETE FROM Production.ProductCategory WHERE ProductCategoryID = @Id";
        deleteCmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        var deleted = await deleteCmd.ExecuteNonQueryAsync();

        if (deleted == 0)
        {
            return Results.Problem(title: "Delete failed", detail: "Could not delete the category.", statusCode: 500);
        }

        return Results.Ok(new { message = $"Category with id {id} was deleted successfully" });
    }
    catch (SqlException ex)
    {
        return Results.Problem(title: "Database delete failed", detail: ex.Message, statusCode: 500);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Server error", detail: ex.Message, statusCode: 500);
    }
});

//------------------------------New Endpoints for table Production.ProductDescription and endpoint get for Production.Product---------------------------------

app.UseSwagger();
app.UseSwaggerUI();

RouteGroupBuilder productDescriptions = app.MapGroup("/productdescriptions");
productDescriptions.MapGet("/", GetAllProductDescriptions);
productDescriptions.MapGet("/{id}", GetProductDescription);
productDescriptions.MapPost("/", CreateProductDescription);
productDescriptions.MapPut("/{id}", UpdateProductDescription);
productDescriptions.MapPatch("/{id}", PatchProductDescription);
productDescriptions.MapDelete("/{id}", DeleteProductDescription);

RouteGroupBuilder products = app.MapGroup("/products");
products.MapGet("/", GetAllProducts);
products.MapGet("/paged", GetProductsPaged);

static async Task<IResult> GetAllProductDescriptions(IConfiguration config)
{
    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    var items = new List<ProductDescriptionDto>();

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT ProductDescriptionID, Description, rowguid, ModifiedDate
                            FROM Production.ProductDescription
                            ORDER BY ProductDescriptionID";

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ProductDescriptionDto(
                ProductDescriptionID: reader.GetInt32(0),
                Description: reader.GetString(1),
                RowGuid: reader.GetGuid(2),
                ModifiedDate: reader.GetDateTime(3)
            ));
        }

        return TypedResults.Ok(items);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> GetProductDescription(int id, IConfiguration config)
{
    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT ProductDescriptionID, Description, rowguid, ModifiedDate
                            FROM Production.ProductDescription
                            WHERE ProductDescriptionID = @Id";
        cmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return TypedResults.NotFound();
        }

        var item = new ProductDescriptionDto(
            ProductDescriptionID: reader.GetInt32(0),
            Description: reader.GetString(1),
            RowGuid: reader.GetGuid(2),
            ModifiedDate: reader.GetDateTime(3)
        );

        return TypedResults.Ok(item);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> CreateProductDescription(CreateProductDescriptionRequest request, IConfiguration config)
{
    if (request is null || string.IsNullOrWhiteSpace(request.Description))
    {
        return TypedResults.BadRequest(new { message = "Description is required." });
    }

    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"INSERT INTO Production.ProductDescription (Description)
                            OUTPUT INSERTED.ProductDescriptionID, INSERTED.Description, INSERTED.rowguid, INSERTED.ModifiedDate
                            VALUES (@Description)";
        cmd.Parameters.Add(new SqlParameter("@Description", System.Data.SqlDbType.NVarChar, 400) { Value = request.Description.Trim() });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return TypedResults.Problem("Insert failed.");
        }

        var created = new ProductDescriptionDto(
            ProductDescriptionID: reader.GetInt32(0),
            Description: reader.GetString(1),
            RowGuid: reader.GetGuid(2),
            ModifiedDate: reader.GetDateTime(3)
        );

        return TypedResults.Created($"/productdescriptions/{created.ProductDescriptionID}", created);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> UpdateProductDescription(int id, UpdateProductDescriptionRequest request, IConfiguration config)
{
    if (request is null || string.IsNullOrWhiteSpace(request.Description))
    {
        return TypedResults.BadRequest(new { message = "Description is required." });
    }

    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Production.ProductDescription
                            SET Description = @Description, ModifiedDate = GETDATE()
                            OUTPUT INSERTED.ProductDescriptionID, INSERTED.Description, INSERTED.rowguid, INSERTED.ModifiedDate
                            WHERE ProductDescriptionID = @Id";
        cmd.Parameters.Add(new SqlParameter("@Description", System.Data.SqlDbType.NVarChar, 400) { Value = request.Description.Trim() });
        cmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return TypedResults.NotFound();
        }

        var updated = new ProductDescriptionDto(
            ProductDescriptionID: reader.GetInt32(0),
            Description: reader.GetString(1),
            RowGuid: reader.GetGuid(2),
            ModifiedDate: reader.GetDateTime(3)
        );

        return TypedResults.Ok(updated);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> PatchProductDescription(int id, PatchProductDescriptionRequest request, IConfiguration config)
{
    if (request is null || request.Description is null)
    {
        return TypedResults.BadRequest(new { message = "At least one field must be provided for patching." });
    }

    var description = request.Description?.Trim();
    if (string.IsNullOrWhiteSpace(description))
    {
        return TypedResults.BadRequest(new { message = "Description cannot be empty." });
    }

    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE Production.ProductDescription
                            SET Description = @Description, ModifiedDate = GETDATE()
                            OUTPUT INSERTED.ProductDescriptionID, INSERTED.Description, INSERTED.rowguid, INSERTED.ModifiedDate
                            WHERE ProductDescriptionID = @Id";
        cmd.Parameters.Add(new SqlParameter("@Description", System.Data.SqlDbType.NVarChar, 400) { Value = description });
        cmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return TypedResults.NotFound();
        }

        var updated = new ProductDescriptionDto(
            ProductDescriptionID: reader.GetInt32(0),
            Description: reader.GetString(1),
            RowGuid: reader.GetGuid(2),
            ModifiedDate: reader.GetDateTime(3)
        );

        return TypedResults.Ok(updated);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> DeleteProductDescription(int id, IConfiguration config)
{
    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"DELETE FROM Production.ProductDescription WHERE ProductDescriptionID = @Id";
        cmd.Parameters.Add(new SqlParameter("@Id", System.Data.SqlDbType.Int) { Value = id });

        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.NoContent();
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> GetAllProducts(IConfiguration config)
{
    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    var items = new List<ProductDto>();

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT ProductID, Name, ProductNumber, ListPrice
                            FROM Production.Product
                            ORDER BY ProductID";

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ProductDto(
                ProductID: reader.GetInt32(0),
                Name: reader.GetString(1),
                ProductNumber: reader.GetString(2),
                ListPrice: reader.GetDecimal(3)
            ));
        }

        return TypedResults.Ok(items);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}

static async Task<IResult> GetProductsPaged(IConfiguration config, int pagina = 1, int cantidad = 20)
{
    if (pagina < 1)
    {
        return TypedResults.BadRequest(new { message = "El parametro 'pagina' debe ser mayor o igual a 1." });
    }

    if (cantidad <= 0)
    {
        return TypedResults.BadRequest(new { message = "El parametro 'cantidad' debe ser mayor a 0." });
    }

    var connStr = config.GetConnectionString("AdventureWorks");
    if (string.IsNullOrWhiteSpace(connStr))
    {
        return TypedResults.Problem("Connection string 'AdventureWorks' was not found.");
    }

    var offset = (pagina - 1) * cantidad;
    var items = new List<ProductDto>();
    int totalRegistros = 0;

    try
    {
        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT COUNT(*) FROM Production.Product;

                            SELECT ProductID, Name, ProductNumber, ListPrice
                            FROM Production.Product
                            ORDER BY ProductID
                            OFFSET @Offset ROWS FETCH NEXT @Cantidad ROWS ONLY;";
        cmd.Parameters.Add(new SqlParameter("@Offset", System.Data.SqlDbType.Int) { Value = offset });
        cmd.Parameters.Add(new SqlParameter("@Cantidad", System.Data.SqlDbType.Int) { Value = cantidad });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            totalRegistros = reader.GetInt32(0);
        }

        await reader.NextResultAsync();

        while (await reader.ReadAsync())
        {
            items.Add(new ProductDto(
                ProductID: reader.GetInt32(0),
                Name: reader.GetString(1),
                ProductNumber: reader.GetString(2),
                ListPrice: reader.GetDecimal(3)
            ));
        }

        int totalPaginas = (int)Math.Ceiling(totalRegistros / (double)cantidad);

        var response = new ProductPaginationResponseDto(
            Pagina: pagina,
            CantidadSolicitada: cantidad,
            TotalRegistros: totalRegistros,
            TotalPaginas: totalPaginas,
            CantidadDevuelta: items.Count,
            Data: items
        );

        return TypedResults.Ok(response);
    }
    catch (SqlException ex)
    {
        return TypedResults.Problem($"Database error: {ex.Message}");
    }
}


app.Run();

public record CreateCategoryRequest(string Name);
public record UpdateCategoryRequest(string Name);