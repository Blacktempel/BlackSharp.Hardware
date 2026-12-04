// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;

namespace BlackSharp.Hardware.Abstractions.Logging
{
    /// <summary>
    /// Provides an independent logger for a hardware assembly identified by one of its component types.
    /// No driver or monitoring service is required.
    /// </summary>
    /// <typeparam name="TComponent">A component from the assembly that owns the log.
    /// This parameter is used to identify the assembly (name) for logging purposes.</typeparam>
    public static class HardwareAssemblyLog<TComponent>
    {
        #region Properties

        /// <summary>
        /// Gets the logger owned by this component's assembly.
        /// </summary>
        public static Logger Logger => HardwareAssemblyLogging.GetLogger(typeof(TComponent).Assembly.GetName().Name);

        /// <summary>
        /// Gets or sets the minimum severity for this assembly, including after provider creation.
        /// </summary>
        public static LogLevel LogLevel
        {
            get => Logger.LogLevel;
            set => Logger.LogLevel = value;
        }

        #endregion

        #region Public

        /// <summary>
        /// Uses a custom destination for this assembly's diagnostic file.
        /// </summary>
        /// <param name="filePath">The destination file path.</param>
        public static void ConfigureFilePath(string filePath)
        {
            HardwareAssemblyLogging.ConfigureFilePath(typeof(TComponent).Assembly.GetName().Name, filePath);
        }

        /// <summary>
        /// Records a trace diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Trace(string message) => Log(LogLevel.Trace, message);

        /// <summary>
        /// Records a debug diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Debug(string message) => Log(LogLevel.Debug, message);

        /// <summary>
        /// Records an informational diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Info(string message) => Log(LogLevel.Info, message);

        /// <summary>
        /// Records a warning diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Warn(string message) => Log(LogLevel.Warn, message);

        /// <summary>
        /// Records an error diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Error(string message) => Log(LogLevel.Error, message);

        /// <summary>
        /// Records an error diagnostic and its exception.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        /// <param name="exception">The related exception.</param>
        public static void Error(string message, Exception exception) => Log(LogLevel.Error, message, exception);

        /// <summary>
        /// Records a fatal diagnostic.
        /// </summary>
        /// <param name="message">The diagnostic message.</param>
        public static void Fatal(string message) => Log(LogLevel.Fatal, message);

        /// <summary>
        /// Records a diagnostic at the specified severity.
        /// </summary>
        /// <param name="level">The diagnostic severity.</param>
        /// <param name="message">The diagnostic message.</param>
        public static void Log(LogLevel level, string message) => Log(level, message, null);

        /// <summary>
        /// Records a diagnostic and its exception at the specified severity.
        /// </summary>
        /// <param name="level">The diagnostic severity.</param>
        /// <param name="message">The diagnostic message.</param>
        /// <param name="exception">The related exception, if any.</param>
        public static void Log(LogLevel level, string message, Exception exception)
        {
            Logger?.Log(level, string.Empty, message, exception);
        }

        #endregion

    }
}
