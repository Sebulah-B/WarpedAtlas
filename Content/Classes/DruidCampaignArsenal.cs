using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using WarpedAtlas.Content.Items.Uniques;
using WarpedAtlas.Common.Globals;
using WarpedAtlas.Common.Players;

namespace WarpedAtlas.Content.Classes
{
    #region Pack Wolf Minion & Base Summon Totems (Affix-Rollable, Castable While Shifted)

    public class DruidPackWolfBuff : ModBuff
    {
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Werewolf;

        public override void SetStaticDefaults()
        {
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            if (player.ownedProjectileCounts[ModContent.ProjectileType<DruidPackWolfMinion>()] > 0)
            {
                player.buffTime[buffIndex] = 18000;
            }
            else
            {
                player.DelBuff(buffIndex);
                buffIndex--;
            }
        }
    }

    /// <summary>
    /// Ground-leaping Wolf Pack minion. ai[0] = tier (0 = Timber, 1 = Bramble, 2 = Lunar Alpha).
    /// </summary>
    public class DruidPackWolfMinion : ModProjectile
    {
        public override string Texture => "Terraria/Images/NPC_" + NPCID.Wolf;

        private float _stepSpeed;
        private float _gfxOffY;

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = Main.npcFrameCount[NPCID.Wolf];
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 28;
            Projectile.friendly = true;
            Projectile.minion = true;
            Projectile.minionSlots = 1f;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 16;
        }

        public override bool? CanCutTiles() => false;
        public override bool MinionContactDamage() => true;
        public override bool OnTileCollide(Vector2 oldVelocity) => false;

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
            {
                owner.ClearBuff(ModContent.BuffType<DruidPackWolfBuff>());
                return;
            }
            if (owner.HasBuff(ModContent.BuffType<DruidPackWolfBuff>()))
            {
                Projectile.timeLeft = 2;
            }

            int tier = (int)Projectile.ai[0];
            float distToOwner = Vector2.Distance(Projectile.Center, owner.Center);

            if (distToOwner > 900f)
            {
                Projectile.Center = owner.Center;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
            }

