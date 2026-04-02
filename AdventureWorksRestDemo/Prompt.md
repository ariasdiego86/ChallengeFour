You are an expert .NET backend developer specializing in Minimal APIs and Entity Framework Core. I have an existing project in `program.cs` and I need you to add new endpoints **only below the comment `//New Endpoints for table Production.ProductDescription`**, without touching any of the existing code.

## Database
AdventureWorks2025 — relevant tables:
- `Production.ProductDescription` → Full CRUD + PATCH endpoint
- `Production.Product` → GET endpoint only

## Implementation Requirements

**Endpoint Structure:**
- Group the endpoints by table using `RouteGroupBuilder`, following this pattern:
```csharp
RouteGroupBuilder productDescriptions = app.MapGroup("/productdescriptions");
productDescriptions.MapGet("/", GetAllProductDescriptions);
productDescriptions.MapGet("/{id}", GetProductDescription);
productDescriptions.MapPost("/", CreateProductDescription);
productDescriptions.MapPut("/{id}", UpdateProductDescription);
productDescriptions.MapPatch("/{id}", PatchProductDescription);
productDescriptions.MapDelete("/{id}", DeleteProductDescription);

RouteGroupBuilder products = app.MapGroup("/products");
products.MapGet("/", GetAllProducts);
```

**Handler signature — mandatory:**
```csharp
static async Task<IResult> MethodName(...)
```

**Result returns — mandatory, using `TypedResults`:**
```csharp
return TypedResults.Created($"/productdescriptions/{item.Id}", dto);
return TypedResults.Ok(dto);
return TypedResults.NotFound();
return TypedResults.NoContent();
```

**DTOs:**
- Create all necessary DTOs in a folder named `Model`
- Use them in all endpoints for both input and output

**Swagger:**
- Add Swagger for basic documentation and testing
- Keep it simple, just the standard configuration with `builder.Services.AddEndpointsApiExplorer()` and `builder.Services.AddSwaggerGen()`

**Code Quality:**
- Clean, organized, and as concise as possible without sacrificing best practices
- Proper error handling (404, 400, etc.)
- Everything must coexist within `program.cs` without breaking existing code

## After the code

Provide a table or list with **all the endpoint URLs** for testing in Postman, using `http://localhost:5005` as the base URL, and include the **sample JSON** for every endpoint that requires a body (POST, PUT, PATCH).