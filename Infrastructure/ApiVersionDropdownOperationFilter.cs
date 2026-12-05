using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace WebApi.Infrastructure;

public class ApiVersionDropdownOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var parameter = operation.Parameters?
            .FirstOrDefault(p => p.Name == ApiVersions.QueryParameter && p.In == ParameterLocation.Query);
        if (parameter is null)
            return;

        var descriptions = context.ApiDescription.Properties
            .TryGetValue(ApiVersionConflictResolver.MergedDescriptionsKey, out var merged)
            && merged is IReadOnlyList<ApiDescription> list
                ? list
                : [context.ApiDescription];

        var versions = descriptions
            .Select(d => d.GetApiVersion())
            .OfType<ApiVersion>()
            .Distinct()
            .Order()
            .ToList();

        parameter.Required = true;
        parameter.Description = "Версия API. Доступно для этой операции: " + string.Join(", ", versions);
        parameter.Schema = new OpenApiSchema
        {
            Type = "string",
            Enum = versions.Select(v => (IOpenApiAny)new OpenApiString(v.ToString())).ToList<IOpenApiAny>()
        };

        if (descriptions.Count > 1)
            DescribeResponsesPerVersion(operation, context, descriptions);
    }

    private static void DescribeResponsesPerVersion(
        OpenApiOperation operation, OperationFilterContext context, IReadOnlyList<ApiDescription> descriptions)
    {
        var perVersion = descriptions
            .Select(d => (
                Version: d.GetApiVersion(),
                Type: d.SupportedResponseTypes.FirstOrDefault(r => r.StatusCode == StatusCodes.Status200OK)?.Type))
            .Where(x => x.Type is not null && x.Type != typeof(void))
            .ToList();

        if (perVersion.Select(x => x.Type).Distinct().Count() < 2
            || !operation.Responses.TryGetValue("200", out var ok))
            return;

        var schemas = perVersion
            .Select(x => context.SchemaGenerator.GenerateSchema(x.Type!, context.SchemaRepository))
            .ToList();

        foreach (var content in ok.Content.Values)
            content.Schema = new OpenApiSchema { OneOf = schemas };

        ok.Description = "OK. " + string.Join("; ",
            perVersion.Select(x => $"api-version={x.Version} → {FriendlyName(x.Type!)}"));
    }

    private static string FriendlyName(Type type) =>
        type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(FriendlyName))}>"
            : type.Name;
}
