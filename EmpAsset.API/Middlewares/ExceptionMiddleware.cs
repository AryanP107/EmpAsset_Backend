using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmpAsset.API.Middlewares
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.Message);
                context.Response.ContentType = "application/json";
                
                var statusCode = (int)HttpStatusCode.InternalServerError;
                var message = "An internal server error occurred.";

                // Handle specifically for DB exceptions to give meaningful messages
                if (ex is DbUpdateException dbEx)
                {
                    statusCode = (int)HttpStatusCode.BadRequest;
                    message = HandleDbUpdateException(dbEx);
                }
                else if (ex is UnauthorizedAccessException)
                {
                    statusCode = (int)HttpStatusCode.Unauthorized;
                    message = "You are not authorized to perform this action.";
                }
                else if (ex is KeyNotFoundException)
                {
                    statusCode = (int)HttpStatusCode.NotFound;
                    message = "The requested resource was not found.";
                }

                context.Response.StatusCode = statusCode;

                var response = _env.IsDevelopment()
                    ? new ApiException(statusCode, message, ex.StackTrace?.ToString())
                    : new ApiException(statusCode, message);

                var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                var json = JsonSerializer.Serialize(response, options);

                await context.Response.WriteAsync(json);
            }
        }

        private string HandleDbUpdateException(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sqlEx)
            {
                // SQL Server Error Codes
                switch (sqlEx.Number)
                {
                    case 2627: // Unique constraint violation
                    case 2601: // Duplicated key row error
                        return "A record with the same unique identifier (or ID) already exists in the database.";
                    case 547: // Foreign key violation
                        return "This operation cannot be completed because it is related to other data in the system.";
                    default:
                        return "A database error occurred while saving changes.";
                }
            }
            return "Unable to save changes to the database. Please check your data and try again.";
        }
    }

    public class ApiException
    {
        public ApiException(int statusCode, string message, string? details = null)
        {
            StatusCode = statusCode;
            Message = message;
            Details = details;
        }

        public int StatusCode { get; set; }
        public string Message { get; set; }
        public string? Details { get; set; }
    }
}
