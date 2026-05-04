using System.Collections.Generic;

namespace Ruricast.Models
{
    public sealed class QualityProfile
    {
        public QualityProfile(string name, int width, int height, int bitrate)
        {
            Name = name;
            Width = width;
            Height = height;
            Bitrate = bitrate;
        }

        public string Name { get; }

        public int Width { get; }

        public int Height { get; }

        public int Bitrate { get; }

        public string Description => $"{Width}x{Height} @ {Bitrate / 1_000_000} Mbps";

        public override string ToString() => $"{Name} ({Description})";

        public static IReadOnlyList<QualityProfile> Defaults { get; } = new[]
        {
            new QualityProfile("4K High Bitrate", 3840, 2160, 45_000_000),
            new QualityProfile("1080p High Bitrate", 1920, 1080, 25_000_000)
        };
    }
}
