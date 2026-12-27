namespace Ploc.Ploud.Api
{
    public sealed record WineRackItemModel(string Id, ReferenceModel Rack, int Row, int Column, RackCaptionModel Caption, string Tags, string QrCode);
}
