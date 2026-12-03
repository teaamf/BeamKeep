using System.Security.Cryptography;
using System.Text;

namespace BeamKeep.Windows;

// Serializes one path across native-host and settings processes in this Windows
// session. Names are persisted behavior: older and newer builds must share them.
internal sealed class NamedLock : IDisposable
{
    private readonly Mutex mutex;
    private NamedLock(Mutex mutex) => this.mutex = mutex;

    public static NamedLock Acquire(string scope, string path, string busyCode, TimeSpan? timeout = null)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant())));
        var mutex = new Mutex(false, @"Local\BeamKeep." + scope + "." + key);
        bool acquired;
        try
        {
            // An abandoned owner crashed mid-operation; its readers fail closed on torn state.
            try { acquired = mutex.WaitOne(timeout ?? TimeSpan.FromSeconds(5)); }
            catch (AbandonedMutexException) { acquired = true; }
        }
        catch { mutex.Dispose(); throw; }
        if (!acquired) { mutex.Dispose(); throw new BeamKeepException(busyCode); }
        return new(mutex);
    }

    public void Dispose()
    {
        try { mutex.ReleaseMutex(); }
        finally { mutex.Dispose(); }
    }
}
