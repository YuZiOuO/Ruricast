using System;
using Ruricast.Models;

namespace Ruricast.Services
{
    public sealed class ReceiverStatusChangedEventArgs : EventArgs
    {
        public ReceiverStatusChangedEventArgs(ReceiverStatusSnapshot status)
        {
            Status = status;
        }

        public ReceiverStatusSnapshot Status { get; }
    }
}
