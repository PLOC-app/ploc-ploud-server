using ImageMagick;
using ImageMagick.Drawing;
using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarDocumentTests
    {
        private const string Account = "account";

        private const string NotificationPath = "/v1/notifications/ploud/cellarchanged";

        private const string FirstIdentifier = "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11";

        private const string SecondIdentifier = "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c12";

        private const string Url = "https://example.com/label.png?token=secret";

        private static string template;
        private FakeDownloads downloads;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-documents-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void ClassCleanup()
        {
            File.Delete(template);
        }

        [TestInitialize]
        public async Task TestInitialize()
        {
            this.downloads = new FakeDownloads { Respond = _ => Respond(SampleFiles.Png, "image/png") };
            await this.StartAsync(this.downloads);
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            await this.server.DisposeAsync();
        }

        [TestMethod]
        public async Task PostedDocumentIsReadable()
        {
            JsonObject body = NewDocument("wine", "w1");
            body["id"] = FirstIdentifier;
            body["keywords"] = "dos";
            body["tags"] = "a,b";
            JsonElement changes = await this.PostAsync("documents", body, HttpStatusCode.Created);
            JsonElement document = await this.GetAsync(string.Concat("documents/", FirstIdentifier));

            CollectionAssert.AreEqual(new[] { string.Concat("document/", FirstIdentifier) }, Saved(changes));
            Assert.AreEqual("Étiquette.png", document.GetProperty("name").GetString());
            Assert.AreEqual("Étiquette.png", this.Load<Document>(FirstIdentifier).OriginalPath);
            Assert.AreEqual("{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\"}", JsonSerializer.Serialize(document.GetProperty("parent"), Unescaped));
            Assert.AreEqual("image", document.GetProperty("type").GetString());
            Assert.AreEqual("image/png", document.GetProperty("contentType").GetString());
            Assert.AreEqual(SampleFiles.Png.Length, document.GetProperty("size").GetInt32());
            Assert.AreEqual(800, document.GetProperty("width").GetInt32());
            Assert.AreEqual(600, document.GetProperty("height").GetInt32());
            Assert.AreEqual("dos", document.GetProperty("keywords").GetString());
            Assert.AreEqual("a,b", document.GetProperty("tags").GetString());
            Assert.AreEqual("ploud-v2", this.Load<Document>(FirstIdentifier).DeviceIdentifier);
            CollectionAssert.AreEqual(SampleFiles.Png, await this.GetContentAsync(FirstIdentifier));
            Assert.AreEqual("png", this.Load<Wine>("w1").Image);
            Assert.AreEqual(0, this.downloads.Urls.Count);

            await this.server.StopAsync();
            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        public async Task BinaryFileIsReadable()
        {
            JsonObject body = NewFields();
            body["id"] = FirstIdentifier;
            body["usage"] = "coverImage";
            JsonElement changes = await this.PostFormAsync(HttpStatusCode.Created, DataPart(body), FilePart(SampleFiles.Png, "application/octet-stream"));
            Wine wine = this.Load<Wine>("w1");

            CollectionAssert.AreEquivalent(new[] { "wine/w1", string.Concat("document/", FirstIdentifier) }, Saved(changes));
            Assert.AreEqual("image/png", Data(changes, "document").GetProperty("contentType").GetString());
            Assert.AreEqual(("png", FirstIdentifier), (wine.Image, wine.CoverImage));
            CollectionAssert.AreEqual(SampleFiles.Png, await this.GetContentAsync(FirstIdentifier));
        }

        [TestMethod]
        [DataRow("text/plain", null, "text")]
        [DataRow("text/plain; charset=utf-8", null, "text")]
        [DataRow("application/octet-stream", "application/zip", "zip")]
        public async Task BinaryFileTypeIsRead(string partType, string contentType, string expectedType)
        {
            JsonObject body = NewFields();
            body["contentType"] = contentType;
            JsonElement changes = await this.PostFormAsync(HttpStatusCode.Created, FilePart(SampleFiles.Text, partType), DataPart(body));

            Assert.AreEqual(expectedType, Data(changes, "document").GetProperty("type").GetString());
        }

        [TestMethod]
        public async Task InvalidFormsAreRejected()
        {
            (string, HttpContent) Fields() => DataPart(NewFields());
            (string, HttpContent) Label() => FilePart(SampleFiles.Png, "image/png");
            JsonObject withContent = NewDocument("wine", "w1");
            JsonObject withUrl = NewDocument("wine", "w1", Url);

            foreach ((string error, string parameter, (string, HttpContent)[] parts) in new[]
            {
                ("invalid_parameter", "file", new[] { Fields() }),
                ("invalid_parameter", "data", new[] { Label() }),
                ("invalid_parameter", "data", new[] { Fields(), Fields(), Label() }),
                ("invalid_parameter", "file", new[] { Fields(), Label(), Label() }),
                ("invalid_parameter", "file", new[] { Fields(), FilePart(Array.Empty<byte>(), "image/png") }),
                ("invalid_parameter", "contentType", new[] { Fields(), FilePart(SampleFiles.Text, "application/octet-stream") }),
                ("invalid_parameter", "contentType", new[] { Fields(), FilePart(SampleFiles.Text, null) }),
                ("invalid_parameter", "content", new[] { DataPart(withContent), Label() }),
                ("invalid_parameter", "content", new[] { DataPart(withUrl), Label() }),
                ("unknown_parameter", "type", new[] { Fields(), Label(), ("type", new StringContent("wines")) }),
                ("invalid_body", null, new[] { ("data", new StringContent("{")), Label() }),
                ("invalid_body", null, new[] { (null, new StringContent("{}")), Label() })
            })
            {
                await this.AssertFormFailsAsync(Form(parts), HttpStatusCode.BadRequest, error, parameter);
            }

            Assert.AreEqual(0, this.downloads.Urls.Count);
        }

        [TestMethod]
        [DataRow("multipart/form-data", "--x--")]
        [DataRow("multipart/form-data; boundary=x", "")]
        [DataRow("multipart/form-data; boundary=x", "--x\r\nContent-Disposition: form-data; name=\"file\"\r\n\r\nabc")]
        [DataRow("multipart/form-data; boundary=x", "--x\r\nContent-Disposition\r\n\r\nabc\r\n--x--")]
        public async Task MalformedFormsAreRejected(string contentType, string text)
        {
            ByteArrayContent content = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

            await this.AssertFormFailsAsync(content, HttpStatusCode.BadRequest, "invalid_body", null);
        }

        [TestMethod]
        public async Task BinarySizeIsLimited()
        {
            await this.PostFormAsync(HttpStatusCode.Created, DataPart(NewFields()), FilePart(PaddedPng(DocumentQuota.MaxLength), "image/png"));
            await this.AssertFormFailsAsync(Form(DataPart(NewFields()), FilePart(PaddedPng(DocumentQuota.MaxLength + 1), "image/png")), HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);
            await this.AssertFormFailsAsync(Form(DataPart(NewFields()), FilePart(PaddedPng(CellarBody.MaxLengthWithDocuments), "image/png")), HttpStatusCode.RequestEntityTooLarge, "body_too_large", null);
        }

        [TestMethod]
        [DataRow("wines")]
        [DataRow("batch")]
        [DataRow("documents")]
        public async Task OtherFormsAreRejected(string query)
        {
            HttpContent content = query == "documents"
                ? new FormUrlEncodedContent(new Dictionary<string, string> { ["type"] = "wines" })
                : Form(DataPart(NewFields()), FilePart(SampleFiles.Png, "image/png"));

            await this.AssertFormFailsAsync(content, HttpStatusCode.UnsupportedMediaType, "invalid_body", null, query);
        }

        [TestMethod]
        public async Task FormsHaveNoQueryParameters()
        {
            await this.AssertFormFailsAsync(Form(DataPart(NewFields()), FilePart(SampleFiles.Png, "image/png")), HttpStatusCode.BadRequest, "unknown_parameter", "a", "documents?a=b");
        }

        [TestMethod]
        public async Task DocumentIsLoadedFromAUrl()
        {
            JsonElement changes = await this.PostAsync("documents", NewDocument("tastingNote", "t1", Url), HttpStatusCode.Created);
            JsonElement document = Data(changes, "document");

            CollectionAssert.AreEqual(new[] { Url }, this.downloads.Urls);
            Assert.AreEqual("tastingNote", document.GetProperty("parent").GetProperty("type").GetString());
            Assert.AreEqual("t1", document.GetProperty("parent").GetProperty("id").GetString());
            Assert.AreEqual("image/png", document.GetProperty("contentType").GetString());
            CollectionAssert.AreEqual(SampleFiles.Png, await this.GetContentAsync(document.GetProperty("id").GetString()));
            Assert.IsFalse(this.server.Messages.Any(message => message.Contains("example.com")));
        }

        [TestMethod]
        [DataRow("\"image\"", true, false)]
        [DataRow("\"coverImage\"", false, true)]
        [DataRow("null", false, false)]
        public async Task WineUsesTheDocument(string usage, bool isImage, bool isCoverImage)
        {
            JsonObject body = NewDocument("wine", "w1");
            body["id"] = FirstIdentifier;
            body["usage"] = JsonNode.Parse(usage);
            JsonElement changes = await this.PostAsync("documents", body, HttpStatusCode.Created);
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual((isImage ? FirstIdentifier : "png", isImage ? 800 : 0, isImage ? 600 : 0), (wine.Image, wine.ImageWidth, wine.ImageHeight));
            Assert.AreEqual((isCoverImage ? FirstIdentifier : null, isCoverImage ? 800 : 0, isCoverImage ? 600 : 0), (wine.CoverImage, wine.CoverImageWidth, wine.CoverImageHeight));
            Assert.AreEqual(isImage || isCoverImage, Saved(changes).Contains("wine/w1"));
            Assert.IsNotNull(this.Load<Document>("png"));
        }

        [TestMethod]
        public async Task TastingNotesUseTheDocument()
        {
            JsonObject body = NewDocument("tastingNote", "t1");
            body["id"] = FirstIdentifier;
            body["usage"] = "image";
            this.Save<TastingNotes>("t1", "Note", notes => notes.Image = "png");
            JsonElement changes = await this.PostAsync("documents", body, HttpStatusCode.Created);

            Assert.IsNotNull(this.Load<Document>("png"));
            Assert.AreEqual($"{{\"id\":\"{FirstIdentifier}\",\"width\":800,\"height\":600}}", Data(changes, "tastingNote").GetProperty("image").GetRawText());
            Assert.AreEqual(FirstIdentifier, this.Load<TastingNotes>("t1").Image);
        }

        [TestMethod]
        public async Task FirstImageOfTastingNotesIsUsed()
        {
            this.Save<TastingNotes>("t1", "Note", notes => notes.Image = null);
            await this.PostAsync("documents", NewDocument("tastingNote", "t1", file: SampleFiles.Pdf), HttpStatusCode.Created);
            Assert.IsNull(this.Load<TastingNotes>("t1").Image);

            JsonObject first = NewDocument("tastingNote", "t1");
            first["id"] = FirstIdentifier;
            JsonElement changes = await this.PostAsync("documents", first, HttpStatusCode.Created);
            TastingNotes notes = this.Load<TastingNotes>("t1");

            CollectionAssert.AreEquivalent(new[] { "tastingNote/t1", string.Concat("document/", FirstIdentifier) }, Saved(changes));
            Assert.AreEqual((FirstIdentifier, 800, 600), (notes.Image, notes.ImageWidth, notes.ImageHeight));

            JsonObject second = NewDocument("tastingNote", "t1");
            second["id"] = SecondIdentifier;
            changes = await this.PostAsync("documents", second, HttpStatusCode.Created);

            CollectionAssert.AreEqual(new[] { string.Concat("document/", SecondIdentifier) }, Saved(changes));
            Assert.AreEqual(FirstIdentifier, this.Load<TastingNotes>("t1").Image);
        }

        [TestMethod]
        public async Task FirstImageOfAWineIsOnlyAttached()
        {
            this.Save<Wine>("w2", "Autre", wine => (wine.Image, wine.CoverImage) = (null, null));
            JsonElement changes = await this.PostAsync("documents", NewDocument("wine", "w2"), HttpStatusCode.Created);

            Assert.AreEqual(1, Saved(changes).Length);
            Assert.IsNull(this.Load<Wine>("w2").Image);
        }

        [TestMethod]
        public async Task NextImageOfTastingNotesIsUsed()
        {
            this.Save<Document>("a", "a", document => (document.Parent, document.ParentType, document.Type, document.Order, document.Width, document.Height) = ("t2", (int)PloudObjectType.TastingNotes, 5, 12, 30, 40));
            this.Save<Document>("b", "b", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("t2", (int)PloudObjectType.TastingNotes, 5, 10));
            this.Save<Document>("c", "c", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("t2", (int)PloudObjectType.TastingNotes, 1, 1));
            this.Save<Document>("d", "d", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("t2", (int)PloudObjectType.Wine, 5, 2));
            this.Save<Document>("e", "e", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("t2", (int)PloudObjectType.TastingNotes, 5, 11));
            this.Save<TastingNotes>("t2", "Note", notes => (notes.Image, notes.ImageWidth, notes.ImageHeight) = ("b", 1, 2));

            CollectionAssert.AreEqual(new[] { "tastingNote/t2" }, Saved(await this.DeleteAsync("documents", "b")));
            Assert.AreEqual("e", this.Load<TastingNotes>("t2").Image);
            await this.PostAsync("batch", Batch(await this.DeletionAsync("e"), await this.DeletionAsync("c")));
            TastingNotes notes = this.Load<TastingNotes>("t2");
            Assert.AreEqual(("a", 30, 40), (notes.Image, notes.ImageWidth, notes.ImageHeight));
            await this.DeleteAsync("documents", "a");
            notes = this.Load<TastingNotes>("t2");
            Assert.AreEqual((null, 0, 0), (notes.Image, notes.ImageWidth, notes.ImageHeight));
        }

        [TestMethod]
        [DataRow("a", null, "a", "b", null)]
        [DataRow("a", "c", "a", null, "c")]
        [DataRow("a", "c", "c", "a", null)]
        [DataRow(null, "a", "a", "b", null)]
        [DataRow("a", "a", "a", "b", null)]
        [DataRow(null, null, "a", null, null)]
        public async Task NextImageOfAWineIsUsed(string image, string coverImage, string deleted, string expectedImage, string expectedCoverImage)
        {
            this.Save<Document>("a", "a", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("w2", (int)PloudObjectType.Wine, 5, 1));
            this.Save<Document>("c", "c", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("w2", (int)PloudObjectType.Wine, 5, 4));
            this.Save<Document>("b", "b", document => (document.Parent, document.ParentType, document.Type, document.Order, document.Width, document.Height) = ("w2", (int)PloudObjectType.Wine, 5, 3, 30, 40));
            this.Save<Document>("pdf", "pdf", document => (document.Parent, document.ParentType, document.Type, document.Order) = ("w2", (int)PloudObjectType.Wine, 1, 2));
            this.Save<Wine>("w2", "Autre", wine => (wine.Image, wine.CoverImage) = (image, coverImage));
            JsonElement changes = await this.DeleteAsync("documents", deleted);
            Wine wine = this.Load<Wine>("w2");

            Assert.AreEqual((expectedImage, expectedCoverImage), (wine.Image, wine.CoverImage));
            Assert.AreEqual(expectedImage == "b" ? (30, 40) : (0, 0), (wine.ImageWidth, wine.ImageHeight));
            Assert.AreEqual(image != null || coverImage != null, Saved(changes).Contains("wine/w2"));
        }

        [TestMethod]
        [DataRow("Pdf", null, "Fiche", "Fiche.pdf")]
        [DataRow("Pdf", null, "Fiche.PDF", "Fiche.PDF")]
        [DataRow("Pdf", null, "Fiche 1.2", "Fiche 1.2.pdf")]
        [DataRow("Jpeg", null, "photo.jpeg", "photo.jpeg")]
        [DataRow("Jpeg", null, "photo.PNG", "photo.jpg")]
        [DataRow("Pdf", null, "photo.png", "photo.png.pdf")]
        [DataRow("Jpeg", null, "photo.pdf", "photo.pdf.jpg")]
        [DataRow("Text", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "Notes", "Notes.docx")]
        [DataRow("Text", "text/plain; charset=utf-8", "Notes", "Notes.txt")]
        [DataRow("Pdf", null, "Fiche 2020/2021", "Fiche 2020-2021.pdf")]
        [DataRow("Pdf", null, "a\\b:c*d?e\"f<g>h|i.pdf", "a-b-c-d-e-f-g-h-i.pdf")]
        [DataRow("Pdf", null, "../../Fiche", "-..-Fiche.pdf")]
        [DataRow("Pdf", null, "Fiche\r\n\ttechnique", "Fiche---technique.pdf")]
        [DataRow("Pdf", null, " .Fiche .pdf .", "Fiche.pdf")]
        [DataRow("Pdf", null, ".pdf", "pdf.pdf")]
        [DataRow("Pdf", null, "Fiche.\u00a0", "Fiche.pdf")]
        [DataRow("Pdf", null, "Crémant 🍾 d'Alsace & Cie #1 100%", "Crémant 🍾 d'Alsace & Cie #1 100%.pdf")]
        public async Task NameHasTheExtensionOfTheFile(string file, string contentType, string name, string expectedName)
        {
            JsonObject body = NewDocument("wine", "w1", file: SampleFiles.Get(file));
            body["id"] = FirstIdentifier;
            body["name"] = name;
            body["contentType"] = contentType;
            await this.PostAsync("documents", body, HttpStatusCode.Created);
            Document document = this.Load<Document>(FirstIdentifier);

            Assert.AreEqual((expectedName, expectedName), (document.Name, document.OriginalPath));
        }

        [TestMethod]
        [DataRow("application/msword", "a.doc")]
        [DataRow("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "a.docx")]
        [DataRow("application/vnd.ms-excel", "a.xls")]
        [DataRow("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "a.xlsx")]
        [DataRow("application/vnd.ms-powerpoint", "a.ppt")]
        [DataRow("application/vnd.openxmlformats-officedocument.presentationml.presentation", "a.pptx")]
        [DataRow("application/rtf", "a.rtf")]
        [DataRow("text/rtf", "a.rtf")]
        [DataRow("video/mp4", "a.mp4")]
        [DataRow("video/quicktime", "a.mov")]
        [DataRow("text/html", "a.html")]
        [DataRow("text/plain", "a.txt")]
        [DataRow("audio/mpeg", "a.mp3")]
        [DataRow("audio/mp4", "a.m4a")]
        [DataRow("audio/wav", "a.wav")]
        [DataRow("application/zip", "a.zip")]
        public void EveryTypeHasAnExtension(string contentType, string expectedName)
        {
            DocumentContent content = DocumentContent.Create(SampleFiles.Text, contentType);

            Assert.AreEqual(expectedName, DocumentContent.GetFileName("a", content.ContentType));
        }

        [TestMethod]
        [DataRow("a", 255, "", 236)]
        [DataRow("a", 251, ".PDF", 236)]
        [DataRow("é", 255, "", 118)]
        [DataRow("🍾", 100, ".pdf", 59)]
        [DataRow("a", 236, ".pdf", 236)]
        public void LongNamesAreShortened(string character, int count, string extension, int expectedCount)
        {
            string name = string.Concat(string.Concat(Enumerable.Repeat(character, count)), extension);
            string expectedName = string.Concat(string.Concat(Enumerable.Repeat(character, expectedCount)), extension.Length == 0 ? ".pdf" : extension);

            Assert.AreEqual(expectedName, DocumentContent.GetFileName(name, "application/pdf"));
        }

        [TestMethod]
        [DataRow("photo.heic", 1024, 683)]
        [DataRow("rotated.heic", 1024, 683)]
        public async Task HeicIsConverted(string file, int width, int height)
        {
            JsonObject body = NewDocument("wine", "w1", file: SampleFiles.Load(file));
            body["id"] = FirstIdentifier;
            body["name"] = file;
            body["usage"] = "image";
            JsonElement document = Data(await this.PostAsync("documents", body, HttpStatusCode.Created), "document");
            byte[] content = await this.GetContentAsync(FirstIdentifier);
            ImageHeader header = ImageHeader.Read(content);
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual(("image/jpeg", width, height), (header.ContentType, header.Width, header.Height));
            Assert.AreEqual("image/jpeg", document.GetProperty("contentType").GetString());
            Assert.AreEqual(content.Length, document.GetProperty("size").GetInt32());
            Assert.AreEqual(Path.ChangeExtension(file, "jpg"), document.GetProperty("name").GetString());
            Assert.AreEqual((width, height), (wine.ImageWidth, wine.ImageHeight));
        }

        [TestMethod]
        [DataRow(MagickFormat.Jpeg, 2048, 1000, 1024, 500)]
        [DataRow(MagickFormat.Jpeg, 6000, 3000, 1024, 512)]
        [DataRow(MagickFormat.Png, 1000, 2048, 500, 1024)]
        [DataRow(MagickFormat.Gif, 1025, 10, 1024, 10)]
        [DataRow(MagickFormat.WebP, 1025, 1025, 1024, 1024)]
        public async Task LargeImagesAreReduced(MagickFormat format, int width, int height, int expectedWidth, int expectedHeight)
        {
            DocumentContent content = await ConvertAsync(NewImage(format, width, height));

            Assert.AreEqual(("image/jpeg", expectedWidth, expectedHeight), (content.ContentType, content.Width, content.Height));
            Assert.AreEqual(new ImageHeader("image/jpeg", expectedWidth, expectedHeight), ImageHeader.Read(content.Data));
        }

        [TestMethod]
        [DataRow(MagickFormat.Jpeg)]
        [DataRow(MagickFormat.Png)]
        [DataRow(MagickFormat.Gif)]
        [DataRow(MagickFormat.WebP)]
        public async Task SmallImagesAreKept(MagickFormat format)
        {
            byte[] data = NewImage(format, ImageConverter.MaxSideLength, 20);

            CollectionAssert.AreEqual(data, (await ConvertAsync(data)).Data);
        }

        [TestMethod]
        public async Task UprightPhotosAreKept()
        {
            byte[] data = NewImage(MagickFormat.Jpeg, 40, 20, image =>
            {
                ExifProfile profile = new ExifProfile();
                profile.SetValue(ExifTag.Orientation, (ushort)1);
                image.Orientation = Orientation.TopLeft;
                image.SetProfile(profile);
            });

            CollectionAssert.AreEqual(data, (await ConvertAsync(data)).Data);
        }

        [TestMethod]
        public async Task ColorsAreConvertedForScreens()
        {
            DocumentContent print = await ConvertAsync(NewImage(MagickFormat.Jpeg, 1100, 10, image => image.ColorSpace = ColorSpace.CMYK));
            DocumentContent photo = await ConvertAsync(NewImage(MagickFormat.Png, 1100, 10, image => image.SetProfile(ColorProfiles.AdobeRGB1998), MagickColor.FromRgb(200, 100, 50)));
            using MagickImage printResult = new MagickImage(print.Data);
            using MagickImage photoResult = new MagickImage(photo.Data);

            Assert.AreEqual(ColorSpace.sRGB, printResult.ColorSpace);
            Assert.IsTrue(printResult.GetPixels().GetPixel(5, 5).ToColor().R > 200);
            Assert.IsTrue(photoResult.GetPixels().GetPixel(5, 5).ToColor().R > 210);
            Assert.AreEqual((uint)ImageConverter.JpegQuality, photoResult.Quality);
        }

        [TestMethod]
        public async Task MemoryIsLimited()
        {
            DocumentContent content = await ConvertAsync(NewLargePng(6000, ImageConverter.MaxPixels / 6000, false));
            Assert.AreEqual((614, 1024), (content.Width, content.Height));

            CellarException exception = await Assert.ThrowsExceptionAsync<CellarException>(() => ConvertAsync(NewLargePng(6000, ImageConverter.MaxPixels / 6000, true)));
            Assert.AreEqual(413, exception.StatusCode);
        }

        [TestMethod]
        public async Task ConversionStopsWithTheRequest()
        {
            DocumentContent content = DocumentContent.Create(NewImage(MagickFormat.Png, 1100, 10), null);

            await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => ImageConverter.FitAsync(content, new CancellationToken(true)));
        }

        [TestMethod]
        [DataRow(MagickFormat.Jpeg)]
        [DataRow(MagickFormat.WebP)]
        public async Task PhotosAreTurnedUpright(MagickFormat format)
        {
            byte[] data = NewImage(format, 40, 20, image =>
            {
                image.Draw(new Drawables().FillColor(MagickColors.Blue).Rectangle(0, 0, 19, 19));
                image.Orientation = Orientation.RightTop;
                ExifProfile profile = new ExifProfile();
                profile.SetValue(ExifTag.Orientation, (ushort)6);
                profile.SetValue(ExifTag.Artist, "secret");
                image.SetProfile(profile);
            });
            DocumentContent content = await ConvertAsync(data);
            using MagickImage result = new MagickImage(content.Data);

            Assert.AreEqual((20, 40), (content.Width, content.Height));
            Assert.IsNull(result.GetExifProfile());
            Assert.IsTrue(result.GetPixels().GetPixel(10, 5).ToColor().B > 200);
            Assert.IsTrue(result.GetPixels().GetPixel(10, 35).ToColor().B < 50);
        }

        [TestMethod]
        public async Task TransparencyBecomesWhite()
        {
            DocumentContent content = await ConvertAsync(NewImage(MagickFormat.Png, 1100, 10, color: MagickColors.Transparent));
            using MagickImage result = new MagickImage(content.Data);

            Assert.IsTrue(result.GetPixels().GetPixel(5, 5).ToColor().G > 250);
        }

        [TestMethod]
        public async Task ImagesWithTooManyPixelsAreRejected()
        {
            byte[] data = (byte[])SampleFiles.Png.Clone();
            BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(16), 6001);
            BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(20), 10000);

            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", file: data), HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);
            BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(16), 6000);
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", file: data), HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", file: SampleFiles.Heic), HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
        }

        [TestMethod]
        public async Task LargeDownloadsAreStopped()
        {
            foreach (bool hasLength in new[] { true, false })
            {
                CountingStream stream = new CountingStream();
                this.downloads.Respond = _ =>
                {
                    HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(stream) };
                    response.Content.Headers.ContentLength = hasLength ? DocumentQuota.MaxLength + 1 : null;

                    return response;
                };
                await this.AssertFailsAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);

                Assert.IsTrue(stream.Count <= (hasLength ? 0 : DocumentQuota.MaxLength + CellarBody.MaxLength), stream.Count.ToString());
            }
        }

        [TestMethod]
        public async Task ContentTypeLengthIsLimited()
        {
            JsonObject body = NewDocument("wine", "w1");
            body["contentType"] = new string('a', 255);
            await this.PostAsync("documents", body, HttpStatusCode.Created);
            body["contentType"] = new string('a', 256);
            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
        }

        [TestMethod]
        public async Task FormTypeIsCaseInsensitive()
        {
            MultipartFormDataContent form = Form(DataPart(NewFields()), FilePart(SampleFiles.Png, "image/png"));
            string contentType = form.Headers.ContentType.ToString().Replace("multipart/form-data", "Multipart/Form-Data");
            form.Headers.Remove("Content-Type");
            form.Headers.TryAddWithoutValidation("Content-Type", contentType);
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/documents", Account, PloudAccess.Write, content: form);

            Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        }

        [TestMethod]
        public async Task NewDocumentsAreAddedLast()
        {
            this.Save<Document>("last", "last", document => (document.Parent, document.ParentType, document.Order) = ("w2", (int)PloudObjectType.Wine, 4));
            this.Save<Document>("other", "other", document => (document.Parent, document.ParentType, document.Order) = ("w2", (int)PloudObjectType.Rack, 9));

            Assert.AreEqual(5, Data(await this.PostAsync("documents", NewDocument("wine", "w2"), HttpStatusCode.Created), "document").GetProperty("order").GetInt32());
            Assert.AreEqual(1, Data(await this.PostAsync("documents", NewDocument("tastingNote", "t2"), HttpStatusCode.Created), "document").GetProperty("order").GetInt32());
        }

        [TestMethod]
        [DataRow("Png", null, "image", "image/png")]
        [DataRow("Png", "text/plain", "image", "image/png")]
        [DataRow("Jpeg", null, "image", "image/jpeg")]
        [DataRow("Gif", null, "image", "image/gif")]
        [DataRow("LossyWebp", null, "image", "image/webp")]
        [DataRow("LosslessWebp", null, "image", "image/webp")]
        [DataRow("ExtendedWebp", null, "image", "image/webp")]
        [DataRow("Pdf", null, "pdf", "application/pdf")]
        [DataRow("Text", " Text/Plain; charset=utf-8", "text", "text/plain")]
        [DataRow("Text", "text/html", "html", "text/html")]
        [DataRow("Text", "application/msword", "word", "application/msword")]
        [DataRow("Text", "application/vnd.ms-excel", "excel", "application/vnd.ms-excel")]
        [DataRow("Text", "application/vnd.ms-powerpoint", "powerPoint", "application/vnd.ms-powerpoint")]
        [DataRow("Text", "application/rtf", "rtf", "application/rtf")]
        [DataRow("Text", "video/mp4", "movie", "video/mp4")]
        [DataRow("Text", "audio/mpeg", "sound", "audio/mpeg")]
        [DataRow("Text", "application/zip", "zip", "application/zip")]
        public async Task FileTypeIsDetected(string file, string contentType, string expectedType, string expectedContentType)
        {
            JsonObject body = NewDocument("wine", "w1", file: SampleFiles.Get(file));
            body["contentType"] = contentType;
            JsonElement document = Data(await this.PostAsync("documents", body, HttpStatusCode.Created), "document");

            Assert.AreEqual(expectedType, document.GetProperty("type").GetString());
            Assert.AreEqual(expectedContentType, document.GetProperty("contentType").GetString());
            Assert.AreEqual(expectedType == "image" ? "800x600" : "x", $"{document.GetProperty("width")}x{document.GetProperty("height")}");
        }

        [TestMethod]
        [DataRow("Text", null)]
        [DataRow("Text", "application/pdf")]
        [DataRow("Text", "image/png")]
        [DataRow("Text", "image/svg+xml")]
        [DataRow("Avif", "image/avif")]
        [DataRow("EmptyPng", null)]
        [DataRow("TruncatedJpeg", "image/jpeg")]
        [DataRow("HeicWithoutSize", "image/heic")]
        public async Task UnsupportedFilesAreRejected(string file, string contentType)
        {
            JsonObject body = NewDocument("wine", "w1", file: SampleFiles.Get(file));
            body["contentType"] = contentType;

            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
        }

        [TestMethod]
        [DataRow("Png")]
        [DataRow("Jpeg")]
        [DataRow("Gif")]
        [DataRow("LossyWebp")]
        [DataRow("LosslessWebp")]
        [DataRow("ExtendedWebp")]
        [DataRow("Heic")]
        public void TruncatedImagesAreHandled(string file)
        {
            byte[] data = SampleFiles.Get(file);

            for (int length = 0; length < data.Length; length++)
            {
                ImageHeader header = ImageHeader.Read(data.AsSpan(0, length));

                Assert.IsTrue(header == null || header.Width > 0 && header.Height > 0);
            }
        }

        [TestMethod]
        public void RealImageIsRead()
        {
            ImageHeader header = ImageHeader.Read(SampleFiles.Load("logo.webp"));

            Assert.AreEqual("image/webp", header.ContentType);
            Assert.AreEqual((180, 180), (header.Width, header.Height));
        }

        [TestMethod]
        [DataRow("name", null, "invalid_parameter", "name")]
        [DataRow("name", "\" \"", "invalid_parameter", "name")]
        [DataRow("name", "\" .. \"", "invalid_parameter", "name")]
        [DataRow("parent", null, "invalid_parameter", "parent")]
        [DataRow("parent", "\"w1\"", "invalid_parameter", "parent")]
        [DataRow("parent", "{}", "invalid_parameter", "parent.type")]
        [DataRow("parent", "{ \"type\": \"rack\", \"id\": \"rack-a\" }", "invalid_parameter", "parent.type")]
        [DataRow("parent", "{ \"type\": \"wine\" }", "invalid_parameter", "parent.id")]
        [DataRow("parent", "{ \"type\": \"wine\", \"id\": \"t1\" }", "invalid_parameter", "parent.id")]
        [DataRow("parent", "{ \"type\": \"tastingNote\", \"id\": \"w1\" }", "invalid_parameter", "parent.id")]
        [DataRow("parent", "{ \"type\": \"wine\", \"id\": \"w1\", \"name\": \"x\" }", "unknown_parameter", "parent.name")]
        [DataRow("usage", "[\"image\"]", "invalid_parameter", "usage")]
        [DataRow("usage", "\"unknown\"", "invalid_parameter", "usage")]
        [DataRow("usages", "[\"image\", \"coverImage\"]", "unknown_parameter", "usages")]
        [DataRow("content", null, "invalid_parameter", "content")]
        [DataRow("content", "null", "invalid_parameter", "content")]
        [DataRow("content", "\"\"", "invalid_parameter", "content")]
        [DataRow("content", "\"%%\"", "invalid_parameter", "content")]
        [DataRow("content", "12", "invalid_parameter", "content")]
        [DataRow("url", "\"https://example.com/a.png\"", "invalid_parameter", "content")]
        [DataRow("id", "\"1\"", "invalid_parameter", "id")]
        [DataRow("order", "1", "unknown_parameter", "order")]
        [DataRow("width", "1", "unknown_parameter", "width")]
        public async Task InvalidDocumentsAreRejected(string field, string value, string error, string parameter)
        {
            JsonObject body = NewDocument("wine", "w1");
            body.Remove(field);

            if (value != null)
            {
                body[field] = JsonNode.Parse(value);
            }

            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("wine", "w1", "Pdf", "image")]
        [DataRow("tastingNote", "t1", "Pdf", "image")]
        [DataRow("tastingNote", "t1", "Png", "coverImage")]
        public async Task ImpossibleUsagesAreRejected(string type, string identifier, string file, string usage)
        {
            JsonObject body = NewDocument(type, identifier, file: SampleFiles.Get(file));
            body["usage"] = usage;

            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "usage");
        }

        [TestMethod]
        [DataRow("\"ftp://example.com/a.png\"")]
        [DataRow("\"file:///etc/passwd\"")]
        [DataRow("\"/label.png\"")]
        [DataRow("\"https://user:password@example.com/a.png\"")]
        [DataRow("\"\"")]
        [DataRow("null")]
        [DataRow("12")]
        public async Task InvalidUrlsAreRejected(string url)
        {
            JsonObject body = NewDocument("wine", "w1", Url);
            body["url"] = JsonNode.Parse(url);
            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "url");

            body["url"] = string.Concat("https://example.com/", new string('a', 2048));
            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "url");
            Assert.AreEqual(0, this.downloads.Urls.Count);
        }

        [TestMethod]
        public async Task FailedDownloadsAreReported()
        {
            JsonObject body = NewDocument("wine", "w1", Url);

            foreach (Func<HttpResponseMessage> respond in new Func<HttpResponseMessage>[]
            {
                () => new HttpResponseMessage(HttpStatusCode.NotFound),
                () => new HttpResponseMessage(HttpStatusCode.Redirect),
                () => throw new HttpRequestException(),
                () => throw new TaskCanceledException(),
                () => throw new IOException()
            })
            {
                this.downloads.Respond = _ => respond();
                await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "download_failed", "url");
            }

            this.downloads.Respond = _ => Respond(Array.Empty<byte>(), "image/png");
            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "url");
            this.downloads.Respond = _ => Respond(SampleFiles.Text, "application/octet-stream");
            await this.AssertFailsAsync("documents", body, HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
        }

        [TestMethod]
        public async Task DownloadedTypeCanBeReplaced()
        {
            this.downloads.Respond = _ => Respond(SampleFiles.Text, "text/plain");
            Assert.AreEqual("text", Data(await this.PostAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.Created), "document").GetProperty("type").GetString());

            JsonObject body = NewDocument("wine", "w1", Url);
            body["contentType"] = "application/zip";
            Assert.AreEqual("zip", Data(await this.PostAsync("documents", body, HttpStatusCode.Created), "document").GetProperty("type").GetString());
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task DownloadSizeIsLimited(bool hasLength)
        {
            this.downloads.Respond = _ => Respond(PaddedPng(DocumentQuota.MaxLength + 1), "image/png", hasLength);
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);

            this.downloads.Respond = _ => Respond(PaddedPng(DocumentQuota.MaxLength), "image/png", hasLength);
            await this.PostAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.Created);
        }

        [TestMethod]
        public async Task PostedSizeIsLimited()
        {
            await this.PostAsync("documents", NewDocument("wine", "w1", file: PaddedPng(DocumentQuota.MaxLength)), HttpStatusCode.Created);
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", file: PaddedPng(DocumentQuota.MaxLength + 1)), HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", file: PaddedPng(DocumentQuota.MaxLength + CellarBody.MaxLength)), HttpStatusCode.RequestEntityTooLarge, "body_too_large", null);
        }

        [TestMethod]
        public async Task BatchSizeIsLimited()
        {
            this.downloads.Respond = _ => Respond(PaddedPng(DocumentQuota.MaxLength / 2 + 1), "image/png");
            JsonObject batch = Batch(Create(NewDocument("wine", "w1", Url)), Create(NewDocument("wine", "w1", Url)));
            JsonElement result = await this.AssertFailsAsync("batch", batch, HttpStatusCode.RequestEntityTooLarge, "document_too_large", null);

            Assert.AreEqual(1, result.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        [DataRow("http://127.0.0.1")]
        [DataRow("http://localhost")]
        [DataRow("http://[::1]")]
        [DataRow("http://2130706433")]
        public async Task LocalNetworkIsUnreachable(string host)
        {
            await this.server.DisposeAsync();
            await this.StartAsync(null);
            int calls = this.server.Ploc.Count("/v1/label.png");
            string url = string.Concat(host, ":", this.server.Ploc.BaseAddress.Port, "/v1/label.png");

            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", url), HttpStatusCode.BadRequest, "download_failed", "url");
            Assert.AreEqual(calls, this.server.Ploc.Count("/v1/label.png"));
        }

        [TestMethod]
        public async Task DownloadsAreNotTraced()
        {
            await this.server.DisposeAsync();
            await this.StartAsync(DocumentDownloader.CreateHandler(_ => true));
            TelemetryRecorder recorder = new TelemetryRecorder();
            this.server.Services.GetRequiredService<TelemetryConfiguration>().TelemetryInitializers.Add(recorder);
            string[] headers = null;
            using IHost source = await DocumentDownloaderTests.StartAsync(context =>
            {
                headers = context.Request.Headers.Keys.ToArray();

                return context.Response.Body.WriteAsync(SampleFiles.Png).AsTask();
            });
            string url = string.Concat(DocumentDownloaderTests.GetAddress(source), "/label.png?token=secret");
            await this.PostAsync("documents", NewDocument("wine", "w1", url), HttpStatusCode.Created);

            CollectionAssert.AreEquivalent(new[] { "Host", "User-Agent" }, headers);
            Assert.IsTrue(recorder.Items.OfType<RequestTelemetry>().Any());
            Assert.IsFalse(recorder.Items.OfType<DependencyTelemetry>().Any(dependency => dependency.Data.Contains("label.png")));
        }

        [TestMethod]
        [Timeout(15000)]
        public async Task DownloadTimeIsLimited()
        {
            await this.server.DisposeAsync();
            FakeTimeProvider time = new FakeTimeProvider();
            this.downloads.IsStalled = true;
            await this.StartAsync(this.downloads, time);
            Task<JsonElement> failure = this.AssertFailsAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.BadRequest, "download_failed", "url");
            await this.downloads.Started.Task;

            time.Advance(DocumentQuota.DownloadTimeout - TimeSpan.FromSeconds(1));
            Assert.IsFalse(this.downloads.Canceled.Task.IsCompleted);
            time.Advance(TimeSpan.FromSeconds(1));
            await failure;
        }

        [TestMethod]
        [Timeout(15000)]
        [DataRow("documents")]
        [DataRow("batch")]
        public async Task DownloadStopsWithTheRequest(string query)
        {
            this.downloads.IsStalled = true;
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            JsonObject document = NewDocument("wine", "w1", Url);
            StringContent content = new StringContent((query == "batch" ? Batch(Create(document)) : document).ToJsonString(), Encoding.UTF8, "application/json");
            Task<HttpResponseMessage> response = this.server.SendAsync(HttpMethod.Post, string.Concat("v2/cellar/", query), Account, PloudAccess.Write, content: content, cancellationToken: cancellation.Token);
            await this.downloads.Started.Task;
            cancellation.Cancel();

            await this.downloads.Canceled.Task;
            await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => response);
        }

        [TestMethod]
        public async Task DownloadedTypeCanBeMissing()
        {
            this.downloads.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(SampleFiles.Png) };
            Assert.AreEqual("image/png", Data(await this.PostAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.Created), "document").GetProperty("contentType").GetString());

            this.downloads.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(SampleFiles.Text) };
            await this.AssertFailsAsync("documents", NewDocument("wine", "w1", Url), HttpStatusCode.BadRequest, "invalid_parameter", "contentType");
        }

        [TestMethod]
        public async Task LargeBodiesAreForDocumentsOnly()
        {
            byte[] file = PaddedPng(CellarBody.MaxLength * 2);
            JsonElement changes = await this.PostAsync("batch", Batch(Create(NewDocument("wine", "w1", file: file), FirstIdentifier)));

            CollectionAssert.AreEqual(new[] { string.Concat("document/", FirstIdentifier) }, Saved(changes));
            Assert.AreEqual(file.Length, this.Load<Document>(FirstIdentifier).Length);
            await this.AssertFailsAsync("batch", Batch(Create(NewDocument("wine", "w1", file: PaddedPng(DocumentQuota.MaxLength + CellarBody.MaxLength)))), HttpStatusCode.RequestEntityTooLarge, "body_too_large", null);
            await this.AssertFailsAsync("wines", new JsonObject { ["name"] = new string('a', CellarBody.MaxLength) }, HttpStatusCode.RequestEntityTooLarge, "body_too_large", null);
        }

        [TestMethod]
        public async Task NothingIsDownloadedWithoutACellar()
        {
            File.Delete(this.path);
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Post, "documents", NewDocument("wine", "w1", Url));

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual("cellar_not_found", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
            Assert.AreEqual(0, this.downloads.Urls.Count);
        }

        [TestMethod]
        public async Task IdentifierIsUsedOnce()
        {
            JsonObject body = NewDocument("wine", "w1");
            body["id"] = FirstIdentifier;
            await this.PostAsync("documents", body, HttpStatusCode.Created);
            await this.AssertFailsAsync("documents", body, HttpStatusCode.Conflict, "identifier_used", null);
            await this.DeleteAsync("documents", FirstIdentifier);
            await this.AssertFailsAsync("documents", body, HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task DeletedDocumentIsUnlinked()
        {
            this.Save<Wine>("w1", "Château Margaux", wine =>
            {
                (wine.Image, wine.ImageWidth, wine.ImageHeight) = ("png", 10, 20);
                (wine.CoverImage, wine.CoverImageWidth, wine.CoverImageHeight) = ("png", 30, 40);
            });
            this.Save<Wine>("w2", "Autre", wine => (wine.Image, wine.CoverImage) = ("html", "png"));
            this.Save<TastingNotes>("t1", "Note", notes => (notes.Image, notes.ImageWidth, notes.ImageHeight) = ("png", 10, 20));
            JsonElement changes = await this.DeleteAsync("documents", "png");

            CollectionAssert.AreEqual(new[] { "document/png" }, Deleted(changes));
            CollectionAssert.AreEquivalent(new[] { "wine/w1", "wine/w2", "tastingNote/t1" }, Saved(changes));
            Assert.IsNull(this.Load<Document>("png"));
            Wine first = this.Load<Wine>("w1");
            Assert.AreEqual(("empty", 0, 0), (first.Image, first.ImageWidth, first.ImageHeight));
            Assert.AreEqual((null, 0, 0), (first.CoverImage, first.CoverImageWidth, first.CoverImageHeight));
            Wine second = this.Load<Wine>("w2");
            Assert.AreEqual(("html", null), (second.Image, second.CoverImage));
            TastingNotes notes = this.Load<TastingNotes>("t1");
            Assert.AreEqual(("svg", 0, 0), (notes.Image, notes.ImageWidth, notes.ImageHeight));
            Assert.AreEqual(1, this.CountDeletedObjects("png"));
        }

        [TestMethod]
        public async Task DeletedParentUnlinksItsDocuments()
        {
            this.Save<Wine>("w2", "Autre", wine => (wine.Image, wine.CoverImage) = ("png", "svg"));
            JsonElement changes = await this.DeleteAsync("wines", "w1");

            CollectionAssert.AreEqual(new[] { "wine/w2" }, Saved(changes).Where(key => key.StartsWith("wine/")).ToArray());
            CollectionAssert.Contains(Deleted(changes), "document/png");
            Wine wine = this.Load<Wine>("w2");
            Assert.AreEqual((null, null), (wine.Image, wine.CoverImage));
        }

        [TestMethod]
        public async Task DeletedFolderTakesItsDocumentsAway()
        {
            this.Save<Document>("folder", "folder", document => (document.Parent, document.ParentType, document.Type) = ("child", (int)PloudObjectType.Document, 12));
            this.Save<Document>("child", "child", document => (document.Parent, document.ParentType) = ("folder", (int)PloudObjectType.Document));
            this.Save<Document>("other", "other", document => (document.Parent, document.ParentType) = ("folder", (int)PloudObjectType.Wine));
            this.Save<Wine>("w2", "Autre", wine => wine.Image = "child");
            JsonElement changes = await this.DeleteAsync("documents", "folder");

            CollectionAssert.AreEquivalent(new[] { "document/folder", "document/child" }, Deleted(changes));
            Assert.IsNull(this.Load<Wine>("w2").Image);
            Assert.IsNotNull(this.Load<Document>("other"));
        }

        [TestMethod]
        public async Task DeletedParentTakesItsFoldersAway()
        {
            this.Save<Document>("folder", "folder", document => (document.Parent, document.ParentType, document.Type) = ("w1", (int)PloudObjectType.Wine, 12));
            this.Save<Document>("subfolder", "subfolder", document => (document.Parent, document.ParentType, document.Type) = ("folder", (int)PloudObjectType.Document, 12));
            this.Save<Document>("child", "child", document => (document.Parent, document.ParentType) = ("subfolder", (int)PloudObjectType.Document));
            this.Save<Wine>("w2", "Autre", wine => wine.Image = "child");
            JsonElement changes = await this.DeleteAsync("wines", "w1");

            CollectionAssert.IsSubsetOf(new[] { "document/folder", "document/subfolder", "document/child" }, Deleted(changes));
            CollectionAssert.Contains(Saved(changes), "wine/w2");
            Assert.IsNull(this.Load<Wine>("w2").Image);
            Assert.IsNull(this.Load<Document>("child"));
            Assert.AreEqual(1, this.CountDeletedObjects("child"));
        }

        [TestMethod]
        [DataRow("alter table wine drop column coverimage")]
        [DataRow("alter table tastingnotes drop column image")]
        public async Task OldCellarsCanDeleteDocuments(string sql)
        {
            this.Execute(sql);

            CollectionAssert.AreEqual(new[] { "document/png" }, Deleted(await this.DeleteAsync("documents", "png")));
            Assert.AreEqual("empty", this.Load<Wine>("w1").Image);
        }

        [TestMethod]
        public async Task DeletionNeedsTheCurrentTimestamp()
        {
            foreach ((string query, HttpStatusCode statusCode, string error) in new[]
            {
                ("documents/png", HttpStatusCode.BadRequest, "invalid_parameter"),
                ("documents/png?timestamp=1", HttpStatusCode.Conflict, "object_changed"),
                ("documents/unknown?timestamp=1", HttpStatusCode.NotFound, "object_not_found")
            })
            {
                HttpResponseMessage response = await this.SendAsync(HttpMethod.Delete, query, null);

                Assert.AreEqual(statusCode, response.StatusCode);
                Assert.AreEqual(error, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
            }

            Assert.IsNotNull(this.Load<Document>("png"));
        }

        [TestMethod]
        public async Task BatchReplacesTheImageOfAWine()
        {
            JsonObject image = NewDocument("wine", "w1");
            image["usage"] = "image";
            JsonObject cover = NewDocument("wine", "w1", Url);
            cover["usage"] = "coverImage";
            long wineTimestamp = await this.GetTimestampAsync("wines/w1");
            JsonElement changes = await this.PostAsync("batch", Batch(
                Create(image, FirstIdentifier),
                new JsonObject { ["action"] = "delete", ["type"] = "document", ["id"] = "png", ["timestamp"] = await this.GetTimestampAsync("documents/png") },
                Create(cover, SecondIdentifier),
                new JsonObject { ["action"] = "update", ["type"] = "wine", ["id"] = "w1", ["timestamp"] = wineTimestamp, ["data"] = new JsonObject { ["note"] = 80 } }));
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual((FirstIdentifier, SecondIdentifier, 80), (wine.Image, wine.CoverImage, wine.Note));
            CollectionAssert.AreEqual(new[] { "document/png" }, Deleted(changes));
            CollectionAssert.AreEquivalent(new[] { "wine/w1", string.Concat("document/", FirstIdentifier), string.Concat("document/", SecondIdentifier) }, Saved(changes));
        }

        [TestMethod]
        public async Task BatchCreatesAWineWithItsImage()
        {
            JsonObject body = NewDocument("wine", FirstIdentifier);
            body["usage"] = "image";
            JsonElement changes = await this.PostAsync("batch", Batch(
                new JsonObject { ["action"] = "create", ["type"] = "wine", ["id"] = FirstIdentifier, ["data"] = new JsonObject { ["name"] = "Nouveau" } },
                Create(body, SecondIdentifier)));
            JsonElement wine = Data(changes, "wine");

            Assert.AreEqual(SecondIdentifier, wine.GetProperty("image").GetProperty("id").GetString());
            Assert.AreEqual(SecondIdentifier, wine.GetProperty("documents")[0].GetProperty("id").GetString());
        }

        [TestMethod]
        public async Task FailedBatchWritesNothing()
        {
            JsonObject invalid = NewDocument("wine", "unknown");
            JsonElement result = await this.AssertFailsAsync("batch", Batch(Create(NewDocument("wine", "w1")), Create(invalid)), HttpStatusCode.BadRequest, "invalid_parameter", "data.parent.id");
            Assert.AreEqual(1, result.GetProperty("operation").GetInt32());

            this.downloads.Respond = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
            result = await this.AssertFailsAsync("batch", Batch(Create(NewDocument("wine", "w1")), Create(NewDocument("wine", "w1", Url))), HttpStatusCode.BadRequest, "download_failed", "data.url");
            Assert.AreEqual(1, result.GetProperty("operation").GetInt32());

            JsonObject update = new JsonObject { ["action"] = "update", ["type"] = "document", ["id"] = "png", ["timestamp"] = 1, ["data"] = new JsonObject { ["name"] = "x" } };
            result = await this.AssertFailsAsync("batch", Batch(Create(NewDocument("wine", "w1")), update), HttpStatusCode.MethodNotAllowed, "type_not_editable", null);
            Assert.AreEqual(1, result.GetProperty("operation").GetInt32());
        }

        private static readonly JsonSerializerOptions Unescaped = new JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static JsonObject NewDocument(string type, string identifier, string url = null, byte[] file = null)
        {
            JsonObject body = new JsonObject
            {
                ["name"] = "Étiquette",
                ["parent"] = new JsonObject { ["type"] = type, ["id"] = identifier }
            };

            if (url == null)
            {
                body["content"] = Convert.ToBase64String(file ?? SampleFiles.Png);
            }
            else
            {
                body["url"] = url;
            }

            return body;
        }

        private static Task<DocumentContent> ConvertAsync(byte[] data)
        {
            return ImageConverter.FitAsync(DocumentContent.Create(data, null), CancellationToken.None);
        }

        private static byte[] NewLargePng(int width, int height, bool hasAlpha)
        {
            using MemoryStream data = new MemoryStream();
            using (ZLibStream compression = new ZLibStream(data, CompressionLevel.Fastest, true))
            {
                byte[] line = new byte[1 + width * (hasAlpha ? 4 : 3)];

                for (int index = 0; index < height; index++)
                {
                    compression.Write(line);
                }
            }

            byte[] header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header, width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
            header[8] = 8;
            header[9] = (byte)(hasAlpha ? 6 : 2);

            return Convert.FromHexString("89504E470D0A1A0A").Concat(NewChunk("IHDR", header)).Concat(NewChunk("IDAT", data.ToArray())).Concat(NewChunk("IEND", Array.Empty<byte>())).ToArray();
        }

        private static byte[] NewChunk(string type, byte[] data)
        {
            byte[] content = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            byte[] length = new byte[4];
            byte[] checksum = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            BinaryPrimitives.WriteUInt32BigEndian(checksum, GetChecksum(content));

            return length.Concat(content).Concat(checksum).ToArray();
        }

        private static uint GetChecksum(byte[] data)
        {
            uint checksum = uint.MaxValue;

            foreach (byte value in data)
            {
                checksum ^= value;

                for (int bit = 0; bit < 8; bit++)
                {
                    checksum = (checksum & 1) == 1 ? (checksum >> 1) ^ 0xEDB88320 : checksum >> 1;
                }
            }

            return ~checksum;
        }

        private static byte[] NewImage(MagickFormat format, int width, int height, Action<MagickImage> initialize = null, MagickColor color = null)
        {
            using MagickImage image = new MagickImage(color ?? MagickColors.Red, (uint)width, (uint)height);
            initialize?.Invoke(image);

            return image.ToByteArray(format);
        }

        private static JsonObject NewFields()
        {
            JsonObject body = NewDocument("wine", "w1");
            body.Remove("content");

            return body;
        }

        private static (string Name, HttpContent Content) DataPart(JsonObject body)
        {
            return ("data", new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"));
        }

        private static (string Name, HttpContent Content) FilePart(byte[] data, string contentType)
        {
            ByteArrayContent content = new ByteArrayContent(data);
            content.Headers.ContentType = contentType == null ? null : MediaTypeHeaderValue.Parse(contentType);

            return ("file", content);
        }

        private static MultipartFormDataContent Form(params (string Name, HttpContent Content)[] parts)
        {
            MultipartFormDataContent form = new MultipartFormDataContent();

            foreach ((string name, HttpContent content) in parts)
            {
                content.Headers.ContentDisposition = name == null ? null : new ContentDispositionHeaderValue("form-data")
                {
                    Name = string.Concat("\"", name, "\""),
                    FileName = name == "file" ? "\"label.png\"" : null
                };
                ((MultipartContent)form).Add(content);
            }

            return form;
        }

        private static JsonObject Create(JsonObject data, string identifier = null)
        {
            JsonObject operation = new JsonObject { ["action"] = "create", ["type"] = "document", ["data"] = data };

            if (identifier != null)
            {
                operation["id"] = identifier;
            }

            return operation;
        }

        private static JsonObject Batch(params JsonNode[] operations)
        {
            return new JsonObject { ["operations"] = new JsonArray(operations) };
        }

        private static byte[] PaddedPng(int length)
        {
            byte[] data = new byte[length];
            SampleFiles.Png.CopyTo(data, 0);

            return data;
        }

        private static HttpResponseMessage Respond(byte[] data, string contentType, bool hasLength = true)
        {
            HttpContent content = hasLength ? new ByteArrayContent(data) : new StreamContent(new UnknownLengthStream(data));
            content.Headers.ContentType = new MediaTypeHeaderValue(contentType);

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        private static JsonElement Data(JsonElement changes, string type)
        {
            return changes.GetProperty("saved").EnumerateArray().Single(item => item.GetProperty("type").GetString() == type).GetProperty("data");
        }

        private static string[] Saved(JsonElement changes)
        {
            return changes.GetProperty("saved").EnumerateArray().Select(item => $"{item.GetProperty("type")}/{item.GetProperty("data").GetProperty("id")}").ToArray();
        }

        private static string[] Deleted(JsonElement changes)
        {
            return changes.GetProperty("deleted").EnumerateArray().Select(item => $"{item.GetProperty("type")}/{item.GetProperty("id")}").ToArray();
        }

        private async Task StartAsync(HttpMessageHandler handler, TimeProvider timeProvider = null)
        {
            this.server = new CellarTestServer();
            await this.server.StartAsync(timeProvider: timeProvider, downloads: handler);
            this.server.Ploc.Respond(NotificationPath, 200);
            this.path = this.server.GetCellarPath(Account);
            File.Copy(template, this.path);
        }

        private T Load<T>(string identifier) where T : PloudObject
        {
            return new Cellar(this.path).Get<T>(identifier);
        }

        private void Save<T>(string identifier, string name, Action<T> initialize) where T : PloudObject
        {
            CellarFixture.Save(new Cellar(this.path), identifier, name, initialize);
        }

        private long CountDeletedObjects(string identifier)
        {
            return (long)this.Execute($"select count(*) from ploud where id = '{identifier}' and type = {(int)PloudObjectType.Document}");
        }

        private object Execute(string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;

            return command.ExecuteScalar();
        }

        private string Dump()
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            StringBuilder dump = new StringBuilder();

            foreach (string table in new[] { "wine", "tastingnotes", "document", "ploud" })
            {
                using SQLiteCommand command = connection.CreateCommand();
                command.CommandText = $"select id, tp from {table} order by id";
                using SQLiteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    dump.AppendLine($"{table}|{reader.GetValue(0)}|{reader.GetValue(1)}");
                }
            }

            return dump.ToString();
        }

        private Task<HttpResponseMessage> SendAsync(HttpMethod method, string query, JsonObject body, string access = PloudAccess.Write)
        {
            StringContent content = body == null ? null : new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

            return this.server.SendAsync(method, string.Concat("v2/cellar/", query), Account, access, content: content);
        }

        private async Task<JsonElement> PostAsync(string query, JsonObject body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Post, query, body);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);

            return JsonElement.Parse(content);
        }

        private async Task<JsonElement> PostFormAsync(HttpStatusCode statusCode, params (string Name, HttpContent Content)[] parts)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/documents", Account, PloudAccess.Write, content: Form(parts));
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);

            return JsonElement.Parse(content);
        }

        private async Task AssertFormFailsAsync(HttpContent form, HttpStatusCode statusCode, string error, string parameter, string query = "documents")
        {
            string before = this.Dump();
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, string.Concat("v2/cellar/", query), Account, PloudAccess.Write, content: form);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);
            JsonElement result = JsonElement.Parse(content);

            Assert.AreEqual(error, result.GetProperty("error").GetString());
            Assert.AreEqual(parameter, result.TryGetProperty("parameter", out JsonElement value) ? value.GetString() : null);
            Assert.AreEqual(before, this.Dump());
        }

        private async Task<JsonObject> DeletionAsync(string identifier)
        {
            return new JsonObject { ["action"] = "delete", ["type"] = "document", ["id"] = identifier, ["timestamp"] = await this.GetTimestampAsync(string.Concat("documents/", identifier)) };
        }

        private async Task<JsonElement> DeleteAsync(string type, string identifier)
        {
            string query = string.Concat(type, "/", identifier);
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Delete, $"{query}?timestamp={await this.GetTimestampAsync(query)}", null);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, content);

            return JsonElement.Parse(content);
        }

        private async Task<JsonElement> AssertFailsAsync(string query, JsonObject body, HttpStatusCode statusCode, string error, string parameter)
        {
            string before = this.Dump();
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Post, query, body);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);
            JsonElement result = JsonElement.Parse(content);

            Assert.AreEqual(error, result.GetProperty("error").GetString());
            Assert.AreEqual(parameter, result.TryGetProperty("parameter", out JsonElement value) ? value.GetString() : null);
            Assert.AreEqual(before, this.Dump());

            return result;
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, query, null, PloudAccess.Read);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, query);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private async Task<byte[]> GetContentAsync(string identifier)
        {
            return await (await this.SendAsync(HttpMethod.Get, $"documents/{identifier}/content", null, PloudAccess.Read)).Content.ReadAsByteArrayAsync();
        }

        private async Task<long> GetTimestampAsync(string query)
        {
            return (await this.GetAsync(query)).GetProperty("timestamp").GetInt64();
        }

        private sealed class TelemetryRecorder : ITelemetryInitializer
        {
            public ConcurrentQueue<ITelemetry> Items { get; } = new ConcurrentQueue<ITelemetry>();

            public void Initialize(ITelemetry telemetry)
            {
                this.Items.Enqueue(telemetry);
            }
        }

        private sealed class CountingStream : Stream
        {
            private const long MaxCount = 4L * DocumentQuota.MaxLength;

            public long Count { get; private set; }

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                int length = (int)Math.Min(count, MaxCount - this.Count);
                this.Count += length;

                return length;
            }

            public override void Flush()
            {
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        private sealed class UnknownLengthStream : MemoryStream
        {
            public UnknownLengthStream(byte[] data)
                : base(data)
            {
            }

            public override bool CanSeek => false;
        }
    }
}
