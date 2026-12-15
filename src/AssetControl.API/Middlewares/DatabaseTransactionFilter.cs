using System.Data;
using AssetControl.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.API.Middlewares;

// Extends read locks to the commit, so a directory cannot be deactivated between validation and assignment.
// Identity manages its own transactions and is intentionally outside this filter's route set.
public sealed class DatabaseTransactionFilter(AppDbContext db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext action, ActionExecutionDelegate next)
    {
        var context = action.HttpContext;
        var path = context.Request.Path;
        var mutation = HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method);
        var resource = new[]
        {
            "/api/assets",
            "/api/employees",
            "/api/departments",
            "/api/categories",
            "/api/maintenances"
        }
            .Any(prefix => path.StartsWithSegments(prefix));

        if (!mutation || !resource)
        {
            await next();

            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            context.RequestAborted);
        var result = await next();

        if (result.Exception == null)
            await transaction.CommitAsync(context.RequestAborted);
    }
}
