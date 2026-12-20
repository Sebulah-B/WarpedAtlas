using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Spellblade Campaign Armor (Acts 1-8, Affix-Rollable)

    // Tier 1-2: Initiate's Runemail
    public class InitiateRunemailHood : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MeteorHelmet;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.MeteorHelmet); Item.defense = 6; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 30; p.statManaMax2 += 20; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+30 Max Energy Shield & +20 Max Mana")); }
    }

    public class InitiateRunemailCuirass : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MeteorSuit;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.MeteorSuit); Item.defense = 9; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 3); }
        public override void UpdateEquip(Player p) { p.GetDamage<SpellbladeDamageClass>() += 0.07f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 40; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+7% Spellblade Damage & +40 Max Energy Shield")); }
    }

    public class InitiateRunemailGreaves : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MeteorLeggings;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.MeteorLeggings); Item.defense = 7; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.08f; p.manaRegen += 3; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+8% Movement Speed & +3 Mana Regen")); }
    }

    // Tier 3-5: Templar's Aegis Plate
    public class TemplarAegisHelm : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedHeadgear;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.HallowedHeadgear); Item.defense = 12; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.GetCritChance<SpellbladeDamageClass>() += 8f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 55; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+8% Spellblade Crit Chance & +55 Max Energy Shield")); }
    }

    public class TemplarAegisPlate : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedPlateMail;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.HallowedPlateMail); Item.defense = 17; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 8); }
        public override void UpdateEquip(Player p)
        {
            p.GetDamage<SpellbladeDamageClass>() += 0.11f;
            p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 75;
            p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.12f;
        }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+11% Spellblade Damage, +75 Max ES & +12% Imbuement Power")); }
    }

    public class TemplarAegisGreaves : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.HallowedGreaves;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.HallowedGreaves); Item.defense = 13; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.12f; p.endurance += 0.05f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 50; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Movement Speed, +5% Endurance & +50 Max ES")); }
    }

    // Tier 6-8: Sovereign Spellplate
    public class SovereignSpellplateVisor : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FrostHelmet;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FrostHelmet); Item.defense = 17; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p) { p.GetDamage<SpellbladeDamageClass>() += 0.13f; p.GetArmorPenetration(DamageClass.Generic) += 12f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 70; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+13% Spellblade Damage, +12 Armor Pen & +70 Max ES")); }
    }

    public class SovereignSpellplateArmor : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FrostBreastplate;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FrostBreastplate); Item.defense = 24; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 18); }
        public override void UpdateEquip(Player p) { p.GetAttackSpeed<SpellbladeDamageClass>() += 0.12f; p.endurance += 0.07f; p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 100; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Spellblade Speed, +7% Endurance & +100 Max ES")); }
    }

    public class SovereignSpellplateGreaves : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FrostLeggings;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FrostLeggings); Item.defense = 18; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p)
        {
            p.moveSpeed += 0.15f;
            p.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 70;
            p.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.15f;
        }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+15% Movement Speed, +70 Max ES & +15% Imbuement Power")); }
    }

    #endregion

    #region Spellblade Campaign Accessories (Affix-Rollable)

    public class RunicFocusRing : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BandofStarpower;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.statManaMax2 += 30;
            player.manaRegen += 4;
            player.GetModPlayer<SpellbladePassivePlayer>().BonusImbuementPower += 0.15f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+30 Max Mana & +4 Mana Regen"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+15% Imbuement Power"));
        }
    }

    public class SpellbladeEmblem : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SorcererEmblem;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.color = new Color(110, 210, 255);
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 6);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var sb = ModContent.GetInstance<SpellbladeDamageClass>();
            player.GetDamage(sb) += 0.12f;
            player.GetCritChance(sb) += 8f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 25;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+12% Spellblade Damage & +8% Spellblade Crit Chance"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+25 Max Energy Shield"));
        }
    }

    public class AegisBrooch : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.CobaltShield;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 10);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<AtlasProgressionPlayer>().MaxEnergyShield += 65;
            player.statDefense += 8;
            player.GetModPlayer<SpellbladePassivePlayer>().BonusSealDuration += 0.20f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+65 Max Energy Shield & +8 Defense"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+20% Runic Seal Duration"));
        }
    }

    public class WeavingBracer : ModItem, ISpellbladeCampaignGear
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialCuffs;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 14);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var sb = ModContent.GetInstance<SpellbladeDamageClass>();
            player.GetAttackSpeed(sb) += 0.12f;
            player.GetArmorPenetration(DamageClass.Generic) += 12f;
            player.manaCost -= 0.10f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+12% Spellblade Attack Speed & +12 Armor Penetration"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "-10% Mana Cost"));
        }
    }

    #endregion

    #region Spellblade Build-Defining Unique Accessories (Tiers 5 & 7)

    public class AmuletOfTheUnbrokenOath : AtlasUniqueItem
    {
        public override int BossTier => 5;
        public override string Archetype => "Spellblade Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.CrossNecklace;
        public override string EffectText =>
            "Halves Energy Shield recharge delay, +30% Imbuement Power & +60 Max Energy Shield.\n" +
            "Tradeoff: -25% Maximum Life.";
        public override string FlavorText => "Swear your flesh to the aegis, and the barrier will answer twice as fast.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<SpellbladePassivePlayer>().HasUnbrokenOathAmulet = true;
        }
    }

    public class CatalystOfTheEmptyWell : AtlasUniqueItem
    {
        public override int BossTier => 7;
        public override string Archetype => "Spellblade Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.ManaFlower;
        public override string EffectText =>
            "+1% Spellblade Damage and +0.5% Spellblade Crit Chance for every 10 missing Mana.\n" +
            "Tradeoff: Natural Mana Regeneration is completely disabled.";
        public override string FlavorText => "An empty chalice drinks deepest from the clash of steel.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<SpellbladePassivePlayer>().HasEmptyWellCatalyst = true;
        }
    }

    #endregion
}