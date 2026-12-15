using AssetControl.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AssetControl.API.Middlewares;

public sealed class ExceptionHandler(
    ILogger<ExceptionHandler> logger,
    IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken ct)
    {
        var (status, title) = error switch
        {
            NotFoundException => (404, error.Message),
            ForbiddenException => (403, error.Message),
            UnauthorizedAccessException => (401, error.Message),
            ConflictException => (409, error.Message),
            BusinessException => (400, error.Message),
            DbUpdateConcurrencyException => (409, "Registro alterado por outra operação. Atualize e tente novamente."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                (409, "Já existe um registro com esses dados ou uma operação ativa para este equipamento."),
            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                (409, "Operação viola um relacionamento ou uma regra de integridade."),
            _ when IsDeadlock(error) => (409, "Operações simultâneas. Atualize e tente novamente."),
            _ => (500, "Não foi possível concluir a operação.")
        };

        if (status == 500)
            logger.LogError(error, "Request failed: {TraceId}", context.TraceIdentifier);

        context.Response.StatusCode = status;

        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Instance = context.Request.Path,
                Extensions = { ["traceId"] = context.TraceIdentifier }
            }
        });

        return true;
    }

    private static bool IsDeadlock(Exception error)
    {
        for (Exception? cause = error; cause != null; cause = cause.InnerException)
        {
            if (cause is SqlException { Number: 1205 })
                return true;
        }

        return false;
    }
}
