// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel system management engine group values.
    /// </summary>
    internal enum IntelSystemManagementEngineGroup
    {
        /// <summary>
        /// Includes all supported Intel system management engine group options.
        /// </summary>
        All                    = 0,

        /// <summary>
        /// Identifies the compute all Intel system management engine group option.
        /// </summary>
        ComputeAll             = 1,

        /// <summary>
        /// Identifies the media all Intel system management engine group option.
        /// </summary>
        MediaAll               = 2,

        /// <summary>
        /// Identifies the copy all Intel system management engine group option.
        /// </summary>
        CopyAll                = 3,

        /// <summary>
        /// Identifies the compute single Intel system management engine group option.
        /// </summary>
        ComputeSingle          = 4,

        /// <summary>
        /// Identifies the render single Intel system management engine group option.
        /// </summary>
        RenderSingle           = 5,

        /// <summary>
        /// Identifies the media decode single Intel system management engine group option.
        /// </summary>
        MediaDecodeSingle      = 6,

        /// <summary>
        /// Identifies the media encode single Intel system management engine group option.
        /// </summary>
        MediaEncodeSingle      = 7,

        /// <summary>
        /// Identifies the copy single Intel system management engine group option.
        /// </summary>
        CopySingle             = 8,

        /// <summary>
        /// Identifies the media enhancement single Intel system management engine group option.
        /// </summary>
        MediaEnhancementSingle = 9,

        /// <summary>
        /// Identifies the three D single Intel system management engine group option.
        /// </summary>
        ThreeDSingle           = 10,

        /// <summary>
        /// Identifies the three D render compute all Intel system management engine group option.
        /// </summary>
        ThreeDRenderComputeAll = 11,

        /// <summary>
        /// Identifies the render all Intel system management engine group option.
        /// </summary>
        RenderAll              = 12,

        /// <summary>
        /// Identifies the three D all Intel system management engine group option.
        /// </summary>
        ThreeDAll              = 13,

        /// <summary>
        /// Identifies the media codec single Intel system management engine group option.
        /// </summary>
        MediaCodecSingle       = 14,

        /// <summary>
        /// Indicates that the Intel system management engine group value could not be determined.
        /// </summary>
        Unknown                = -1,
    }
}
