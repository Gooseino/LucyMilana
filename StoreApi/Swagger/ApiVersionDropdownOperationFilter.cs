using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace StoreApi.Swagger;

/// <summary>
/// Для методов /api/products показывает выбор версии API
/// с фиксированными значениями 1.0 и 2.0 непосредственно в параметрах метода.
/// Сама маршрутизация выполняется библиотекой Asp.Versioning.
/// </summary>
public sealed class ApiVersionDropdownOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.RelativePath is not string route ||
            !route.StartsWith("api/products", StringComparison.OrdinalIgnoreCase))
            return;

        operation.Parameters ??= new List<OpenApiParameter>();
        var versionParameter = operation.Parameters.FirstOrDefault(p =>
            p.Name.Equals("api-version", StringComparison.OrdinalIgnoreCase) &&
            p.In == ParameterLocation.Query);

        if (versionParameter is null)
        {
            versionParameter = new OpenApiParameter
            {
                Name = "api-version",
                In = ParameterLocation.Query
            };
            operation.Parameters.Insert(0, versionParameter);
        }

        versionParameter.Required = true;
        versionParameter.Description = "Выберите версию API: 1.0 или 2.0";
        versionParameter.Schema = new OpenApiSchema
        {
            Type = "string",
            Enum = new List<IOpenApiAny>
            {
                new OpenApiString("1.0"),
                new OpenApiString("2.0")
            },
            Default = new OpenApiString("1.0")
        };

        if (context.ApiDescription.HttpMethod == "GET" &&
            route.Equals("api/products", StringComparison.OrdinalIgnoreCase))
        {
            operation.Description = (operation.Description ?? string.Empty) +
                "\n\n**1.0:** массив товаров в прежнем плоском виде. " +
                "**2.0:** объект каталога { total, products: [ { product: { id, name, description, category }, pricing: { value, currency }, availability: { inStock, quantity, onSale } } ] }. " +
                "Для двух версий используется общий пункт Swagger, но разные методы контроллера.";
        }
    }
}
