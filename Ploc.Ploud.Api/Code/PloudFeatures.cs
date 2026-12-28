namespace Ploc.Ploud.Api
{
    public class PloudFeatures
    {
        public bool? Api { get; set; }

        public bool? Web { get; set; }

        public bool IsApiEnabled
        {
            get
            {
                return this.Api ?? true;
            }
        }

        public bool IsWebEnabled
        {
            get
            {
                return this.Web ?? true;
            }
        }

        public bool IsWebAvailable
        {
            get
            {
                return this.IsApiEnabled && this.IsWebEnabled;
            }
        }
    }
}
