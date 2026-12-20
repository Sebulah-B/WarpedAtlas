using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Buffs
{
    public class DruidFrenzyBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Wrath;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            var dp = player.GetModPlayer<DruidPassivePlayer>();
            if (dp.FrenzyStacks <= 0 || dp.FrenzyDecayTicks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = dp.FrenzyDecayTicks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            var dp = Main.LocalPlayer.GetModPlayer<DruidPassivePlayer>();
            int stacks = dp.FrenzyStacks;
            bool bloodMax = dp.KS_BloodFrenzy && stacks >= 10;

            buffName = bloodMax ? $"Blood Frenzy (MAX {stacks}/10)" : $"Feral Frenzy ({stacks}/10)";
            tip = $"+{stacks * 3}% Primal Attack Speed\n+{stacks * 2.5f:0.#}% Primal Damage";
            if (bloodMax)
            {
                tip += "\nBlood Frenzy Active: +35% Primal Damage, +25% Claw Reach, -15% Endurance";
            }

            rare = bloodMax ? ItemRarityID.Red : ItemRarityID.Orange;
        }
    }

    public class DruidRiposteBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Werewolf;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.GetModPlayer<DruidPassivePlayer>().RiposteCharges <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = 2;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            int charges = Main.LocalPlayer.GetModPlayer<DruidPassivePlayer>().RiposteCharges;
            buffName = $"Nightstalker's Riposte ({charges}x)";
            tip = $"Your next {charges} Primal hit(s) are guaranteed Critical Strikes with +50% Crit Damage.";
            rare = ItemRarityID.LightRed;
        }
    }

    public class DruidPackInstinctBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.DryadsWard;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            int ticks = player.GetModPlayer<DruidPassivePlayer>().PackInstinctTicks;
            if (ticks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = ticks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            buffName = "Pack Instinct";
            tip = "+15% Primal Critical Strike Chance from recent pack strikes.";
            rare = ItemRarityID.Lime;
        }
    }

    public class AmazonPhantomReflexBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Swiftness;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            int ticks = player.GetModPlayer<AmazonPassivePlayer>().PhantomReflexTicks;
            if (ticks <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = ticks;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            buffName = "Phantom Reflex";
            tip = "+35% Spear Attack Speed & +20% Movement Speed.";
            rare = ItemRarityID.Cyan;
        }
    }

    public class AmazonLethalCounterBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Archery;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.GetModPlayer<AmazonPassivePlayer>().LethalCounterCharges <= 0)
            {
                player.DelBuff(buffIndex);
                buffIndex--;
                return;
            }

            player.buffTime[buffIndex] = 2;
        }

        public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
        {
            int charges = Main.LocalPlayer.GetModPlayer<AmazonPassivePlayer>().LethalCounterCharges;
            buffName = $"Lethal Counter ({charges}x)";
            tip = $"Your next {charges} Spear hit(s) are guaranteed Critical Strikes with +40% Crit Damage.";
            rare = ItemRarityID.Yellow;
        }
    }
}
