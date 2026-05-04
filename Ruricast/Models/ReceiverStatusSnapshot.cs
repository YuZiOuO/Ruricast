namespace Ruricast.Models
{
    public sealed class ReceiverStatusSnapshot
    {
        public ReceiverStatusSnapshot(
            ReceiverState state,
            QualityProfile profile,
            int? negotiatedWidth = null,
            int? negotiatedHeight = null,
            int? negotiatedBitrate = null,
            string? message = null,
            string? error = null)
        {
            State = state;
            Profile = profile;
            NegotiatedWidth = negotiatedWidth;
            NegotiatedHeight = negotiatedHeight;
            NegotiatedBitrate = negotiatedBitrate;
            Message = message;
            Error = error;
        }

        public ReceiverState State { get; }

        public QualityProfile Profile { get; }

        public int? NegotiatedWidth { get; }

        public int? NegotiatedHeight { get; }

        public int? NegotiatedBitrate { get; }

        public string? Message { get; }

        public string? Error { get; }
    }
}
