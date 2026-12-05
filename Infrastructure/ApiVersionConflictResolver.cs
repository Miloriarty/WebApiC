using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using WebApi.Controllers;

namespace WebApi.Infrastructure;

public static class ApiVersionConflictResolver
{
    public static readonly object MergedDescriptionsKey = new();

    private static readonly HashSet<(Type Controller, string Action)> KnownVersionedActions =
    [
        (typeof(ProductController), nameof(ProductController.GetAll)),
        (typeof(ProductController), nameof(ProductController.GetAllV2)),
        (typeof(ProductController), nameof(ProductController.GetById)),
        (typeof(ProductController), nameof(ProductController.GetByIdV2)),
    ];

    public static ApiDescription Resolve(IEnumerable<ApiDescription> apiDescriptions)
    {
        var descriptions = apiDescriptions
            .OrderBy(d => d.GetApiVersion())
            .ToList();

        if (!IsVersioningConflict(descriptions))
        {
            var actions = string.Join(", ", descriptions.Select(d => d.ActionDescriptor.DisplayName).Distinct());
            var first = descriptions[0];
            throw new InvalidOperationException(
                $"Конфликт маршрутов, не связанный с версионированием API: " +
                $"{first.HttpMethod} /{first.RelativePath} → {actions}");
        }

        var primary = descriptions[0];
        primary.Properties[MergedDescriptionsKey] = descriptions;
        return primary;
    }

    private static bool IsVersioningConflict(List<ApiDescription> descriptions)
    {
        var versions = descriptions.Select(d => d.GetApiVersion()).ToList();
        if (versions.Any(v => v is null) || versions.Distinct().Count() != versions.Count)
            return false;

        if (descriptions.Select(d => d.ActionDescriptor.Id).Distinct().Count() == 1)
            return true;

        return descriptions.All(d =>
            d.ActionDescriptor is ControllerActionDescriptor action &&
            KnownVersionedActions.Contains((action.ControllerTypeInfo.AsType(), action.ActionName)));
    }
}
