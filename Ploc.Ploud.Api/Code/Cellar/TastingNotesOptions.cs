using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesOptions
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Names = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["tsintensity"] = Create(
                ("tsintensity1", "pale", "Pallida|Pale|Pâle|Pálida|Blass"),
                ("tsintensity2", "medium", "Media|Medium|Moyenne|Mittel|Média"),
                ("tsintensity3", "deep", "Intensa|Deep|Intense|Profunda|Intensiv")),
            ["tslimpidity"] = Create(
                ("tslimpidity1", "clear", "Limpida|Clear|Limpide|Límpida|Klar"),
                ("tslimpidity2", "veiled", "Velata|Veiled|Voilé|Velada|Verschleiert"),
                ("tslimpidity3", "hazy", "Sfocata|Hazy|Floue|Borrosa|Unklar|Embaçada"),
                ("tslimpidity4", "cloudy", "Torbida|Cloudy|Trouble|Turbia|Trüb|Turva")),
            ["tsshine"] = Create(
                ("tsshine1", "dull", "Smorta|Dull|Terne|Apagado|Stumpf|Baço"),
                ("tsshine2", "matt", "Opaca|Matt|Mate|Fosco"),
                ("tsshine3", "bright", "Brillante|Bright|Brillant|Brilhante"),
                ("tsshine4", "brilliant", "Splendente|Brilliant|Éclatant|Radiante|Strahlend"),
                ("tsshine5", "crystalClear", "Cristallina|Crystal clear|Cristallin|Cristalino|Kristallklar")),
            ["tsfluidity"] = Create(
                ("tsfluidity1", "viscous", "Viscosa|Viscous|Visqueuse|Zähflüssig"),
                ("tsfluidity2", "oily", "Oleosa|Oily|Grasse|Grasa|Ölig"),
                ("tsfluidity3", "thick", "Densa|Thick|Épaisse|Espesa|Dick|Espessa"),
                ("tsfluidity4", "flowing", "Scorrevole|Flowing|Coulante|Fluyente|Fließend|Fluente"),
                ("tsfluidity5", "fluid", "Fluida|Fluid|Fluide|Flüssig")),
            ["tsfeeling"] = Create(
                ("tsfeeling1", "defect", "Difetto|Defect|Défaut|Defecto|Fehler|Defeito"),
                ("tsfeeling2", "dubious", "Dubbio|Dubious|Douteux|Dudoso|Fragwürdig|Dúbio"),
                ("tsfeeling3", "simple", "Semplice|Simple|Sencillo|Einfach|Simples"),
                ("tsfeeling4", "clean", "Pulito|Clean|Franc|Franco|Sauber"),
                ("tsfeeling5", "complex", "Complesso|Complex|Complexe|Complejo|Komplex|Complexo")),
            ["tsintensityv"] = Create(
                ("tsintensityv1", "closed", "Chiusa|Closed|Fermé|Cerrada|Verschlossen|Fechada"),
                ("tsintensityv2", "discreet", "Discreta|Discreet|Discret|Zurückhaltend"),
                ("tsintensityv3", "aromatic", "Aromatica|Aromatic|Aromatique|Aromática|Aromatisch"),
                ("tsintensityv4", "intense", "Molto intensa|Intense|Intensa|Ausgeprägt")),
            ["tsattaque"] = Create(
                ("tsattaque1", "weak", "Debole|Weak|Faible|Débil|Schwach|Fraco"),
                ("tsattaque2", "broad", "Ampio|Broad|Ample|Amplio|Breit|Amplo"),
                ("tsattaque3", "clean", "Netto|Clean|Franche|Franco|Sauber"),
                ("tsattaque4", "powerful", "Potente|Powerful|Puissante|Poderoso|Kräftig")),
            ["tssugar"] = Create(
                ("tssugar1", "dry", "Secco|Dry|Sec|Seco|Trocken"),
                ("tssugar1b", "offDry", "Abboccato|Off-dry|Demi-Sec|Semiseco|Halbtrocken|Meio-seco"),
                ("tssugar3", "mediumSweet", "Amabile|Medium sweet|Moelleux|Semidulce|Lieblich|Meio-doce"),
                ("tssugar4", "sweet", "Dolce|Sweet|Liquoreux|Dulce|Süß|Doce"),
                ("tssugar2", "soft", "Soft|Doux|Suave")),
            ["tsalcohol"] = Create(
                ("tsalcohol1", "low", "Leggero|Low|Faible|Débil|Schwach|Fraco"),
                ("tsalcohol2", "generous", "Caldo|Generous|Généreux|Generoso|Großzügig"),
                ("tsalcohol3", "rich", "Avvolgente|Rich|Gras|Graso|Füllig|Untuoso"),
                ("tsalcohol4", "hot", "Alcolico|Hot|Échauffant|Ardiente|Hitzig|Caloroso")),
            ["tsacidity"] = Create(
                ("tsacidity1", "flat", "Piatta|Flat|Molle|Blanda|Flach|Flácida"),
                ("tsacidity2", "soft", "Morbida|Soft|Douce|Suave|Mild"),
                ("tsacidity3", "fresh", "Fresca|Fresh|Fraîche|Frisch"),
                ("tsacidity4", "crisp", "Vivace|Crisp|Vive|Viva|Lebendig")),
            ["tstannin"] = Create(
                ("tstannin1", "light", "Leggero|Light|Léger|Ligero|Leicht|Leve"),
                ("tstannin2", "rough", "Ruvido|Rough|Rêche|Áspero|Rau"),
                ("tstannin3", "firm", "Strutturato|Firm|Corsé|Estructurado|Strukturiert|Estruturado"),
                ("tstannin4", "powerful", "Potente|Powerful|Puissant|Kraftvoll|Poderoso")),
            ["tssalty"] = Create(
                ("tssalty1", "absent", "Assente|Missing|Absent|Ausente|fehlend|Absinto"),
                ("tssalty2", "iodized", "Iodato|Iodized|Iodé|Yodado|Jod|Iodo"),
                ("tssalty3", "marine", "Marino|Sea smell|Marin|Meeres Geruch|Ar marinho"),
                ("tssalty4", "seaweed", "Algal|Seaweed smell|Algen Geruch|Algas")),
            ["tspersistence"] = Create(
                ("tspersistence1", "short", "Corta|Short|Courte|Kurz|Curta"),
                ("tspersistence2", "medium", "Media|Medium|Moyenne|Mittel|Média"),
                ("tspersistence3", "long", "Lunga|Long|Longue|Larga|Lang|Longa"),
                ("tspersistence4", "lasting", "Molto lunga|Lasting|Durable|Duradera|Anhaltend|Duradoura"))
        };

        public static string GetName(string field, string value)
        {
            return Names[field].GetValueOrDefault(value.Trim());
        }

        private static IReadOnlyDictionary<string, string> Create(params (string Key, string Name, string Texts)[] options)
        {
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach ((string key, string name, string texts) in options)
            {
                names.Add(key, name);

                foreach (string text in texts.Split('|'))
                {
                    names.Add(text, name);
                }
            }

            return names;
        }
    }
}
