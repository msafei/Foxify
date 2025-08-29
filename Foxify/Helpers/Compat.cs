using System.Threading;

namespace Foxify.Helpers
{
    internal static class Compat
    {
        internal static int CurrentManagedThreadId()
            => Thread.CurrentThread.ManagedThreadId; // .NET 4.0 safe
    }
}
