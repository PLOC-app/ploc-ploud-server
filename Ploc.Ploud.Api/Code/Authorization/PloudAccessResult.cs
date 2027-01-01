using System;

namespace Ploc.Ploud.Api
{
    public enum PloudAccessStatus
    {
        Denied = 0,

        Unavailable = 5,

        Ok = 200
    }

    public class PloudAccessResult
    {
        public static readonly PloudAccessResult Denied = new PloudAccessResult(PloudAccessStatus.Denied, null);

        public static readonly PloudAccessResult Unavailable = new PloudAccessResult(PloudAccessStatus.Unavailable, null);

        private PloudAccessResult(PloudAccessStatus status, PloudAccess access)
        {
            this.Status = status;
            this.Access = access;
        }

        public PloudAccessStatus Status { get; }

        public PloudAccess Access { get; }

        public static PloudAccessResult Ok(PloudAccess access)
        {
            return new PloudAccessResult(PloudAccessStatus.Ok, access);
        }
    }

    public class PloudAccessRenewal
    {
        public PloudAccessRenewal(PloudAccessStatus status, DateTimeOffset expires = default)
        {
            this.Status = status;
            this.Expires = expires;
        }

        public PloudAccessStatus Status { get; }

        public DateTimeOffset Expires { get; }
    }
}
