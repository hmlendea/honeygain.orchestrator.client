using System;
using System.IO;

using IOPath = System.IO.Path;

namespace HoneyGain.Orchestrator.Client.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Creates an isolated temporary directory that is removed when the test ends.
    /// </summary>
    public sealed class TemporaryDirectory : IDisposable
    {
        private bool isDisposed;

        /// <summary>
        /// Initialises a new instance of the <see cref="TemporaryDirectory"/> class.
        /// </summary>
        public TemporaryDirectory()
        {
            Path = IOPath.Combine(IOPath.GetTempPath(), IOPath.GetRandomFileName());

            Directory.CreateDirectory(Path);
        }

        /// <summary>
        /// Gets the absolute path of the temporary directory.
        /// </summary>
        public string Path { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;

            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}