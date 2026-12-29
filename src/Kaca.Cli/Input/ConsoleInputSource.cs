namespace Kaca.Cli.Input;

/// <summary>Vir tipkovniškega vnosa, ki ga igralna zanka bere neblokirajoče.</summary>
public interface IInputSource
{
    /// <summary>Prekine se ob Ctrl+C (če vir to podpira) ali zunanji prekinitvi.</summary>
    CancellationToken CancellationToken { get; }

    void Begin();

    void End();

    bool TryRead(out ConsoleKeyInfo key);
}

/// <summary>
/// Terminalni vir vnosa. Vsa platformna odstopanja (surovi način, skrit kursor,
/// odsotnost terminala) so ujeta v tem razredu.
/// </summary>
public sealed class ConsoleInputSource : IInputSource, IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();
    private int _beginDepth;
    private bool _hooked;
    private bool _cursorHidden;

    public ConsoleInputSource()
    {
    }

    public CancellationToken CancellationToken => _cancellation.Token;

    public void Begin()
    {
        _beginDepth++;
        if (_beginDepth > 1)
        {
            return;
        }

        try
        {
            Console.CancelKeyPress += OnCancelKeyPress;
            _hooked = true;
        }
        catch (Exception exception) when (exception is IOException or PlatformNotSupportedException or InvalidOperationException)
        {
            _hooked = false;
        }

        if (OperatingSystem.IsWindows())
        {
            try
            {
                Console.CursorVisible = false;
                _cursorHidden = true;
            }
            catch (Exception exception) when (exception is IOException or PlatformNotSupportedException or InvalidOperationException)
            {
                _cursorHidden = false;
            }
        }
    }

    public void End()
    {
        if (_beginDepth == 0)
        {
            return;
        }

        _beginDepth--;
        if (_beginDepth > 0)
        {
            return;
        }

        if (_hooked)
        {
            try
            {
                Console.CancelKeyPress -= OnCancelKeyPress;
            }
            catch (Exception exception) when (exception is IOException or PlatformNotSupportedException or InvalidOperationException)
            {
            }

            _hooked = false;
        }

        if (_cursorHidden)
        {
            try
            {
                Console.CursorVisible = true;
            }
            catch (Exception exception) when (exception is IOException or PlatformNotSupportedException or InvalidOperationException)
            {
            }

            _cursorHidden = false;
        }
    }

    public bool TryRead(out ConsoleKeyInfo key)
    {
        key = default;
        try
        {
            if (Console.IsInputRedirected || !Console.KeyAvailable)
            {
                return false;
            }

            key = Console.ReadKey(intercept: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    private void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
    {
        e.Cancel = true;
        try
        {
            _cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        End();
        _cancellation.Dispose();
    }
}
