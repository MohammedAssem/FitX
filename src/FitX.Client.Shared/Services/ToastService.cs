namespace FitX.Client.Services;

public enum ToastLevel { Success, Info, Warning, Error }

public class ToastMessage
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Message { get; init; } = string.Empty;
    public ToastLevel Level { get; init; } = ToastLevel.Info;
    public int DurationMs { get; init; } = 4000;
}

public class ToastService
{
    public event Action<ToastMessage>? OnShow;
    public event Action<Guid>? OnDismiss;

    public void Show(string message, ToastLevel level = ToastLevel.Info, int durationMs = 4000)
        => OnShow?.Invoke(new ToastMessage { Message = message, Level = level, DurationMs = durationMs });

    public void Success(string message) => Show(message, ToastLevel.Success);
    public void Info(string message) => Show(message, ToastLevel.Info);
    public void Warning(string message) => Show(message, ToastLevel.Warning);
    public void Error(string message) => Show(message, ToastLevel.Error);

    public void Dismiss(Guid id) => OnDismiss?.Invoke(id);
}
