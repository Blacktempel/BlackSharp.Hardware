// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Specifies configuration used by the command line component.
    /// </summary>
    internal sealed class CommandLineOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the input file.
        /// </summary>
        public string? InputFile { get; private set; }

        /// <summary>
        /// Gets or sets the input directory.
        /// </summary>
        public string? InputDirectory { get; private set; }

        /// <summary>
        /// Gets or sets the output file.
        /// </summary>
        public string? OutputFile { get; private set; }

        /// <summary>
        /// Gets or sets the namespace name.
        /// </summary>
        public string NamespaceName { get; private set; } = "BlackSharp.Hardware.Memory.Generated";

        /// <summary>
        /// Gets or sets the class name.
        /// </summary>
        public string ClassName { get; private set; } = "JEP106ManufacturerMapping";

        /// <summary>
        /// Gets or sets the stamp file.
        /// </summary>
        public string? StampFile { get; private set; }

        /// <summary>
        /// Gets or sets the dump text file.
        /// </summary>
        public string? DumpTextFile { get; private set; }

        /// <summary>
        /// Gets or sets the force.
        /// </summary>
        public bool Force { get; private set; }

        /// <summary>
        /// Gets or sets the help.
        /// </summary>
        public bool Help { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes parse for the command line component.
        /// </summary>
        /// <param name="args">The args used by the operation.</param>
        /// <returns>The value produced by parse.</returns>
        /// <exception cref="ArgumentException">Thrown when the operation cannot be completed.</exception>
        public static CommandLineOptions Parse(string[] args)
        {
            var options = new CommandLineOptions();

            // Parse each command-line option together with any following value it consumes.
            for (int i = 0; i < args.Length; ++i)
            {
                var argument = args[i];

                // Options with values advance the shared index so the consumed token is never parsed as another switch.
                switch (argument)
                {
                    case "-h":
                    case "--help":
                    case "/?":
                    {
                        options.Help = true;
                    } break;
                    case "--input":
                    {
                        options.InputFile = ReadValue(args, ref i, argument);
                    } break;
                    case "--input-directory":
                    {
                        options.InputDirectory = ReadValue(args, ref i, argument);
                    } break;
                    case "--output":
                    {
                        options.OutputFile = ReadValue(args, ref i, argument);
                    } break;
                    case "--namespace":
                    {
                        options.NamespaceName = ReadValue(args, ref i, argument);
                    } break;
                    case "--class":
                    {
                        options.ClassName = ReadValue(args, ref i, argument);
                    } break;
                    case "--stamp":
                    {
                        options.StampFile = ReadValue(args, ref i, argument);
                    } break;
                    case "--dump-text":
                    {
                        options.DumpTextFile = ReadValue(args, ref i, argument);
                    } break;
                    case "--force":
                    {
                        options.Force = true;
                    } break;
                    default:
                        throw new ArgumentException("Unknown argument: " + argument);
                }
            }

            return options;
        }

        /// <summary>
        /// Retrieves usage.
        /// </summary>
        /// <returns>The requested usage.</returns>
        public static string GetUsage()
        {
            return
                "Usage:\n" +
                "  BlackSharp.Tools.JEDECManufacturerGenerator --input <JEP106.pdf> --output <JEP106ManufacturerMapping.g.cs> [options]\n\n" +
                "Options:\n" +
                "  --input <file>              JEDEC JEP106 PDF to parse.\n" +
                "  --input-directory <dir>     Directory containing JEP106 PDFs. The lexically newest *.pdf is used.\n" +
                "  --output <file>             Generated C# file path.\n" +
                "  --namespace <name>          Generated namespace. Default: BlackSharp.Hardware.Memory.Generated.\n" +
                "  --class <name>              Generated class name. Default: JEP106ManufacturerMapping.\n" +
                "  --stamp <file>              Optional stamp file used to skip unchanged input.\n" +
                "  --dump-text <file>          Optional extracted PDF text dump for parser diagnostics.\n" +
                "  --force                     Generate even when the stamp matches.\n" +
                "  --help                      Show this help.";
        }

        /// <summary>
        /// Processes validate for the command line component.
        /// </summary>
        /// <exception cref="ArgumentException">Thrown when the operation cannot be completed.</exception>
        public void Validate()
        {
            // Validate mutually exclusive input selection before checking output and generated C#
            // identifiers, yielding the most actionable command-line error first.
            if (!string.IsNullOrWhiteSpace(InputFile) && !string.IsNullOrWhiteSpace(InputDirectory))
            {
                throw new ArgumentException("Use either --input or --input-directory, not both.");
            }

            if (string.IsNullOrWhiteSpace(InputFile) && string.IsNullOrWhiteSpace(InputDirectory))
            {
                throw new ArgumentException("Missing --input or --input-directory.");
            }

            if (string.IsNullOrWhiteSpace(OutputFile))
            {
                throw new ArgumentException("Missing --output.");
            }

            if (!IsValidQualifiedIdentifier(NamespaceName))
            {
                throw new ArgumentException("Invalid --namespace value: " + NamespaceName);
            }

            if (!IsValidIdentifier(ClassName))
            {
                throw new ArgumentException("Invalid --class value: " + ClassName);
            }
        }

        /// <summary>
        /// Resolves input file.
        /// </summary>
        /// <returns>The resolved input file value.</returns>
        /// <exception cref="DirectoryNotFoundException">Thrown when the operation cannot be completed.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the operation cannot be completed.</exception>
        public string ResolveInputFile()
        {
            if (!string.IsNullOrWhiteSpace(InputFile))
            {
                return Path.GetFullPath(InputFile);
            }

            var directory = Path.GetFullPath(InputDirectory!);

            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException("Input directory was not found: " + directory);
            }

            var file = Directory
                .EnumerateFiles(directory, "*.pdf", SearchOption.TopDirectoryOnly)
                .OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (file == null)
            {
                throw new FileNotFoundException("Input directory does not contain a PDF: " + directory);
            }

            return file;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads value from the underlying device or platform.
        /// </summary>
        /// <param name="args">The args used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <returns>The value value read from the underlying device or platform.</returns>
        /// <exception cref="ArgumentException">Thrown when the operation cannot be completed.</exception>
        private static string ReadValue(string[] args, ref int index, string argument)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException("Missing value for " + argument + ".");
            }

            ++index;

            return args[index];
        }

        /// <summary>
        /// Determines whether valid qualified identifier.
        /// </summary>
        /// <param name="value">The value to use for is valid qualified identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidQualifiedIdentifier(string value)
        {
            return value
                .Split('.')
                .All(IsValidIdentifier);
        }

        /// <summary>
        /// Determines whether valid identifier.
        /// </summary>
        /// <param name="value">The value to use for is valid identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (!IsIdentifierStart(value[0]))
            {
                return false;
            }

            for (int i = 1; i < value.Length; ++i)
            {
                if (!IsIdentifierPart(value[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Determines whether identifier start.
        /// </summary>
        /// <param name="value">The value to use for is identifier start.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIdentifierStart(char value)
        {
            return value == '_' || char.IsLetter(value);
        }

        /// <summary>
        /// Determines whether identifier part.
        /// </summary>
        /// <param name="value">The value to use for is identifier part.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIdentifierPart(char value)
        {
            return value == '_' || char.IsLetterOrDigit(value);
        }

        #endregion
    }
}
