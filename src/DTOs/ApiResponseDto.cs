namespace Contact.DTOs;

public class ApiResponse<T>
{
    public T Data { get; set; }
    public string Message { get; set; }

    public ApiResponse(T data, string message = "Success")
    {
        Data = data;
        Message = message;
    }
}

public class ApiResponse
{
    public object? Data { get; set; }
    public string Message { get; set; }

    public ApiResponse(object? data = null, string message = "Success")
    {
        Data = data;
        Message = message;
    }

    public static ApiResponse<T> Success<T>(T data, string message = "Success")
    {
        return new ApiResponse<T>(data, message);
    }

    public static ApiResponse Success(string message = "Success")
    {
        return new ApiResponse(null, message);
    }

    public static ApiResponse<T> Created<T>(T data, string message = "Created successfully")
    {
        return new ApiResponse<T>(data, message);
    }

    public static ApiResponse Updated(string message = "Updated successfully")
    {
        return new ApiResponse(null, message);
    }

    public static ApiResponse Deleted(string message = "Deleted successfully")
    {
        return new ApiResponse(null, message);
    }

    public static ApiResponse Error(string message)
    {
        return new ApiResponse(null, message);
    }

    public static ApiResponse<T> Error<T>(string message)
    {
        return new ApiResponse<T>(default(T)!, message);
    }
}