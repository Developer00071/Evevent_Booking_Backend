using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace WebApi.Swagger;

/// <summary>
/// Shows the lock icon and documents 401/403 only on endpoints that require authentication
/// (everything except [AllowAnonymous], because the fallback policy requires a signed-in user).
/// </summary>
public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any())
        {
            return;
        }

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });

        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Not signed in or the access token is invalid/expired." });

        var roles = metadata.OfType<IAuthorizeData>().Select(data => data.Roles).Where(value => !string.IsNullOrEmpty(value)).ToList();
        if (roles.Count > 0)
        {
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = $"Requires role: {string.Join(" / ", roles)}." });
            operation.Description = $"{operation.Description}\n\n**Roles:** {string.Join(", ", roles)}".Trim();
        }
        else
        {
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "The resource belongs to another user." });
        }
    }
}
