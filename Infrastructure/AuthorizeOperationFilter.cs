using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace WebApi.Infrastructure;

public class AuthorizeOperationFilter : IOperationFilter
{
    public const string SchemeName = "Bearer";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any() || !metadata.OfType<IAuthorizeData>().Any())
            return;

        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Токен отсутствует или недействителен" });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Недостаточно прав" });

        var scheme = new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = SchemeName }
        };
        operation.Security.Add(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
    }
}
