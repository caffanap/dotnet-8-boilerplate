using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Contact.DTOs;

namespace Contact.Filters;

/// <summary>
/// Global validation filter that automatically checks model state and returns validation errors in custom format
/// </summary>
public class ValidationFilter : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                );

            var validationResult = new
            {
                message = "Validation failed",
                statusCode = 400,
                errors = errors,
                timestamp = DateTime.UtcNow
            };

            context.Result = new BadRequestObjectResult(validationResult);
        }

        base.OnActionExecuting(context);
    }
}

/// <summary>
/// Custom validation response for API consistency
/// </summary>
public class ApiValidationResponse
{
    public string Message { get; set; } = "Validation failed";
    public int StatusCode { get; set; } = 400;
    public Dictionary<string, string[]> Errors { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ApiValidationResponse FromModelState(Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState)
    {
        var errors = modelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => ToCamelCase(kvp.Key),
                kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
            );

        return new ApiValidationResponse
        {
            Errors = errors
        };
    }

    private static string ToCamelCase(string str)
    {
        if (string.IsNullOrEmpty(str) || !char.IsUpper(str[0]))
            return str;

        return char.ToLower(str[0]) + str.Substring(1);
    }
}