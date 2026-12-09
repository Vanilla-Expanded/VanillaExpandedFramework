using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.Grammar;

namespace VEF.Monsters
{
    public static class MonsterNameUtility
    {
        public static void EnsureName(CompMonsterWithAttributes comp)
        {
            if (comp.hasGeneratedName || comp.parent is not Pawn pawn || !comp.Props.useProceduralDescription)
            {
                return;
            }

            string forcedLabel = comp.attributes.FirstOrDefault(attribute => attribute != null && !attribute.forceLabel.NullOrEmpty())?.forceLabel ?? comp.Props.forcedBodyAttribute?.forceLabel;
            pawn.Name = new NameSingle(forcedLabel.NullOrEmpty() ? GenerateName(comp) : forcedLabel);
            comp.hasGeneratedName = true;
        }

        public static string GenerateName(CompMonsterWithAttributes comp)
        {
            List<MonsterAttributeDef> attributes = comp.attributes.Append(comp.Props.forcedBodyAttribute).Where(attribute => attribute != null).Distinct().ToList();

            List<MonsterAttributeDef> prefixSources = attributes.Where(attribute => HasSymbols(attribute.symbolPacks?.prefixSymbols)).ToList();
            List<MonsterAttributeDef> suffixSources = attributes.Where(attribute => HasSymbols(attribute.symbolPacks?.suffixSymbols)).ToList();

            List<MonsterAttributeDef> mixedPrefixSources = prefixSources.Where(prefix => suffixSources.Any(suffix => suffix != prefix)).ToList();
            MonsterAttributeDef prefixSource = (mixedPrefixSources.Count > 0 ? mixedPrefixSources : prefixSources).RandomElementWithFallback();
            List<MonsterAttributeDef> mixedSuffixSources = suffixSources.Where(suffix => suffix != prefixSource).ToList();
            MonsterAttributeDef suffixSource = (mixedSuffixSources.Count > 0 ? mixedSuffixSources : suffixSources).RandomElementWithFallback();

            GrammarRequest request = new GrammarRequest();
            request.Includes.Add(comp.Props.nameMaker != null ? comp.Props.nameMaker : InternalDefOf.VQEMH_MonsterName);
            AddRules(request.Rules, "monster_prefix", prefixSource?.symbolPacks.prefixSymbols);
            AddRules(request.Rules, "monster_suffix", suffixSource?.symbolPacks.suffixSymbols, isSuffix: true);

            return GrammarResolver.Resolve("r_name", request);
        }

        private static bool HasSymbols(List<string> symbols)
        {
            return symbols != null && symbols.Any(symbol => !string.IsNullOrWhiteSpace(symbol));
        }

        private static void AddRules(List<Rule> rules, string keyword, List<string> symbols, bool isSuffix = false)
        {
            if (symbols == null)
            {
                return;
            }

            foreach (string symbol in symbols.Where(symbol => !string.IsNullOrWhiteSpace(symbol)).Select(symbol => symbol.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                rules.Add(new Rule_String(keyword, isSuffix ? symbol.UncapitalizeFirst() : symbol));
            }
        }
    }
}
