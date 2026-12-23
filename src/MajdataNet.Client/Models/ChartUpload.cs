using MajdataNet.Client.Internal;
using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Groups the named files for an upload. The caller retains all four streams.</summary>
    public sealed class ChartUpload
    {
        /// <summary>Gets the Simai chart.</summary>
        public UploadFile Chart { get; }

        /// <summary>Gets the cover image.</summary>
        public UploadFile Image { get; }

        /// <summary>Gets the music track.</summary>
        public UploadFile Track { get; }

        /// <summary>Gets the optional video.</summary>
        public UploadFile? Video { get; }

        /// <summary>Checks the filenames used by the server to identify each part.</summary>
        /// <param name="chart">A file named maidata.txt.</param>
        /// <param name="image">A file named bg.jpg or bg.png.</param>
        /// <param name="track">A file named track.mp3.</param>
        /// <param name="video">An optional bg.mp4 or pv.mp4 up to 50 MiB.</param>
        /// <exception cref="ArgumentException">A required file is missing or a filename is invalid.</exception>
        public ChartUpload(UploadFile chart, UploadFile image, UploadFile track, UploadFile? video = null)
        {
            Chart = ApiInput.Required(chart, nameof(chart));
            Image = ApiInput.Required(image, nameof(image));
            Track = ApiInput.Required(track, nameof(track));
            Video = video;
            if (chart.FileName != "maidata.txt")
            {
                throw new ArgumentException("Expected maidata.txt.", nameof(chart));
            }
            if (image.FileName is not ("bg.jpg" or "bg.png"))
            {
                throw new ArgumentException("Expected bg.jpg or bg.png.", nameof(image));
            }
            if (track.FileName != "track.mp3")
            {
                throw new ArgumentException("Expected track.mp3.", nameof(track));
            }
            if (video is not null && video.FileName is not ("bg.mp4" or "pv.mp4"))
            {
                throw new ArgumentException("Expected bg.mp4 or pv.mp4.", nameof(video));
            }
        }
    }
}
