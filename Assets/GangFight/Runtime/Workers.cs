using System;
using System.Threading.Tasks;

namespace GangFight
{
    // Loops that spread over the processor's cores. The browser build has no worker threads, so there they are plain loops
    // on the main thread; everywhere else they are Parallel.For, exactly as before.
    internal static class Workers
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool Available = false;

        public static void For(int from, int to, Action<int> body)
        {
            for (int i = from; i < to; i++)
                body(i);
        }

        public static void For(int from, int to, ParallelOptions options, Action<int> body) => For(from, to, body);
#else
        public const bool Available = true;

        public static void For(int from, int to, Action<int> body) => Parallel.For(from, to, body);

        public static void For(int from, int to, ParallelOptions options, Action<int> body) => Parallel.For(from, to, options, body);
#endif
    }
}