            NPC target = null;
            float maxSearch = 640f;
            if (owner.HasMinionAttackTargetNPC)
            {
                NPC forced = Main.npc[owner.MinionAttackTargetNPC];
                if (forced.CanBeChasedBy() && Vector2.Distance(Projectile.Center, forced.Center) < maxSearch * 1.4f)
                    target = forced;
            }
            if (target == null)
            {
                float best = maxSearch;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (!n.friendly && n.CanBeChasedBy() && Vector2.Distance(owner.Center, n.Center) < 820f)
                    {
                        float d = Vector2.Distance(Projectile.Center, n.Center);
                        if (d < best) { best = d; target = n; }
                    }
                }
            }

            bool returningFly = distToOwner > 380f && target == null;
            if (returningFly)
            {
                Projectile.tileCollide = false;
                Vector2 want = (owner.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 12f;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, 0.12f);
            }
            else
            {
                Projectile.tileCollide = true;
                Projectile.velocity.Y = Math.Min(12f, Projectile.velocity.Y + 0.35f);

                Vector2 goal = target != null
                    ? target.Center
                    : owner.Center + new Vector2(-owner.direction * (48f + (Projectile.minionPos * 26f)), 0f);

                float dx = goal.X - Projectile.Center.X;
                float dy = goal.Y - Projectile.Center.Y;
                float topSpeed = 7.5f + tier * 1.5f;

                if (Math.Abs(dx) > 14f)
                {
                    Projectile.velocity.X = MathHelper.Lerp(Projectile.velocity.X, Math.Sign(dx) * topSpeed, 0.16f);
                }
                else
                {
                    Projectile.velocity.X *= 0.85f;
                }

                Collision.StepUp(ref Projectile.position, ref Projectile.velocity, Projectile.width, Projectile.height, ref _stepSpeed, ref _gfxOffY);

                bool grounded = Projectile.velocity.Y == 0f || Math.Abs(Projectile.velocity.Y) < 0.4f;
                bool wallAhead = Math.Abs(dx) > 14f && Collision.SolidCollision(Projectile.position + new Vector2(Math.Sign(dx) * 8f, 0f), Projectile.width, Math.Max(8, Projectile.height - 6));
                if (grounded && (wallAhead || dy < -40f || (target != null && Math.Abs(dx) < 150f && Projectile.ai[1] <= 0f)))
                {
                    Projectile.velocity.Y = target != null && dy < -20f ? -10.5f : -8.5f;
                    if (target != null)
                    {
                        Projectile.velocity.X = Math.Sign(dx) * (topSpeed + 2.5f);
                        Projectile.ai[1] = 35f;
                    }
                }
            }

            if (Projectile.ai[1] > 0f) Projectile.ai[1]--;

            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile other = Main.projectile[i];
                if (i != Projectile.whoAmI && other.active && other.owner == Projectile.owner && other.type == Type)
                {
                    float sep = Vector2.Distance(Projectile.Center, other.Center);
                    if (sep < 26f && sep > 0.1f)
                        Projectile.velocity.X += (Projectile.Center.X >= other.Center.X ? 0.35f : -0.35f);
                }
            }

            if (Math.Abs(Projectile.velocity.X) > 0.3f)
                Projectile.spriteDirection = Projectile.velocity.X > 0f ? -1 : 1;

            if (++Projectile.frameCounter >= 5)
            {
                Projectile.frameCounter = 0;
                Projectile.frame = Math.Abs(Projectile.velocity.X) > 0.6f
                    ? (Projectile.frame + 1) % Main.projFrames[Type]
                    : 0;
            }

            if (tier == 2 && Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.WhiteTorch, 0f, -0.5f, 100, new Color(175, 225, 255), 1.0f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Bleeding, 240);
            int tier = (int)Projectile.ai[0];
            if (tier == 1) target.AddBuff(BuffID.Venom, 180);
            else if (tier == 2) target.AddBuff(BuffID.Frostburn, 240);
        }

        public override Color? GetAlpha(Color lightColor)
        {
            return (int)Projectile.ai[0] switch
            {
                1 => Color.Lerp(lightColor, new Color(150, 230, 140), 0.35f),
                2 => new Color(190, 230, 255, 210),
                _ => lightColor
            };
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Main.instance.LoadNPC(NPCID.Wolf);
            Texture2D tex = TextureAssets.Npc[NPCID.Wolf].Value;
            int frameCount = Main.npcFrameCount[NPCID.Wolf];
            int frameH = tex.Height / frameCount;
            Rectangle sourceRect = new Rectangle(0, (Projectile.frame % frameCount) * frameH, tex.Width, frameH);

            // Anchor paws flush to Projectile.Bottom (+2px for natural foot contact)
            Vector2 drawPos = Projectile.Bottom - Main.screenPosition + new Vector2(0f, _gfxOffY + 2f);
            Vector2 origin = new Vector2(sourceRect.Width * 0.5f, sourceRect.Height);
            SpriteEffects fx = Projectile.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Color drawColor = GetAlpha(lightColor) ?? lightColor;
            Main.EntitySpriteDraw(tex, drawPos, sourceRect, drawColor, 0f, origin, 1f, fx, 0);
            return false;
        }
    }

    public abstract class DruidWolfTotemBase : ModItem, IDruidSummonWeapon
    {
        protected abstract int WolfTier { get; }
        protected abstract int BaseDamage { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string TierNote { get; }

        public override void SetStaticDefaults()
        {
            ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
            ItemID.Sets.LockOnIgnoresCollision[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.width = 32; Item.height = 32;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Summon;
            Item.mana = 10;
            Item.useTime = 24; Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.knockBack = 3.5f;
            Item.UseSound = SoundID.Item44;
            Item.buffType = ModContent.BuffType<DruidPackWolfBuff>();
            Item.shoot = ModContent.ProjectileType<DruidPackWolfMinion>();
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            player.AddBuff(Item.buffType, 2);
            Vector2 spawnPos = Collision.SolidCollision(Main.MouseWorld - new Vector2(20f, 14f), 40, 28)
                ? player.Center
                : Main.MouseWorld;
            Projectile proj = Projectile.NewProjectileDirect(source, spawnPos, Vector2.Zero, type, damage, knockback, player.whoAmI, ai0: WolfTier);
            proj.originalDamage = Item.damage;
            return false;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "DruidWolfNote", TierNote) { OverrideColor = new Color(175, 235, 165) });
            tooltips.Add(new TooltipLine(Mod, "ShiftSafe", "Can be cast while Shapeshifted. Wolves inflict Bleeding to enable Cull the Weak.") { OverrideColor = Color.LightGray });
        }
    }

    // Acts 1-3 Base Wolf Summon
    public class TimberWolfTotem : DruidWolfTotemBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.Bone;
        protected override int WolfTier => 0;
        protected override int BaseDamage => 22;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TierNote => "Summons a leaping Timber Wolf that mauls foes and inflicts Bleeding.";
    }

    // Acts 4-5 Base Wolf Summon
    public class BrambleStalkerTotem : DruidWolfTotemBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.JungleSpores;
        protected override int WolfTier => 1;
        protected override int BaseDamage => 48;
        protected override int Rarity => ItemRarityID.Pink;
        protected override int GoldValue => 8;
        protected override string TierNote => "Summons a Bramble Stalker Wolf that inflicts Bleeding and Venom.";
    }

    // Acts 6-8 Base Wolf Summon
    public class LunarAlphaTotem : DruidWolfTotemBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoonCharm;
        protected override int WolfTier => 2;
        protected override int BaseDamage => 82;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 18;
        protected override string TierNote => "Summons a Spectral Lunar Wolf that inflicts Bleeding and Frostburn.";
    }

    #endregion

    #region Campaign Base Primal Claws (Non-Unique, Affix-Rollable)

    public abstract class CampaignDruidClawBase : ModItem, IDruidFormRelic, IDruidWardRelic
    {
        public virtual DruidForm AllowedForm => DruidForm.Werewolf;
        public virtual DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        public virtual float InnateWardLeechPct => WardPolicy == DruidWardPolicy.SpiritBound ? 0.06f : 0f;

        protected abstract int BaseDamage { get; }
        protected abstract int UseTicks { get; }
        protected abstract float ClawScale { get; }
        protected abstract int CritBonus { get; }
        protected abstract int Rarity { get; }
        protected abstract int GoldValue { get; }
        protected abstract string TraitNote { get; }

        public override bool AltFunctionUse(Player player) => true;

        public override void SetDefaults()
        {
            Item.width = 34; Item.height = 34;
            Item.damage = BaseDamage;
            Item.DamageType = ModContent.GetInstance<DruidPrimalDamageClass>();
            Item.useTime = UseTicks; Item.useAnimation = UseTicks;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = AllowedForm == DruidForm.Werebear ? 8.5f : 4.5f;
            Item.crit = CritBonus;
            Item.scale = ClawScale;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.rare = Rarity;
            Item.value = Item.sellPrice(gold: GoldValue);
        }

        public override bool CanUseItem(Player player)
        {
            if (player.altFunctionUse == 2)
            {
                player.GetModPlayer<DruidShapeshiftPlayer>().ToggleForm(AllowedForm);
                return false;
            }
            return player.GetModPlayer<DruidShapeshiftPlayer>().ActiveForm == AllowedForm;
        }

        public override bool? UseItem(Player player)
        {
            if (AllowedForm == DruidForm.Werewolf)
            {
                player.GetModPlayer<DruidShapeshiftPlayer>().TryFeralLunge(Main.MouseWorld, 6.2f);
            }
            return true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            (string label, Color color) = WardPolicy switch
            {
                DruidWardPolicy.SpiritBound => ($"[Spirit-Bound] Innately leeches {(int)Math.Round(InnateWardLeechPct * 100f)}% damage as Spirit Ward", new Color(210, 120, 255)),
                _ => ("[Blood-Sworn] No innate Spirit Ward leech (Relies on passives or Wolf Pack summons)", new Color(215, 145, 115))
            };

            tooltips.Add(new TooltipLine(Mod, "DruidWardPolicy", label) { OverrideColor = color });
            tooltips.Add(new TooltipLine(Mod, "ClawTrait", TraitNote) { OverrideColor = new Color(255, 220, 155) });
        }
    }

    // Acts 1-2 Campaign Claw (Werewolf, Blood-Sworn)
    public class IronWolfClaw : CampaignDruidClawBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FeralClaws;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        protected override int BaseDamage => 34;
        protected override int UseTicks => 15;
        protected override float ClawScale => 1.25f;
        protected override int CritBonus => 8;
        protected override int Rarity => ItemRarityID.Blue;
        protected override int GoldValue => 2;
        protected override string TraitNote => "Right-Click to shift into Werewolf Form. Supports full Warped Atlas orb crafting.";
    }

    // Acts 3-4 Campaign Claw (Werewolf, Spirit-Bound)
    public class BrambleFangClaw : CampaignDruidClawBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BladedGlove;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.SpiritBound;
        public override float InnateWardLeechPct => 0.06f;
        protected override int BaseDamage => 62;
        protected override int UseTicks => 14;
        protected override float ClawScale => 1.35f;
        protected override int CritBonus => 12;
        protected override int Rarity => ItemRarityID.LightRed;
        protected override int GoldValue => 7;
        protected override string TraitNote => "Right-Click to shift into Werewolf Form. Inflicts Poisoned and sustains Spirit Ward.";

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Poisoned, 240);
        }
    }

    // Acts 5-6 Campaign Maul (Werebear, Spirit-Bound)
    public class ObsidianBearMaul : CampaignDruidClawBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.GolemFist;
        public override DruidForm AllowedForm => DruidForm.Werebear;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.SpiritBound;
        public override float InnateWardLeechPct => 0.08f;
        protected override int BaseDamage => 104;
        protected override int UseTicks => 22;
        protected override float ClawScale => 1.55f;
        protected override int CritBonus => 10;
        protected override int Rarity => ItemRarityID.Lime;
        protected override int GoldValue => 14;
        protected override string TraitNote => "Right-Click to shift into Werebear Form. Crushing craftable bear maul with Spirit Ward leech.";

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.OnFire3, 180);
        }
    }

    // Acts 7-8 Campaign Claw (Werewolf, Blood-Sworn)
    public class SolarLupineClaw : CampaignDruidClawBase
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.PowerGlove;
        public override DruidWardPolicy WardPolicy => DruidWardPolicy.BloodSworn;
        protected override int BaseDamage => 136;
        protected override int UseTicks => 12;
        protected override float ClawScale => 1.50f;
        protected override int CritBonus => 16;
        protected override int Rarity => ItemRarityID.Cyan;
        protected override int GoldValue => 24;
        protected override string TraitNote => "Right-Click to shift into Werewolf Form. Rapid endgame craftable claws inflicting Daybreak.";

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Daybreak, 180);
        }
    }

    #endregion

    #region Druid Campaign Armor (Acts 1-8, Affix-Rollable)

    // Tier 1-2: Wildpelt Armor
    public class WildpeltCowl : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BeeHeadgear;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.BeeHeadgear); Item.defense = 6; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.GetDamage<DruidPrimalDamageClass>() += 0.06f; p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 25; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+6% Primal Damage & +25 Max Spirit Ward")); }
    }

    public class WildpeltJerkin : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FlinxFurCoat;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.FlinxFurCoat); Item.defense = 9; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 3); }
        public override void UpdateEquip(Player p) { p.maxMinions += 1; p.GetAttackSpeed<DruidPrimalDamageClass>() += 0.06f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+1 Max Minion & +6% Primal Attack Speed")); }
    }

    public class WildpeltLeggings : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.BeeGreaves;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.BeeGreaves); Item.defense = 7; Item.rare = ItemRarityID.Orange; Item.value = Item.sellPrice(gold: 2); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.08f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.04f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+8% Movement Speed & +4% Flat Evasion")); }
    }

    // Tier 3-5: Briarhide Armor
    public class BriarhideMask : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderMask;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.SpiderMask); Item.defense = 11; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.GetCritChance<DruidPrimalDamageClass>() += 8f; p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 45; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+8% Primal Crit Chance & +45 Max Spirit Ward")); }
    }

    public class BriarhideHarness : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderBreastplate;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.SpiderBreastplate); Item.defense = 16; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 8); }
        public override void UpdateEquip(Player p) { p.GetDamage<DruidPrimalDamageClass>() += 0.10f; p.maxMinions += 1; p.statLifeMax2 += 30; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+10% Primal Damage, +1 Max Minion & +30 Max Life")); }
    }

    public class BriarhideGreaves : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SpiderGreaves;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.SpiderGreaves); Item.defense = 12; Item.rare = ItemRarityID.LightRed; Item.value = Item.sellPrice(gold: 6); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.12f; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.06f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Movement Speed & +6% Flat Evasion")); }
    }

    // Tier 6-8: Moonbark Armor
    public class MoonbarkCrown : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiMask;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.TikiMask); Item.defense = 16; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p) { p.GetDamage<DruidPrimalDamageClass>() += 0.12f; p.GetCritChance<DruidPrimalDamageClass>() += 10f; p.maxMinions += 1; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Primal Damage, +10% Primal Crit & +1 Max Minion")); }
    }

    public class MoonbarkMantle : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiShirt;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.TikiShirt); Item.defense = 22; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 18); }
        public override void UpdateEquip(Player p) { p.GetAttackSpeed<DruidPrimalDamageClass>() += 0.12f; p.endurance += 0.06f; p.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 75; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+12% Primal Speed, +6% Endurance & +75 Max Spirit Ward")); }
    }

    public class MoonbarkTreads : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.TikiPants;
        public override void SetDefaults() { Item.CloneDefaults(ItemID.TikiPants); Item.defense = 17; Item.rare = ItemRarityID.Yellow; Item.value = Item.sellPrice(gold: 14); }
        public override void UpdateEquip(Player p) { p.moveSpeed += 0.15f; p.maxMinions += 1; p.GetModPlayer<AtlasProgressionPlayer>().EvasionChance += 0.07f; }
        public override void ModifyTooltips(List<TooltipLine> tooltips) { tooltips.Add(new TooltipLine(Mod, "BaseStat", "+15% Move Speed, +1 Max Minion & +7% Flat Evasion")); }
    }

    #endregion

    #region Druid Campaign Accessories (Affix-Rollable)

    public class AlphaFangNecklace : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SharkToothNecklace;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 3);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.maxMinions += 1;
            player.GetDamage(DamageClass.Summon) += 0.12f;
            player.GetArmorPenetration(DamageClass.Generic) += 6f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 25;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+1 Max Minion & +12% Minion and Wolf Damage"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+25 Max Spirit Ward & +6 Armor Penetration"));
        }
    }

    public class PrimalEmblem : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.SummonerEmblem;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.color = new Color(255, 130, 130);
            Item.rare = ItemRarityID.LightRed;
            Item.value = Item.sellPrice(gold: 6);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var primal = ModContent.GetInstance<DruidPrimalDamageClass>();
            player.GetDamage(primal) += 0.12f;
            player.GetCritChance(primal) += 8f;
            player.GetModPlayer<AtlasProgressionPlayer>().MaxWard += 20;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+12% Primal Damage & +8% Primal Critical Strike Chance"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "+20 Max Spirit Ward"));
        }
    }

    public class MoonlitPeltCharm : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.MoonCharm;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Pink;
            Item.value = Item.sellPrice(gold: 10);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            prog.EvasionChance += 0.06f;
            prog.MaxWard += 45;
            player.GetModPlayer<DruidPassivePlayer>().HasMoonlitPeltCharm = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+6% Flat Evasion & +45 Max Spirit Ward"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "While Shapeshifted: +12% Primal Attack Speed & +10% Movement Speed"));
        }
    }

    public class UrsineHeartstone : ModItem
    {
        public override string Texture => "Terraria/Images/Item_" + ItemID.FleshKnuckles;

        public override void SetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Lime;
            Item.value = Item.sellPrice(gold: 14);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.statLifeMax2 += 60;
            player.statDefense += 10;
            player.endurance += 0.06f;
            player.GetModPlayer<DruidPassivePlayer>().HasUrsineHeartstone = true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Stat1", "+60 Max Life, +10 Defense & +6% Endurance"));
            tooltips.Add(new TooltipLine(Mod, "Stat2", "While Shapeshifted: +15% Claw Reach"));
        }
    }

    #endregion

    #region Druid Build-Defining Unique Accessories

    public class HeartOfTheFeralPack : AtlasUniqueItem
    {
        public override int BossTier => 5;
        public override string Archetype => "Druid Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.PygmyNecklace;
        public override string EffectText =>
            "+2 Max Minions, +30% Minion Damage & +15% Minion Crit Chance.\n" +
            "Each active minion grants you +3% Primal Attack Speed (up to +30%).\n" +
            "Tradeoff: -15% Max Life and -10 Defense.";
        public override string FlavorText => "Share your heartbeat with the pack, and they will tear the mountain down.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.maxMinions += 2;
            player.GetDamage(DamageClass.Summon) += 0.30f;
            player.GetCritChance(DamageClass.Summon) += 15f;
            player.GetModPlayer<DruidPassivePlayer>().HasHeartOfTheFeralPack = true;
        }
    }

    public class EclipseTotem : AtlasUniqueItem
    {
        public override int BossTier => 7;
        public override string Archetype => "Druid Accessory";
        public override string Texture => "Terraria/Images/Item_" + ItemID.CelestialStone;
        public override string EffectText =>
            "Converts 100% of Maximum Energy Shield into Maximum Spirit Ward.\n" +
            "Grants +6% innate Spirit Ward Leech to ALL Druid Form Relics (even Blood-Sworn & Eclipse-Bound).\n" +
            "Tradeoff: Maximum Energy Shield becomes 0 and natural Life Regeneration is disabled.";
        public override string FlavorText => "When the moon eclipses the sun, spirit devours flesh and shield alike.";

        public override void SafeSetDefaults()
        {
            Item.width = 28; Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Purple;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<DruidPassivePlayer>().HasEclipseTotem = true;
        }
    }

    #endregion
}
