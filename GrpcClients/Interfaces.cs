namespace GrpcClients;

public interface IStreammable
{
    /// <summary>
    /// Start data streaming and possibly logging (if log file name is set)
    /// </summary>
    void Start();
    /// <summary>
    /// Stops data streaming and logging
    /// </summary>
    void Stop();
    /// <summary>
    /// Sets or clear log file name
    /// </summary>
    /// <param name="filename">Log file name. Pass null or empty string to disable logging</param>
    void UpdateLoggingSettings(string? filename);  // 
}

public interface IClearable
{
    /// <summary>
    /// Clears and stop whatever the service is producing (like a sound, an image, etc.)
    /// </summary>
    void Clear();
}

public interface IFileStorage
{
    /// <summary>
    /// Returns a list of files stored in the server's folder
    /// </summary>
    /// <returns>List of files</returns>
    Task<string[]> GetFiles();
    /// <summary>
    /// Copies or uploads a file to the server's folder
    /// </summary>
    /// <param name="filename">The located file to upload/copy</param>
    /// <returns>Operation result</returns>
    Task<Common.UploadResult> UploadFile(string filename);
}
