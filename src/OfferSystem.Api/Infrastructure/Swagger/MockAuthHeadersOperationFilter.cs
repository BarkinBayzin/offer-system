using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OfferSystem.Api.Infrastructure.Swagger;

public class MockAuthHeadersOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= new List<OpenApiParameter>();

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-User",
            In = ParameterLocation.Header,
            Required = false,
            Description = "Mock user identifier",
            Schema = new OpenApiSchema { Type = "string", Default = new Microsoft.OpenApi.Any.OpenApiString("anonymous") }
        });

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Role",
            In = ParameterLocation.Header,
            Required = false,
            Description = "Mock role (Admin, Manager, Director)",
            Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = new List<Microsoft.OpenApi.Any.IOpenApiAny>
                {
                    new Microsoft.OpenApi.Any.OpenApiString("Admin"),
                    new Microsoft.OpenApi.Any.OpenApiString("Manager"),
                    new Microsoft.OpenApi.Any.OpenApiString("Director")
                },
                Default = new Microsoft.OpenApi.Any.OpenApiString("Admin")
            }
        });
    }
}
