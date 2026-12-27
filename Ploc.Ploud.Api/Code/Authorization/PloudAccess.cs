using System;

namespace Ploc.Ploud.Api
{
    public class PloudAccess
    {
        public const string Read = "read";

        public const string Write = "write";

        public PloudAccess(string access, DateTimeOffset expires, string folderName, string fileName)
        {
            this.Access = access;
            this.Expires = expires;
            this.FolderName = folderName;
            this.FileName = fileName;
        }

        public string Access { get; }

        public DateTimeOffset Expires { get; }

        public string FolderName { get; }

        public string FileName { get; }

        public static bool IsKnown(string access)
        {
            return access == Read || access == Write;
        }
    }
}
