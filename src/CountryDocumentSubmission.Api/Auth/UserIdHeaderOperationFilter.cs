using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CountryDocumentSubmission.Api.Auth;

public sealed class UserIdHeaderOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = HeaderAuthenticationDefaults.HeaderName,
            In = ParameterLocation.Header,
            Required = false,
            Description = "Seeded username or GUID, for example editor.alderwyn",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String
            }
        });
    }
}
