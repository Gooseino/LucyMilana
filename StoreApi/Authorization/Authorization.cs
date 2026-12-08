using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using StoreApi.Models;

namespace StoreApi.Authorization;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOnly = "StaffOnly";
    public const string OwnerOrAdmin = "OwnerOrAdmin";
}

/// <summary>Ресурс, у которого есть владелец (пользователь).</summary>
public interface IOwnedResource { int OwnerId { get; } }

public class ResourceOwnerRequirement : IAuthorizationRequirement { }

/// <summary>Доступ разрешён администратору или владельцу ресурса.</summary>
public class ResourceOwnerHandler : AuthorizationHandler<ResourceOwnerRequirement, IOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ResourceOwnerRequirement requirement, IOwnedResource resource)
    {
        if (context.User.IsInRole(AppRoles.Admin))
            context.Succeed(requirement);
        else if (int.TryParse(context.User.FindFirstValue("sub"), out var userId) && userId == resource.OwnerId)
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

/// <summary>Замок в Swagger только у методов с [Authorize] и без [AllowAnonymous].</summary>
public class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var meta = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (!meta.OfType<IAuthorizeData>().Any() || meta.OfType<IAllowAnonymous>().Any()) return;

        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new()
            {
                {
                    new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
                    Array.Empty<string>()
                }
            }
        };
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Не авторизован" });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Доступ запрещён" });
    }
}
