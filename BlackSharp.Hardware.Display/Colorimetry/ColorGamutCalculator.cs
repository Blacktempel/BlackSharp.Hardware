// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Colorimetry
{
    /// <summary>
    /// Provides the color gamut calculator implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ColorGamutCalculator
    {
        #region Fields

        /// <summary>
        /// Defines the fixed epsilon value used by this component.
        /// </summary>
        private const double Epsilon = 0.000_000_001;

        /// <summary>
        /// Stores the known reference gamuts entries used by this component.
        /// </summary>
        private static readonly ReferenceGamut[] s_referenceGamuts =
        {
            new ReferenceGamut("sRGB"     , Point(0.640, 0.330), Point(0.300, 0.600), Point(0.150, 0.060)),
            new ReferenceGamut("Adobe RGB", Point(0.640, 0.330), Point(0.210, 0.710), Point(0.150, 0.060)),
            new ReferenceGamut("DCI-P3"   , Point(0.680, 0.320), Point(0.265, 0.690), Point(0.150, 0.060)),
            new ReferenceGamut("BT.2020"  , Point(0.708, 0.292), Point(0.170, 0.797), Point(0.131, 0.046)),
            new ReferenceGamut("NTSC 1953", Point(0.670, 0.330), Point(0.210, 0.710), Point(0.140, 0.080)),
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes calculate for the color gamut calculator component.
        /// </summary>
        /// <param name="coordinates">The coordinates used by the operation.</param>
        /// <returns>The calculate entries.</returns>
        public static IReadOnlyList<DisplayColorGamutCoverage> Calculate(DisplayChromaticityCoordinates coordinates)
        {
            // Treat the display primaries and each reference gamut as triangles in xy chromaticity
            // space; coverage is their intersection area relative to the reference area.
            if (coordinates == null)
            {
                return Array.Empty<DisplayColorGamutCoverage>();
            }

            Point2[] displayTriangle =
            {
                Point(coordinates.Red.X  , coordinates.Red.Y  ),
                Point(coordinates.Green.X, coordinates.Green.Y),
                Point(coordinates.Blue.X , coordinates.Blue.Y ),
            };

            var displayArea = PolygonArea(displayTriangle);

            if (displayArea <= Epsilon)
            {
                return Array.Empty<DisplayColorGamutCoverage>();
            }

            var result = new List<DisplayColorGamutCoverage>(s_referenceGamuts.Length);

            // Compare the display triangle with every supported reference gamut and record its coverage.
            foreach (var reference in s_referenceGamuts)
            {
                var referenceArea = PolygonArea(reference.Triangle);
                double coverage = referenceArea <= Epsilon
                    ? 0
                    : displayArea / referenceArea * 100.0;

                result.Add(new DisplayColorGamutCoverage(reference.Name, coverage));
            }

            return result.AsReadOnly();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes point for the color gamut calculator component.
        /// </summary>
        /// <param name="x">The x used by the operation.</param>
        /// <param name="y">The y used by the operation.</param>
        /// <returns>The value produced by point.</returns>
        private static Point2 Point(double x, double y)
        {
            return new Point2(x, y);
        }

        /// <summary>
        /// Processes polygon area for the color gamut calculator component.
        /// </summary>
        /// <param name="polygon">The polygon used by the operation.</param>
        /// <returns>The value produced by polygon area.</returns>
        private static double PolygonArea(IReadOnlyList<Point2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return 0;
            }

            double area = 0;

            for (int index = 0; index < polygon.Count; ++index)
            {
                var current = polygon[index];
                var next    = polygon[(index + 1) % polygon.Count];

                area += current.X * next.Y - next.X * current.Y;
            }

            return Math.Abs(area) * 0.5;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the reference gamut implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class ReferenceGamut
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ReferenceGamut"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="red">The red used by the operation.</param>
            /// <param name="green">The green used by the operation.</param>
            /// <param name="blue">The blue used by the operation.</param>
            public ReferenceGamut(string name, Point2 red, Point2 green, Point2 blue)
            {
                Name     = name;
                Triangle = new[] { red, green, blue };
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the triangle associated with this instance.
            /// </summary>
            public IReadOnlyList<Point2> Triangle { get; }

            #endregion
        }

        /// <summary>
        /// Represents point 2 data.
        /// </summary>
        private struct Point2
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="Point2"/> class.
            /// </summary>
            /// <param name="x">The x used by the operation.</param>
            /// <param name="y">The y used by the operation.</param>
            public Point2(double x, double y)
            {
                X = x;
                Y = y;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the X.
            /// </summary>
            public double X { get; }

            /// <summary>
            /// Gets the Y.
            /// </summary>
            public double Y { get; }

            #endregion
        }

        #endregion
    }
}
