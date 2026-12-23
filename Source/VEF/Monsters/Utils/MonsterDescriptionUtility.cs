using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Verse;
using Verse.Grammar;

namespace VEF.Monsters
{
    public static class MonsterDescriptionUtility
    {
        public const int FormatVersion = 4;

        private const int TraitSummaryThreshold = 7;

        private static readonly string[] SentenceForms =
        {
            "AttributeScientific", "AttributeWitness", "AttributeState",
            "AttributeCapability", "AttributeStandalone"
        };

        public static string GenerateDescription(CompMonsterWithAttributes comp)
        {
            Pawn pawn = comp.parent as Pawn ?? (comp.parent as Corpse)?.InnerPawn;
            string name = pawn?.Name?.ToStringShort ?? comp.parent.LabelNoCount;
            return GenerateDescription(comp.Props, comp.attributes ?? [], name);
        }

        public static string GenerateDescription(CompProperties_MonsterWithAttributes props, List<MonsterAttributeDef> monsterAttributes, string name)
        {
            var attributes = monsterAttributes.Append(props.forcedBodyAttribute).Where(attribute => attribute is not null)
                .Distinct().OrderBy(attribute => attribute.uiOrder).ToList();

            var forcedDescriptions = attributes.Where(attribute => attribute != props.forcedBodyAttribute && !string.IsNullOrWhiteSpace(attribute.forceDescription)).ToList();
            if (forcedDescriptions.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(props.forcedBodyAttribute?.forceDescription))
                {
                    forcedDescriptions.Add(props.forcedBodyAttribute);
                }
                return string.Join("\n\n", forcedDescriptions.Select(attribute => attribute.forceDescription.Trim()));
            }

            var observations = props.descriptionMaker_Observations ?? InternalDefOf.VQEMH_MonsterDescription_Observations;
            GrammarRequest description = CreateRequest(name);
            description.Includes.Add(props.descriptionMaker ?? InternalDefOf.VQEMH_MonsterDescription);
            description.Constants["HasAttributes"] = attributes.Count > 0 ? "true" : "false";

            string opening = string.Empty;
            List<string> sentences = new List<string>();
            List<MonsterAttributeDef> remaining = new List<MonsterAttributeDef>(attributes);
            HashSet<string> usedForms = new HashSet<string>(StringComparer.Ordinal);

            if (remaining.Count > 0)
            {
                var body = remaining.FirstOrDefault(attribute => attribute == props.forcedBodyAttribute) ?? remaining.FirstOrDefault(attribute => attribute.category == InternalDefOf.VQEMH_Body) ?? remaining[0];
                remaining.Remove(body);

                MonsterAttributeDef adjectiveAttribute = null;
                if (remaining.Count > 0 && Rand.Chance(0.75f))
                {
                    adjectiveAttribute = remaining.Where(attribute => Words(attribute.symbolPacks?.adjectives).Count > 0).RandomElementWithFallback();
                }

                GrammarRequest first = CreateAttributeRequest(body, name, observations);
                first.Constants["HasAdjective"] = adjectiveAttribute != null ? "true" : "false";
                if (adjectiveAttribute != null)
                {
                    first.Rules.Add(new Rule_String("AttributeAdjective",Words(adjectiveAttribute.symbolPacks.adjectives).RandomElement()));
                    remaining.Remove(adjectiveAttribute);
                }
                first.Constants["SentenceForm"] = ChooseSentenceForm(first, usedForms,allowStandalone: adjectiveAttribute == null);
                opening = GrammarResolver.Resolve("r_opening", first);
            }

            int minimumSummaryTraits = attributes.Count >= TraitSummaryThreshold ? 3 : 0;
            int sentenceLimit = minimumSummaryTraits > 0 ? Rand.RangeInclusive(3, 4) : int.MaxValue;
            while (remaining.Count > minimumSummaryTraits && sentences.Count + 1 < sentenceLimit)
            {
                MonsterAttributeDef attribute = remaining.RandomElement();
                remaining.Remove(attribute);

                GrammarRequest observation = CreateAttributeRequest(attribute, name, observations);
                observation.Constants["SentenceForm"] = ChooseSentenceForm(observation, usedForms);
                sentences.Add(GrammarResolver.Resolve("r_observation", observation));
            }
         
            description.Constants["HasRemainingTraits"] = remaining.Count > 0 ? "true" : "false";
            description.Rules.Add(new Rule_String("OpeningSentence", opening));
            description.Rules.Add(new Rule_String("AttributeSentences", string.Join(" ", sentences)));
            description.Rules.Add(new Rule_String("RemainingTraits",
                JoinList(remaining.Select(ChooseTrait))));
            return Regex.Replace(GrammarResolver.Resolve("r_description", description), @"\s+", " ").Trim();
        }

        private static GrammarRequest CreateRequest(string name)
        {
            GrammarRequest request = new GrammarRequest();
            request.Rules.Add(new Rule_String("MonsterName", name));
            return request;
        }

        private static GrammarRequest CreateAttributeRequest(
            MonsterAttributeDef attribute, string name, RulePackDef observations)
        {
            GrammarRequest request = CreateRequest(name);
            request.Includes.Add(observations);
            if (attribute.symbolPacks?.descriptionRules != null)
            {
                request.IncludesBare.Add(attribute.symbolPacks.descriptionRules);
            }
            request.Rules.Add(new Rule_String("AttributeTrait", ChooseTrait(attribute)));
            return request;
        }

        private static string ChooseTrait(MonsterAttributeDef attribute)
        {
            return Words(attribute.symbolPacks?.traits).RandomElementWithFallback((attribute.label ?? attribute.defName) + " features").TrimEnd('.', '!', '?');
        }

        private static string ChooseSentenceForm(
            GrammarRequest request, HashSet<string> usedForms, bool allowStandalone = true)
        {
            List<string> forms = SentenceForms.Where(form => request.HasRule(form)&& (allowStandalone || form != "AttributeStandalone")).ToList();
            List<string> unusedForms = forms.Where(form => !usedForms.Contains(form)).ToList();
            string chosen = (unusedForms.Count > 0 ? unusedForms : forms).RandomElementWithFallback("Trait");
            usedForms.Add(chosen);
            return chosen;
        }

        private static List<string> Words(List<string> symbols)
        {
            return symbols?.Where(symbol => !string.IsNullOrWhiteSpace(symbol)).Select(symbol => symbol.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? new List<string>();
        }

        private static string JoinList(IEnumerable<string> words)
        {
            List<string> list = words.ToList();
            if (list.Count < 2)
            {
                return list.FirstOrDefault() ?? string.Empty;
            }
            if (list.Count == 2)
            {
                return list[0] + " and " + list[1];
            }
            return string.Join(", ", list.Take(list.Count - 1)) + ", and " + list[list.Count - 1];
        }
    }
}
