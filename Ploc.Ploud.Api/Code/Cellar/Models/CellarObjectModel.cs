using Ploc.Ploud.Library;
using System;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public class CellarObjectModel
    {
        public CellarObjectModel(IPloudObject ploudObject)
        {
            this.Id = ploudObject.Identifier;
            this.Name = CellarValues.Text(ploudObject.Name);
            this.TimeCreated = CellarValues.Date(ploudObject.TimeCreated);
            this.TimeLastModified = CellarValues.Date(ploudObject.TimeLastModified);
            this.Timestamp = ploudObject.Timestamp;
        }

        [JsonPropertyOrder(-2)]
        public string Id { get; }

        [JsonPropertyOrder(-1)]
        public string Name { get; }

        [JsonPropertyOrder(1)]
        public DateTime? TimeCreated { get; }

        [JsonPropertyOrder(2)]
        public DateTime? TimeLastModified { get; }

        [JsonPropertyOrder(3)]
        public long Timestamp { get; }
    }
}
