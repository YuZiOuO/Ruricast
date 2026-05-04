using System;
using Windows.Media.Core;

namespace Ruricast.Services
{
    public sealed class MediaSourceReceivedEventArgs : EventArgs
    {
        public MediaSourceReceivedEventArgs(MediaSource mediaSource)
        {
            MediaSource = mediaSource;
        }

        public MediaSource MediaSource { get; }
    }
}
