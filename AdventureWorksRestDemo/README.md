# README - New Features Added

This document describes only the new elements that were added to the project.

## 1) Endpoint grouping with RouteGroupBuilder

`RouteGroupBuilder` was used through `app.MapGroup(...)` to organize endpoints by resource:

- Group `/productdescriptions`: CRUD + PATCH operations for `Production.ProductDescription`.
- Group `/products`: general query and paginated query for `Production.Product`.

Applied benefits:

- Clearer and more consistent routes.
- Better maintainability by separating responsibilities by table.
- Scalability to add future endpoints inside each group.

## 2) New endpoints added

Base path of the groups:

- `/productdescriptions`
- `/products`

### ProductDescription

| Method | Route | Main function | Input | Expected response |
|---|---|---|---|---|
| GET | `/productdescriptions/` | Lists all product descriptions | No body | `200 OK` with a list of `ProductDescriptionDto` |
| GET | `/productdescriptions/{id}` | Gets one description by id | `id` in route | `200 OK` with `ProductDescriptionDto`, `404 NotFound` if it does not exist |
| POST | `/productdescriptions/` | Creates a new description | `CreateProductDescriptionRequest` | `201 Created` with `ProductDescriptionDto`, `400 BadRequest` if description is missing |
| PUT | `/productdescriptions/{id}` | Replaces the description of an existing record | `id` + `UpdateProductDescriptionRequest` | `200 OK` with `ProductDescriptionDto`, `404 NotFound` if it does not exist |
| PATCH | `/productdescriptions/{id}` | Partially updates the description | `id` + `PatchProductDescriptionRequest` | `200 OK` with `ProductDescriptionDto`, `400 BadRequest` if payload is invalid, `404 NotFound` if it does not exist |
| DELETE | `/productdescriptions/{id}` | Deletes a description by id | `id` in route | `204 NoContent`, `404 NotFound` if it does not exist |

### Product

| Method | Route | Main function | Input | Expected response |
|---|---|---|---|---|
| GET | `/products/` | Lists products | No body | `200 OK` with a list of `ProductDto` |
| GET | `/products/paged` | Lists products with dynamic pagination | Query params `pagina` and `cantidad` | `200 OK` with `ProductPaginationResponseDto`, `400 BadRequest` if parameters are invalid |

Behavior of the paginated endpoint `/products/paged`:

- Default values:
- `pagina=1`
- `cantidad=20`
- Pagination formula:
- `offset = (pagina - 1) * cantidad`
- Returns pagination metadata:
- `TotalRegistros`
- `TotalPaginas`
- `CantidadDevuelta`

Example:

- `/products/paged?pagina=2&cantidad=20`

## 3) DTO usage

DTOs were added in the `Model` folder to decouple API contracts from internal data:

### `Model/ProductDescriptionDtos.cs`

- `ProductDescriptionDto`: output for `ProductDescription` queries.
- `CreateProductDescriptionRequest`: input for POST.
- `UpdateProductDescriptionRequest`: input for PUT.
- `PatchProductDescriptionRequest`: input for PATCH.

### `Model/ProductDtos.cs`

- `ProductDto`: output for product queries.
- `ProductPaginationResponseDto`: output for the paginated endpoint with metadata and product list.

Applied advantages:

- Clear input and output contracts.
- Simpler validations in handlers.
- API evolution without coupling to the full physical schema.

## 4) Swagger (documentation and testing)

Standard Swagger configuration was added to discover and test endpoints:

- `builder.Services.AddEndpointsApiExplorer();`
- `builder.Services.AddSwaggerGen();`
- `app.UseSwagger();`
- `app.UseSwaggerUI();`

Usage:

- Run the API.
- Open `/swagger` in the browser.
- Test each endpoint from the UI.

## 5) Implementation note

The new handlers use async signatures and `TypedResults` for typed HTTP responses, keeping consistency for states like `Ok`, `Created`, `NotFound`, `NoContent`, and `BadRequest`.
