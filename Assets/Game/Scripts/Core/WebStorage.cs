using System.Runtime.InteropServices;

namespace Gloomdelve
{
    /// <summary>
    /// The web build keeps its files in the browser's own storage (IndexedDB). A file written there is kept for
    /// good only once the storage is told so: Flush() after every save. Elsewhere it does nothing.
    /// </summary>
    public static class WebStorage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BrindlemoorSyncFS();
        public static void Flush() { try { BrindlemoorSyncFS(); } catch { } }
#else
        public static void Flush() { }
#endif
    }
}
