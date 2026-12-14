using System;

namespace Vysota.Net
{
    // An annotated type is opt-in. Plain data types use all public fields in ordinal order.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class NetworkAttribute : Attribute
    {
        public readonly int Order;
        public NetworkAttribute(int order) => Order=order;
    }
}
