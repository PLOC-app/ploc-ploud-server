using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesTemplates
    {
        public const int MaxTemplates = 100;

        public const string Default = "simple";

        private const string FileExtension = ".json";

        private const string TemporaryFileExtension = ".tmp";

        private const string ResourcePrefix = "TastingNotes.Templates.";

        private static readonly IReadOnlyList<TastingNotesTemplate> BuiltInTemplates = new[] { ReadResource(Default), ReadResource("expert") };

        private readonly string cellarPath;
        private readonly string directory;

        public TastingNotesTemplates(string cellarPath)
        {
            this.cellarPath = cellarPath;
            this.directory = Path.GetDirectoryName(cellarPath);
        }

        public static bool IsReserved(string name)
        {
            return CellarEnums.IsKnownTastingNotesTemplate(name);
        }

        public IReadOnlyList<TastingNotesTemplate> GetAll()
        {
            return BuiltInTemplates.Concat(this.GetNames().Select(this.Get).Where(template => template != null)).ToList();
        }

        public TastingNotesTemplate Get(string name)
        {
            if (IsReserved(name))
            {
                return BuiltInTemplates.FirstOrDefault(template => template.Name == name);
            }

            if (!this.IsCustomName(name))
            {
                return null;
            }

            try
            {
                using (FileStream file = File.OpenRead(this.GetPath(name)))
                {
                    return Read(name, file);
                }
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException or JsonException or CellarException)
            {
                return null;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new CellarUnavailableException(exception);
            }
        }

        public async Task CreateAsync(TastingNotesTemplate template)
        {
            string path = this.GetPath(template.Name);

            if (IsReserved(template.Name) || File.Exists(path))
            {
                throw new CellarConflictException(CellarErrors.TemplateExists);
            }

            if (this.GetNames().Count >= MaxTemplates)
            {
                throw new CellarConflictException(CellarErrors.TooManyTemplates);
            }

            string temporaryPath = string.Concat(path, TemporaryFileExtension);

            try
            {
                try
                {
                    await File.WriteAllTextAsync(temporaryPath, template.ToJson());
                    File.Move(temporaryPath, path);
                }
                finally
                {
                    File.Delete(temporaryPath);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new CellarUnavailableException(exception);
            }
        }

        public void Delete(string name)
        {
            if (BuiltInTemplates.Any(template => template.Name == name))
            {
                throw new CellarConflictException(CellarErrors.TemplateReadOnly);
            }

            if (!this.IsCustomName(name) || !File.Exists(this.GetPath(name)))
            {
                throw new CellarNotFoundException(CellarErrors.TemplateNotFound);
            }

            try
            {
                File.Delete(this.GetPath(name));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new CellarUnavailableException(exception);
            }
        }

        private static TastingNotesTemplate ReadResource(string name)
        {
            string resourceName = string.Concat(ResourcePrefix, name);

            using (Stream stream = typeof(TastingNotesTemplates).Assembly.GetManifestResourceStream(resourceName) ?? throw new InvalidOperationException(resourceName))
            {
                return Read(name, stream);
            }
        }

        private static TastingNotesTemplate Read(string name, Stream stream)
        {
            using (JsonDocument document = JsonDocument.Parse(stream, new JsonDocumentOptions { AllowDuplicateProperties = false }))
            {
                return TastingNotesTemplate.Parse(name, document.RootElement);
            }
        }

        private IReadOnlyList<string> GetNames()
        {
            try
            {
                return Directory.EnumerateFiles(this.directory, string.Concat("*", FileExtension))
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(this.IsCustomName)
                    .Order(StringComparer.Ordinal)
                    .ToList();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new CellarUnavailableException(exception);
            }
        }

        private bool IsCustomName(string name)
        {
            return TastingNotesTemplate.IsName(name) && !IsReserved(name) && !string.Equals(this.GetPath(name), this.cellarPath, StringComparison.OrdinalIgnoreCase);
        }

        private string GetPath(string name)
        {
            return Path.Combine(this.directory, string.Concat(name, FileExtension));
        }
    }
}
