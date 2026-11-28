using System;

namespace Pictaurus
{
    /// <summary>Source of the current time, so timing logic can be tested.</summary>
    internal interface IClock
    {
        DateTime Now { get; }
    }
}
