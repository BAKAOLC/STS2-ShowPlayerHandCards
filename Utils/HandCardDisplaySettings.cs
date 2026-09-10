using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Models;
using STS2ShowPlayerHandCards.Data;
using STS2ShowPlayerHandCards.Data.Models;

namespace STS2ShowPlayerHandCards.Utils
{
    internal static class HandCardDisplaySettings
    {
        public static float GetMiniCardScale()
        {
            return LayoutSettingsSnapshot.Current.MiniCardScale;
        }

        public static Vector2 GetScaledCardSize()
        {
            return LayoutSettingsSnapshot.Current.ScaledCardSize;
        }

        public static float GetCardSpacing()
        {
            return LayoutSettingsSnapshot.Current.CardSpacing;
        }

        public static void SetSlotPosition(int slotIndex, Vector2 position)
        {
            ModDataStore.Modify<ModSettings>(ModDataStore.SettingsKey, settings =>
            {
                var entry = settings.SlotOffsets.FirstOrDefault(item => item.SlotIndex == slotIndex);
                if (entry == null)
                {
                    settings.SlotOffsets.Add(new()
                    {
                        SlotIndex = slotIndex,
                        OffsetX = position.X,
                        OffsetY = position.Y,
                    });
                    return;
                }

                entry.OffsetX = position.X;
                entry.OffsetY = position.Y;
            });
            ModDataStore.Save(ModDataStore.SettingsKey);
            LayoutSettingsSnapshot.Invalidate();
        }

        public static void ClearSlotOffsets()
        {
            ModDataStore.Modify<ModSettings>(ModDataStore.SettingsKey, settings => settings.SlotOffsets.Clear());
            ModDataStore.Save(ModDataStore.SettingsKey);
            LayoutSettingsSnapshot.Invalidate();
        }

        public static bool TryGetHighlightColor(CardModel card, out Color color)
        {
            return HighlightEvaluator.TryGet(card, out color);
        }

        public static RuleValidationResult ValidateRule(HighlightRuleEntry rule)
        {
            return rule.MatchMode switch
            {
                HighlightMatchMode.Regex => ValidateRegex(rule.Pattern),
                HighlightMatchMode.Template => ValidateCardTemplate(rule),
                _ => string.IsNullOrWhiteSpace(rule.Pattern)
                    ? RuleValidationResult.Invalid("rule.validation.pattern_required")
                    : RuleValidationResult.Valid(),
            };
        }

        public static Color GetRuleColor(string? colorHex)
        {
            return TryParseHexColor(colorHex, out var parsed) ? parsed : GetDefaultHighlightColor();
        }

        public static Color GetDefaultHighlightColor()
        {
            return TryParseHexColor(GetSettings().HighlightColorHex, out var parsed)
                ? parsed
                : new(1f, 215f / 255f, 64f / 255f);
        }

        private static RuleValidationResult ValidateRegex(string pattern)
        {
            if (string.IsNullOrWhiteSpace(pattern))
                return RuleValidationResult.Invalid("rule.validation.pattern_required");
            try
            {
                _ = Regex.Match(string.Empty, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                return RuleValidationResult.Valid();
            }
            catch (ArgumentException ex)
            {
                return RuleValidationResult.Invalid("rule.validation.regex_invalid", ex.Message);
            }
        }

        private static RuleValidationResult ValidateCardTemplate(HighlightRuleEntry rule)
        {
            var hasCondition = rule.Keywords.Count > 0 || rule.Types.Count > 0 || rule.Rarities.Count > 0 ||
                               rule.TargetTypes.Count > 0 || rule.EffectTerms.Count > 0 ||
                               rule.RequireUpgraded.HasValue || rule.RequirePlayable.HasValue;
            return hasCondition
                ? RuleValidationResult.Valid()
                : RuleValidationResult.Invalid("rule.validation.template_required");
        }

        private static ModSettings GetSettings()
        {
            return ModDataStore.Get<ModSettings>(ModDataStore.SettingsKey);
        }

        private static bool TryParseHexColor(string? text, out Color color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var trimmed = text.Trim();
            if (!trimmed.StartsWith('#'))
                trimmed = $"#{trimmed}";

            var hex = trimmed[1..];
            if (hex.Length is not (3 or 4 or 6 or 8) || hex.Any(c => !Uri.IsHexDigit(c)))
                return false;
            if (hex.Length is 3 or 4)
                hex = string.Concat(hex.Select(c => new string(c, 2)));
            if (hex.Length == 6)
                hex += "FF";

            color = new(
                Convert.ToByte(hex[..2], 16) / 255f,
                Convert.ToByte(hex[2..4], 16) / 255f,
                Convert.ToByte(hex[4..6], 16) / 255f,
                Convert.ToByte(hex[6..8], 16) / 255f);
            return true;
        }
    }

    internal readonly record struct RuleValidationResult(bool IsValid, string LocalizationKey, string? Detail)
    {
        public static RuleValidationResult Valid()
        {
            return new(true, string.Empty, null);
        }

        public static RuleValidationResult Invalid(string localizationKey, string? detail = null)
        {
            return new(false, localizationKey, detail);
        }
    }
}
