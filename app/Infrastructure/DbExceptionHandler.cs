using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace LibraryApi.Infrastructure;

public class DbExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var pg = exception as PostgresException ?? exception.InnerException as PostgresException;
        if (pg is null)
            return false;

        var (status, title) = pg.SqlState switch
        {
            PostgresErrorCodes.RaiseException        => (400, "Порушено бізнес-правило"),
            PostgresErrorCodes.CheckViolation        => (400, "Порушено обмеження цілісності"),
            PostgresErrorCodes.UniqueViolation       => (409, "Запис з таким значенням уже існує"),
            PostgresErrorCodes.ForeignKeyViolation   => (409, "Порушено зв'язок між таблицями"),
            PostgresErrorCodes.InsufficientPrivilege => (403, "Недостатньо прав"),
            _                                        => (500, "Помилка бази даних")
        };

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = pg.MessageText,
                Extensions = { ["constraint"] = pg.ConstraintName }
            }
        });
    }
}
