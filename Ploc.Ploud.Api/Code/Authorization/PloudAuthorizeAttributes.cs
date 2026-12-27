using Microsoft.AspNetCore.Authorization;
using System;

namespace Ploc.Ploud.Api
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class PloudReadAttribute : AuthorizeAttribute
    {
        public PloudReadAttribute()
            : base(PloudV2.ReadPolicy)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class PloudWriteAttribute : AuthorizeAttribute
    {
        public PloudWriteAttribute()
            : base(PloudV2.WritePolicy)
        {
        }
    }
}
