using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesOptions
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Keys = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["tsintensity"] = Create(
                ("tsintensity1", "Pallida|Pale|Pâle|Pálida|Blass"),
                ("tsintensity2", "Media|Medium|Moyenne|Mittel|Média"),
                ("tsintensity3", "Intensa|Deep|Intense|Profunda|Intensiv")),
            ["tslimpidity"] = Create(
                ("tslimpidity1", "Limpida|Clear|Limpide|Límpida|Klar"),
                ("tslimpidity2", "Velata|Veiled|Voilé|Velada|Verschleiert"),
                ("tslimpidity3", "Sfocata|Hazy|Floue|Borrosa|Unklar|Embaçada"),
                ("tslimpidity4", "Torbida|Cloudy|Trouble|Turbia|Trüb|Turva")),
            ["tsshine"] = Create(
                ("tsshine1", "Smorta|Dull|Terne|Apagado|Stumpf|Baço"),
                ("tsshine2", "Opaca|Matt|Mate|Fosco"),
                ("tsshine3", "Brillante|Bright|Brillant|Brilhante"),
                ("tsshine4", "Splendente|Brilliant|Éclatant|Radiante|Strahlend"),
                ("tsshine5", "Cristallina|Crystal clear|Cristallin|Cristalino|Kristallklar")),
            ["tsfluidity"] = Create(
                ("tsfluidity1", "Viscosa|Viscous|Visqueuse|Zähflüssig"),
                ("tsfluidity2", "Oleosa|Oily|Grasse|Grasa|Ölig"),
                ("tsfluidity3", "Densa|Thick|Épaisse|Espesa|Dick|Espessa"),
                ("tsfluidity4", "Scorrevole|Flowing|Coulante|Fluyente|Fließend|Fluente"),
                ("tsfluidity5", "Fluida|Fluid|Fluide|Flüssig")),
            ["tsfeeling"] = Create(
                ("tsfeeling1", "Difetto|Defect|Défaut|Defecto|Fehler|Defeito"),
                ("tsfeeling2", "Dubbio|Dubious|Douteux|Dudoso|Fragwürdig|Dúbio"),
                ("tsfeeling3", "Semplice|Simple|Sencillo|Einfach|Simples"),
                ("tsfeeling4", "Pulito|Clean|Franc|Franco|Sauber"),
                ("tsfeeling5", "Complesso|Complex|Complexe|Complejo|Komplex|Complexo")),
            ["tsintensityv"] = Create(
                ("tsintensityv1", "Chiusa|Closed|Fermé|Cerrada|Verschlossen|Fechada"),
                ("tsintensityv2", "Discreta|Discreet|Discret|Zurückhaltend"),
                ("tsintensityv3", "Aromatica|Aromatic|Aromatique|Aromática|Aromatisch"),
                ("tsintensityv4", "Molto intensa|Intense|Intensa|Ausgeprägt")),
            ["tsattaque"] = Create(
                ("tsattaque1", "Debole|Weak|Faible|Débil|Schwach|Fraco"),
                ("tsattaque2", "Ampio|Broad|Ample|Amplio|Breit|Amplo"),
                ("tsattaque3", "Netto|Clean|Franche|Franco|Sauber"),
                ("tsattaque4", "Potente|Powerful|Puissante|Poderoso|Kräftig")),
            ["tssugar"] = Create(
                ("tssugar1", "Secco|Dry|Sec|Seco|Trocken"),
                ("tssugar1b", "Abboccato|Off-dry|Demi-Sec|Semiseco|Halbtrocken|Meio-seco"),
                ("tssugar3", "Amabile|Medium sweet|Moelleux|Semidulce|Lieblich|Meio-doce"),
                ("tssugar4", "Dolce|Sweet|Liquoreux|Dulce|Süß|Doce"),
                ("tssugar2", "Soft|Doux|Suave")),
            ["tsalcohol"] = Create(
                ("tsalcohol1", "Leggero|Low|Faible|Débil|Schwach|Fraco"),
                ("tsalcohol2", "Caldo|Generous|Généreux|Generoso|Großzügig"),
                ("tsalcohol3", "Avvolgente|Rich|Gras|Graso|Füllig|Untuoso"),
                ("tsalcohol4", "Alcolico|Hot|Échauffant|Ardiente|Hitzig|Caloroso")),
            ["tsacidity"] = Create(
                ("tsacidity1", "Piatta|Flat|Molle|Blanda|Flach|Flácida"),
                ("tsacidity2", "Morbida|Soft|Douce|Suave|Mild"),
                ("tsacidity3", "Fresca|Fresh|Fraîche|Frisch"),
                ("tsacidity4", "Vivace|Crisp|Vive|Viva|Lebendig")),
            ["tstannin"] = Create(
                ("tstannin1", "Leggero|Light|Léger|Ligero|Leicht|Leve"),
                ("tstannin2", "Ruvido|Rough|Rêche|Áspero|Rau"),
                ("tstannin3", "Strutturato|Firm|Corsé|Estructurado|Strukturiert|Estruturado"),
                ("tstannin4", "Potente|Powerful|Puissant|Kraftvoll|Poderoso")),
            ["tssalty"] = Create(
                ("tssalty1", "Assente|Missing|Absent|Ausente|fehlend|Absinto"),
                ("tssalty2", "Iodato|Iodized|Iodé|Yodado|Jod|Iodo"),
                ("tssalty3", "Marino|Sea smell|Marin|Meeres Geruch|Ar marinho"),
                ("tssalty4", "Algal|Seaweed smell|Algen Geruch|Algas")),
            ["tspersistence"] = Create(
                ("tspersistence1", "Corta|Short|Courte|Kurz|Curta"),
                ("tspersistence2", "Media|Medium|Moyenne|Mittel|Média"),
                ("tspersistence3", "Lunga|Long|Longue|Larga|Lang|Longa"),
                ("tspersistence4", "Molto lunga|Lasting|Durable|Duradera|Anhaltend|Duradoura"))
        };

        public static bool IsKey(string key)
        {
            return key != null && Keys.Values.Any(options => options.TryGetValue(key, out string value) && value == key);
        }

        public static string FindKey(string field, string value)
        {
            return field != null && Keys.TryGetValue(field, out IReadOnlyDictionary<string, string> options) ? options.GetValueOrDefault(value.Trim()) : null;
        }

        private static IReadOnlyDictionary<string, string> Create(params (string Key, string Texts)[] options)
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach ((string key, string texts) in options)
            {
                keys.Add(key, key);

                foreach (string text in texts.Split('|'))
                {
                    keys.Add(text, key);
                }
            }

            return keys;
        }
    }
}
