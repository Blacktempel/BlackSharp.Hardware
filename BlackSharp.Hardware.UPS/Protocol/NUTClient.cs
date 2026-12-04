// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.UPS.Provider;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;

namespace BlackSharp.Hardware.UPS.Protocol
{
    /// <summary>
    /// Reads line-oriented NUT lists with per-query timeouts and response-size limits.
    /// </summary>
    internal sealed class NUTClient
    {
        #region Constructor

        /// <summary>
        /// Initializes a client for one configured NUT server.
        /// </summary>
        /// <param name="options">The connection options.</param>
        /// <param name="connectionFactory">The connection factory, or <see langword="null"/> to use TCP.</param>
        internal NUTClient(UPSHardwareProviderOptions options, INUTConnectionFactory connectionFactory = null)
        {
            _options           = options ?? throw new ArgumentNullException(nameof(options));
            _connectionFactory = connectionFactory;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Limits responses from a faulty or hostile server.
        /// </summary>
        private const int MaximumLineBytes = 4096;

        /// <summary>
        /// Limits the number of entries accepted in one response.
        /// </summary>
        private const int MaximumListEntries = 256;

        /// <summary>
        /// Stores the connection settings.
        /// </summary>
        private readonly UPSHardwareProviderOptions _options;

        /// <summary>
        /// Opens the query stream when an alternate connection factory is supplied.
        /// </summary>
        private readonly INUTConnectionFactory _connectionFactory;

        #endregion

        #region Internal

        /// <summary>
        /// Queries the UPS names and descriptions exposed by the server.
        /// </summary>
        /// <param name="ups">The available UPS names when the response is complete.</param>
        /// <param name="deadline">The shared elapsed-time budget, or null to start a new one.</param>
        /// <returns>Whether the server returned a complete list.</returns>
        internal bool TryListUPS(out IReadOnlyDictionary<string, string> ups, Stopwatch deadline = null)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var entries = ReadList("LIST UPS", "UPS", deadline);

            if (entries == null)
            {
                ups = result;
                return false;
            }

            // Parse each device entry and keep one result per case-insensitive hardware identity.
            foreach (var line in entries)
            {
                if (!TryParseEntry(line, "UPS", out var name, out var description))
                {
                    ups = new Dictionary<string, string>(StringComparer.Ordinal);
                    return false;
                }

                result[name] = description;
            }

            ups = result;
            return true;
        }

        /// <summary>
        /// Queries current read-only variables of one UPS.
        /// </summary>
        /// <param name="upsName">The server-defined UPS name.</param>
        /// <param name="deadline">The shared elapsed-time budget, or null to start a new one.</param>
        /// <returns>The available variable values.</returns>
        internal IReadOnlyDictionary<string, string> ListVariables(string upsName, Stopwatch deadline = null)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (!IsSafeToken(upsName))
            {
                return result;
            }

            // Decode the variables returned for this device.
            foreach (var line in ReadList("LIST VAR " + upsName, "VAR " + upsName, deadline) ?? Array.Empty<string>())
            {
                if (!TryParseEntry(line, "VAR " + upsName, out var name, out var value))
                {
                    continue;
                }

                result[name] = value;
            }

            return result;
        }

        /// <summary>
        /// Reads one protocol line within the shared query timeout and response-size limit.
        /// </summary>
        /// <param name="stream">The timeout-capable stream containing the NUT response.</param>
        /// <param name="getElapsedMilliseconds">Returns the elapsed milliseconds for the entire query.</param>
        /// <returns>The decoded line, or <see langword="null"/> when no valid line is available.</returns>
        /// <exception cref="IOException">The query timed out or the stream could not be read.</exception>
        internal string ReadLine(Stream stream, Func<long> getElapsedMilliseconds)
        {
            var bytes = new byte[MaximumLineBytes];

            // Read each byte within the remaining query budget until the line ends or exceeds its size limit.
            for (int index = 0; index < bytes.Length; ++index)
            {
                stream.ReadTimeout = GetRemainingMilliseconds(getElapsedMilliseconds());

                var value = stream.ReadByte();
                GetRemainingMilliseconds(getElapsedMilliseconds());

                if (value < 0)
                {
                    return null;
                }

                if (value == '\n')
                {
                    var length = index > 0 && bytes[index - 1] == '\r' ? index - 1 : index;

                    return Encoding.UTF8.GetString(bytes, 0, length);
                }

                bytes[index] = (byte)value;
            }

            return null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Accepts only one protocol token, preventing a discovered name from adding commands.
        /// </summary>
        /// <param name="token">The token to check.</param>
        /// <returns>Whether the token can be included in a query.</returns>
        private static bool IsSafeToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length > 128)
            {
                return false;
            }

