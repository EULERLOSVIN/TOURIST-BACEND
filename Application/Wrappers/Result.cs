
namespace Application.Wrappers
{
    public class Result<T>
    {
        public bool IsSuccess { get; set; }
        public T Value { get; set; }
        public string ErrorMessage { get; set; }

        public static Result<T> Success(T value) => new Result<T> { IsSuccess = true, Value = value };
        public static Result<T> Failure(string message) => new Result<T> { IsSuccess = false, ErrorMessage = message };
    }
}
