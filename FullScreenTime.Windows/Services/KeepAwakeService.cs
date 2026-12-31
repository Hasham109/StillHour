using FullScreenTime.Windows.Native;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Manages Windows display/system idle sleep suppression using SetThreadExecutionState.
/// Never alters Windows power plans and always restores normal behavior when disabled or disposed.
/// </summary>
public sealed class KeepAwakeService : IDisposable
{
    private bool _isEnabled;
    private bool _disposed;

    public bool IsEnabled => _isEnabled;

    public bool SetEnabled(bool enabled)
    {
        if (_disposed && enabled)
        {
            return false;
        }

        if (_isEnabled == enabled)
        {
            return true;
        }

        try
        {
            var flags = enabled
                ? NativePowerMethods.ExecutionState.Continuous
                  | NativePowerMethods.ExecutionState.DisplayRequired
                  | NativePowerMethods.ExecutionState.SystemRequired
                : NativePowerMethods.ExecutionState.Continuous;

            var result = NativePowerMethods.SetThreadExecutionState(flags);
            if (result != 0)
            {
                _isEnabled = enabled;
                return true;
            }

            if (!enabled)
            {
                _isEnabled = false;
            }

            return false;
        }
        catch
        {
            if (!enabled)
            {
                _isEnabled = false;
            }

            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SetEnabled(false);
    }
}
