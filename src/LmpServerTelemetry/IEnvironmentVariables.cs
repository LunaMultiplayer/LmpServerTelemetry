namespace LmpServerTelemetry
{
    /// <summary>
    ///     Reads and writes process environment variables.
    ///     Abstracted so settings-file loading can be tested without changing the real environment.
    /// </summary>
    internal interface IEnvironmentVariables
    {
        string? Get(string name);

        void Set(string name, string value);
    }
}
