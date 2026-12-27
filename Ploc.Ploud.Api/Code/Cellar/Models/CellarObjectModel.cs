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
            this.CreatedAt = CellarValues.Date(ploudObject.TimeCreated);
            this.UpdatedAt = CellarValues.Date(ploudObject.TimeLastModified);
        }

        [JsonPropertyOrder(-2)]
        public string Id { get; }

        [JsonPropertyOrder(-1)]
        public string Name { get; }

        [JsonPropertyOrder(1)]
        public DateTime? CreatedAt { get; }

        [JsonPropertyOrder(2)]
        public DateTime? UpdatedAt { get; }
    }
}