            foreach (var character in token)
            {
                if (!(character >= 'a' && character <= 'z')
                 && !(character >= 'A' && character <= 'Z')
                 && !(character >= '0' && character <= '9')
                 && character != '_' && character != '-' && character != '.')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Reads one framed list response and rejects incomplete responses.
        /// </summary>
        /// <param name="command">The read-only LIST command.</param>
        /// <param name="entryPrefix">The expected entry prefix.</param>
        /// <param name="deadline">The shared elapsed-time budget, or null to start a new one.</param>
        /// <returns>Validated response entries, or <see langword="null"/> when the query fails.</returns>
        private IReadOnlyList<string> ReadList(string command, string entryPrefix, Stopwatch deadline)
        {
            var entries = new List<string>();

            deadline ??= Stopwatch.StartNew();

            Func<long> getElapsedMilliseconds = () => deadline.ElapsedMilliseconds;

            try
            {
                GetRemainingMilliseconds(deadline.ElapsedMilliseconds);

                using var client = _connectionFactory == null ? new TcpClient() : null;

                using var stream = client != null
                    ? OpenTcpStream(client, deadline)
                    : _connectionFactory.Open(_options.Host, _options.Port, GetRemainingMilliseconds(deadline.ElapsedMilliseconds));

                if (stream == null)
                {
                    return null;
                }

                stream.WriteTimeout = GetRemainingMilliseconds(deadline.ElapsedMilliseconds);

                var request = Encoding.ASCII.GetBytes(command + "\n");
                stream.Write(request, 0, request.Length);

                if (ReadLine(stream, getElapsedMilliseconds) != "BEGIN " + command)
                {
                    return null;
                }

                // Read entries for at most MaximumListEntries iterations, returning when the end marker arrives.
                for (int index = 0; index < MaximumListEntries; ++index)
                {
                    var line = ReadLine(stream, getElapsedMilliseconds);

                    if (line == "END " + command)
                    {
                        return entries;
                    }

                    if (line == null || !line.StartsWith(entryPrefix + " ", StringComparison.Ordinal))
                    {
                        return null;
                    }

                    entries.Add(line);
                }
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }

            return null;
        }

        /// <summary>
        /// Connects the supplied TCP client within the remaining query budget.
        /// </summary>
        /// <param name="client">The TCP client to connect.</param>
        /// <param name="deadline">The stopwatch tracking the elapsed time of the query.</param>
        /// <returns>The connected stream, or <see langword="null"/> if connection establishment times out.</returns>
        private NetworkStream OpenTcpStream(TcpClient client, Stopwatch deadline)
        {
            var connection = client.BeginConnect(_options.Host, _options.Port, null, null);

            using (var handle = connection.AsyncWaitHandle)
            {
                if (!handle.WaitOne(GetRemainingMilliseconds(deadline.ElapsedMilliseconds)))
                {
                    return null;
                }

                client.EndConnect(connection);
            }

            return client.GetStream();
        }

        /// <summary>
        /// Enforces one deadline across connection, request and all response lines.
        /// </summary>
        /// <param name="elapsedMilliseconds">The elapsed milliseconds of the entire query.</param>
        /// <returns>The remaining positive socket timeout.</returns>
        /// <exception cref="IOException">The configured timeout has elapsed.</exception>
        private int GetRemainingMilliseconds(long elapsedMilliseconds)
        {
            var remaining = _options.TimeoutMilliseconds - elapsedMilliseconds;

            if (remaining <= 0)
            {
                throw new IOException("The NUT query exceeded its total timeout.");
            }

            return (int)remaining;
        }

        /// <summary>
        /// Parses a NUT item with an optional quoted, escaped value.
        /// </summary>
        /// <param name="line">The response line.</param>
        /// <param name="prefix">The response keyword and optional UPS name.</param>
        /// <param name="name">The parsed item name.</param>
        /// <param name="value">The parsed item value.</param>
        /// <returns>Whether the item is valid.</returns>
        private static bool TryParseEntry(string line, string prefix, out string name, out string value)
        {
            name  = string.Empty;
            value = string.Empty;

            if (!line.StartsWith(prefix + " ", StringComparison.Ordinal))
            {
                return false;
            }

            var content   = line.Substring(prefix.Length + 1);
            var separator = content.IndexOf(' ');

            if (separator <= 0)
            {
                return false;
            }

            name = content.Substring(0, separator);

            if (!IsSafeToken(name))
            {
                return false;
            }

            content = content.Substring(separator + 1);

            if (content.Length < 2 || content[0] != '"' || content[content.Length - 1] != '"')
            {
                return false;
            }

            var decoded = new StringBuilder(content.Length - 2);

            // Decode the quoted string, allowing escaped characters.
            for (int index = 1; index < content.Length - 1; ++index)
            {
                if (content[index] == '\\' && index + 1 < content.Length - 1)
                {
                    ++index;
                }

                decoded.Append(content[index]);
            }

            value = decoded.ToString();
            return true;
        }

        #endregion
    }
}
