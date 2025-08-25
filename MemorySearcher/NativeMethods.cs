using System.Runtime.InteropServices;

namespace MemorySearcher;

public static class NativeMethods
{
    [DllImport("libc.so.6", SetLastError = true)]
    public static extern int kill(int pid, int sig);
}