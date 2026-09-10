using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;
using STS2ShowPlayerHandCards.Data;
using STS2ShowPlayerHandCards.Data.Models;

namespace STS2ShowPlayerHandCards.Utils
{
    /// <summary>
    ///     Read-only view of layout-relevant settings. Rebuilt on demand when
    ///     the underlying settings change.
    /// </summary>
    internal sealed class LayoutSettingsSnapshot
    {
        private const float BaseMiniCardScale = 0.065f;
        private const float BaseCardSpacing = 1f;
        private const float DefaultSlotSpacing = 80f;
        private static readonly Vector2 DefaultPosition = new(400f, 120f);

        private static LayoutSettingsSnapshot? _current;

        private LayoutSettingsSnapshot(
            float miniCardScale,
            Vector2 scaledCardSize,
            float cardSpacing,
            Dictionary<int, Vector2> slotOffsets)
        {
            MiniCardScale = miniCardScale;
            ScaledCardSize = scaledCardSize;
            CardSpacing = cardSpacing;
            SlotOffsets = slotOffsets;
        }

        public float MiniCardScale { get; }
        public Vector2 ScaledCardSize { get; }
        public float CardSpacing { get; }
        public Dictionary<int, Vector2> SlotOffsets { get; }

        public static LayoutSettingsSnapshot Current => _current ??= Build();

        public static void Invalidate()
        {
            _current = null;
        }

        public Vector2 GetSlotPosition(int slotIndex)
        {
            return SlotOffsets.TryGetValue(slotIndex, out var position)
                ? position
                : DefaultPosition + new Vector2(0f, Math.Max(0, slotIndex) * DefaultSlotSpacing);
        }

        public float GetContentWidth(int count)
        {
            if (count <= 0) return 0f;
            return count * ScaledCardSize.X + (count - 1) * CardSpacing;
        }

        private static LayoutSettingsSnapshot Build()
        {
            var settings = ModDataStore.Get<ModSettings>(ModDataStore.SettingsKey);
            var clampedScale = (float)Math.Clamp(settings.ContentScale,
                ModSettings.MinContentScale, ModSettings.MaxContentScale);

            var miniCardScale = BaseMiniCardScale * clampedScale;
            var scaledCardSize = NCard.defaultSize * miniCardScale;
            var cardSpacing = Mathf.Max(BaseCardSpacing,
                Mathf.Round(BaseCardSpacing * Mathf.Sqrt(clampedScale)));

            var slotOffsets = new Dictionary<int, Vector2>(settings.SlotOffsets.Count);
            foreach (var entry in settings.SlotOffsets)
                slotOffsets[entry.SlotIndex] = new((float)entry.OffsetX, (float)entry.OffsetY);

            return new(
                miniCardScale,
                scaledCardSize,
                cardSpacing,
                slotOffsets);
        }
    }
}
