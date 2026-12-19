using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Content.Items.Sets;

namespace WarpedAtlas.Content.Players
{
    public class AtlasSetPlayer : ModPlayer
    {
        private readonly Dictionary<string, (AtlasSetItem Representative, int Count)> activeSets = new();

        public override void PostUpdateEquips()
        {
            activeSets.Clear();

            // Slots 0..2 = active armor, 3..9 = active accessories (10..19 are vanity/social)
            for (int slot = 0; slot <= 9; slot++)
            {
                if (Player.armor[slot]?.ModItem is AtlasSetItem setItem)
                {
                    RegisterPiece(setItem);
                }
            }

            // Supports D2-style sets that include a weapon (e.g., Immortal King's Boulder Breaker)
            if (Player.HeldItem?.ModItem is AtlasSetItem heldSetItem)
            {
                RegisterPiece(heldSetItem);
            }

            // Supports dual-wielded Mighty Weapon sets (e.g., Bul-Kathos's Oath)
            Item offhand = Player.GetModPlayer<BarbarianPassivePlayer>().OffhandMightyItem;
            if (offhand != null && !offhand.IsAir && offhand.ModItem is AtlasSetItem offhandSet && offhand.type != Player.HeldItem?.type)
            {
                RegisterPiece(offhandSet);
            }

            foreach (var entry in activeSets.Values)
            {
                entry.Representative.ApplySetThresholdBonuses(Player, entry.Count);
            }
        }

        private void RegisterPiece(AtlasSetItem piece)
        {
            if (activeSets.TryGetValue(piece.SetId, out var existing))
            {
                activeSets[piece.SetId] = (existing.Representative, existing.Count + 1);
            }
            else
            {
                activeSets[piece.SetId] = (piece, 1);
            }
        }
    }
}