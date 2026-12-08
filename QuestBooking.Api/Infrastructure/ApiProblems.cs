using Microsoft.AspNetCore.Mvc;
using QuestBooking.Context.Contracts;
using QuestBooking.Services.Contracts.Exceptions;

namespace QuestBooking.Api.Infrastructure;

internal static class ApiProblems
{
    public static ProblemDetails Create(HttpContext context, string code, int? status = null)
    {
        var problem = new ProblemDetails
        {
            Status = status ?? Status(code),
            Type = $"urn:questbooking:problem:{code}",
            Title = Title(code)
        };
        problem.Extensions["code"] = code;
        problem.Extensions["operationId"] = context.TraceIdentifier;
        context.Items[typeof(ApiProblems)] = code;
        return problem;
    }

    public static async Task WriteAsync(HttpContext context, string code, int? status = null)
    {
        var problem = Create(context, code, status);
        context.Response.StatusCode = problem.Status!.Value;
        if (problem.Status == 401 && code == "unauthenticated")
            context.Response.Headers.WWWAuthenticate = "Bearer";

        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }

    public static ObjectResult InvalidModel(ActionContext action)
    {
        var problem = Create(action.HttpContext, "invalid_request");
        return new ObjectResult(problem) { StatusCode = 400, ContentTypes = { "application/problem+json" } };
    }

    public static string ExceptionCode(Exception exception) => exception switch
    {
        ScenarioException scenario => scenario.Code,
        StorageConflictException { Kind: StorageConflict.Serialization } => "transaction_retry_exhausted",
        StorageConflictException { Kind: StorageConflict.Unavailable } => "database_unavailable",
        Npgsql.NpgsqlException { IsTransient: true } => "database_unavailable",
        InvalidOperationException { InnerException: Npgsql.NpgsqlException { IsTransient: true } } =>
            "database_unavailable",
        TimeoutException => "database_unavailable",
        BadHttpRequestException request => StatusCode(request.StatusCode),
        _ => "internal_error"
    };

    public static string StatusCode(int status) => status switch
    {
        400 => "invalid_request", 401 => "unauthenticated", 403 => "forbidden", 404 => "not_found",
        413 => "request_too_large", 415 => "unsupported_media_type", 429 => "rate_limit_exceeded",
        _ => "internal_error"
    };

    private static int Status(string code) => code switch
    {
        "invalid_request" or "invalid_cursor" or "invalid_player_count" => 400,
        "invalid_credentials" or "unauthenticated" => 401,
        "forbidden" => 403,
        "not_found" => 404,
        "login_conflict" or "email_conflict" or "name_conflict" or "session_start_conflict"
            or "session_not_available" or "session_already_booked" or "booking_id_conflict"
            or "booking_status_conflict" or "resource_in_use" or "admin_exists" => 409,
        "etag_mismatch" => 412,
        "request_too_large" => 413,
        "unsupported_media_type" => 415,
        "if_match_required" => 428,
        "rate_limit_exceeded" => 429,
        "database_unavailable" or "transaction_retry_exhausted" => 503,
        _ => 500
    };

    private static string Title(string code) => code switch
    {
        "invalid_request" => "Некорректный запрос",
        "invalid_cursor" => "Некорректный курсор",
        "invalid_player_count" => "Количество игроков вне допустимого диапазона",
        "invalid_credentials" => "Неверные учётные данные",
        "unauthenticated" => "Требуется аутентификация",
        "forbidden" => "Доступ запрещён",
        "not_found" => "Ресурс не найден",
        "session_already_booked" => "Сеанс уже забронирован",
        "session_not_available" => "Сеанс недоступен",
        "session_start_conflict" => "Сеанс с таким временем начала уже существует",
        "booking_id_conflict" => "Идентификатор бронирования занят",
        "booking_status_conflict" => "Переход статуса бронирования недоступен",
        "name_conflict" or "login_conflict" or "email_conflict" => "Значение уже используется",
        "resource_in_use" => "Ресурс используется",
        "etag_mismatch" => "Ресурс изменён",
        "if_match_required" => "Требуется заголовок If-Match",
        "request_too_large" => "Тело запроса слишком большое",
        "unsupported_media_type" => "Неподдерживаемый тип содержимого",
        "rate_limit_exceeded" => "Слишком много запросов",
        "database_unavailable" or "transaction_retry_exhausted" => "Сервис временно недоступен",
        _ => "Внутренняя ошибка"
    };
}
