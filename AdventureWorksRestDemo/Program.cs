using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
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

app.Run();

public record CreateCategoryRequest(string Name);
public record UpdateCategoryRequest(string Name);