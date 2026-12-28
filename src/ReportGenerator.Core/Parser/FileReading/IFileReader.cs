namespace Palmmedia.ReportGenerator.Core.Parser.FileReading
{
    /// <summary>
    /// Interface for file access. Reads the source files shown in the reports.
    /// </summary>
    public interface IFileReader
    {
        /// <summary>
        /// Loads the file with the given path.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="error">Error message if file reading failed, otherwise <see langword="null"/>.</param>
        /// <returns><code>null</code> if an error occurs, otherwise the lines of the file.</returns>
        string[] LoadFile(string path, out string error);

        /// <summary>
        /// Loads the file with the given path.
        /// </summary>
        /// <param name="path">The path.</param>
        /// <param name="mappedPath">The mapped path.</param>
        /// <param name="error">Error message if file reading failed, otherwise <see langword="null"/>.</param>
        /// <returns><code>null</code> if an error occurs, otherwise the lines of the file.</returns>
        string[] LoadFile(string path, out string mappedPath, out string error);
    }
}