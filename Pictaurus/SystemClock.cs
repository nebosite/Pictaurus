using System;

namespace Pictaurus
{
    internal class SystemClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }
}
