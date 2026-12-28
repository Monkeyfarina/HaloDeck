// Per-process control channel. Diagnostic logs are never a source of UI state.
internal sealed class PanelLink : IDisposable
{
    readonly AutoResetEvent reconnect = new(false);
    int edit;
    sealed record Heartbeat(string Message, long Tick);
    Heartbeat? heartbeat;

    internal string Status
    {
        get
        {
            var current = Volatile.Read(ref heartbeat);
            return current != null && Environment.TickCount64 - current.Tick < 15000
                ? current.Message : "";
        }
    }

    internal void Online(string message) =>
        Volatile.Write(ref heartbeat, new Heartbeat(message, Environment.TickCount64));
    internal void Offline() => Volatile.Write(ref heartbeat, null);
    internal void Edit() => Interlocked.Exchange(ref edit, 1);
    internal bool TakeEdit() => Interlocked.Exchange(ref edit, 0) != 0;
    internal void Reconnect() => reconnect.Set();
    internal bool TakeReconnect() => reconnect.WaitOne(0);
    internal bool WaitForRetry(CancellationToken stop, int delay) =>
        WaitHandle.WaitAny([stop.WaitHandle, reconnect], delay) != 0;
    public void Dispose() => reconnect.Dispose();
}
