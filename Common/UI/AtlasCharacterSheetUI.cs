using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using WarpedAtlas.Content.Classes;
using WarpedAtlas.Common.UI.Theme;
using WarpedAtlas.Common.Players;
using WarpedAtlas.Common.Systems;

namespace WarpedAtlas.Common.UI
{
    public class AtlasCharacterSheetUI : UIState
    {
        private enum SheetTab
        {
            Offensive,
            Defensive
        }

        private MesoPanel panel;
        private UIList statList;
        private UIScrollbar scrollbar;

        private MesoButton offensiveTabBtn;
        private MesoButton defensiveTabBtn;

        private SheetTab activeTab = SheetTab.Offensive;
        private string hoveredTooltip = "";
        private int lastLayoutSignature = -1;

        // Header Text
        private UIText classText;

        // Offensive Stats (includes Armor Pen & Summon counts)
        private UIText dmgText;
        private UIText critText;
        private UIText speedText;
        private UIText penText;
        private UIText subClassText;
        private UIText minionText;
        private UIText sentryText;

        // Core Defences (includes Energy Shield, Spirit Ward & Evasion)
        private UIText lifeText;
        private UIText defText;
        private UIText drText;
        private UIText esText;
        private UIText wardText;
        private UIText evadeText;
        private UIText moveText;

        private UIText emptyStateText;

        public override void OnInitialize() {
            panel = new MesoPanel();
            panel.SetPadding(14f);
            panel.Width.Set(360f, 0f);
            panel.Height.Set(400f, 0f);
            panel.HAlign = 0.85f;
            panel.VAlign = 0.5f;
            Append(panel);

            // Row 1 (Y = 2): Title & Close Button
            UIText header = new UIText("Atlas Record", 1.05f, large: false);
            header.HAlign = 0.5f;
            header.Top.Set(2f, 0f);
            header.TextColor = AtlasUITheme.TextGold;
            panel.Append(header);

            var closeBtn = new MesoButton("X") { TextScale = 0.80f };
            closeBtn.Width.Set(24f, 0f);
            closeBtn.Height.Set(24f, 0f);
            closeBtn.Left.Set(-24f, 1f);
            closeBtn.Top.Set(0f, 0f);
            closeBtn.OnLeftClick += (_, _) => {
                SoundEngine.PlaySound(SoundID.MenuClose);
                ModContent.GetInstance<Systems.AtlasUISystem>().HideCharacterSheet();
            };
            panel.Append(closeBtn);

            // Row 2 (Y = 30): Archetype & Level Subtitle
            classText = new UIText("Archetype: None", 0.86f);
            classText.HAlign = 0.5f;
            classText.Top.Set(30f, 0f);
            classText.TextColor = AtlasUITheme.TextMuted;
            panel.Append(classText);

            // Row 3 (Y = 58..88): Two Category Tabs (Offensive Stats / Core Defences)
            float innerWidth = 360f - 28f; // 332px
            float tabGap = 10f;
            float tabWidth = (innerWidth - tabGap) * 0.5f;

            offensiveTabBtn = CreateTabButton("Offensive Stats", 0f, tabWidth, SheetTab.Offensive);
            defensiveTabBtn = CreateTabButton("Core Defences", tabWidth + tabGap, tabWidth, SheetTab.Defensive);
            panel.Append(offensiveTabBtn);
            panel.Append(defensiveTabBtn);

            // Row 4 (Y = 100..366): Stat List & Auto-Hiding Scrollbar
            statList = new UIList();
            statList.Top.Set(100f, 0f);
            statList.Width.Set(-18f, 1f);
            statList.Height.Set(-106f, 1f);
            statList.ListPadding = 10f;
            panel.Append(statList);

            scrollbar = new UIScrollbar();
            scrollbar.SetView(100f, 1000f);
            scrollbar.Height.Set(-106f, 1f);
            scrollbar.Top.Set(100f, 0f);
            scrollbar.HAlign = 1f;
            statList.SetScrollbar(scrollbar);

            // Offensive Stat Elements
            dmgText = CreateStatText("Class Damage", "Overall damage bonus for your active archetype.");
            critText = CreateStatText("Crit Chance", "Critical strike chance for your active archetype.");
            speedText = CreateStatText("Attack Speed", "Attack speed multiplier for your active archetype.");
            penText = CreateStatText("Armor Pen", "Bypasses enemy defense to increase effective hit damage.");
            subClassText = CreateStatText("Sub-Class Bonus", "Specialized damage bonus for your archetype's signature weapons.");
            minionText = CreateStatText("Active Minions", "Current active minion slots vs maximum capacity.");
            sentryText = CreateStatText("Active Sentries", "Current active sentries vs maximum capacity.");

            // Defensive Stat Elements
            lifeText = CreateStatText("Health & Regen", "Maximum life and natural life regeneration per second.");
            defText = CreateStatText("Defense", "Flat damage reduction subtracted from incoming hits.");
            drText = CreateStatText("Endurance (DR)", "Percentage reduction applied to all incoming damage.");
            esText = CreateStatText("Energy Shield", "Absorbs incoming damage and recharges after 3 seconds without taking a hit.");
            wardText = CreateStatText("Spirit Ward", "Barrier generated via minion hits and ward modifiers. Does not recharge natively.");
            evadeText = CreateStatText("Evasion Chance", "Chance to completely negate an incoming hit and grant brief invulnerability (capped at 75%).");
            moveText = CreateStatText("Movement Speed", "Movement speed multiplier.");

            emptyStateText = new UIText("No active modifiers in this category.", 0.85f) {
                TextColor = AtlasUITheme.TextMuted
            };
        }

        private MesoButton CreateTabButton(string label, float left, float width, SheetTab tab) {
            var btn = new MesoButton(label) { TextScale = 0.80f };
            btn.Left.Set(left, 0f);
            btn.Top.Set(58f, 0f);
            btn.Width.Set(width, 0f);
            btn.Height.Set(30f, 0f);
            btn.OnLeftClick += (_, _) => {
                if (activeTab != tab) {
                    activeTab = tab;
                    lastLayoutSignature = -1;
                }
            };
            return btn;
        }

        private UIText CreateStatText(string defaultText, string tooltip) {
            UIText text = new UIText(defaultText, 0.88f) {
                TextColor = AtlasUITheme.TextPrimary
            };
            text.OnMouseOver += (_, _) => {
                hoveredTooltip = tooltip;
                text.TextColor = AtlasUITheme.TextGold;
            };
            text.OnMouseOut += (_, _) => {
                hoveredTooltip = "";
                text.TextColor = AtlasUITheme.TextPrimary;
            };
            return text;
        }

        private void UpdateTabVisuals() {
            offensiveTabBtn.IsActive = activeTab == SheetTab.Offensive;
            defensiveTabBtn.IsActive = activeTab == SheetTab.Defensive;
        }

        private void RebuildStatList(
            bool showDmg, bool showCrit, bool showSpeed, bool showPen, bool showSubClass, bool showMinions, bool showSentries,
            bool showLife, bool showDef, bool showDr, bool showEs, bool showWard, bool showEvade, bool showMove) {
            statList.Clear();

            if (activeTab == SheetTab.Offensive) {
                if (showDmg) statList.Add(dmgText);
                if (showCrit) statList.Add(critText);
                if (showSpeed) statList.Add(speedText);
                if (showPen) statList.Add(penText);
                if (showSubClass) statList.Add(subClassText);
                if (showMinions) statList.Add(minionText);
                if (showSentries) statList.Add(sentryText);
            } else {
                if (showLife) statList.Add(lifeText);
                if (showDef) statList.Add(defText);
                if (showDr) statList.Add(drText);
                if (showEs) statList.Add(esText);
                if (showWard) statList.Add(wardText);
                if (showEvade) statList.Add(evadeText);
                if (showMove) statList.Add(moveText);
            }

            if (statList.Count == 0) {
                statList.Add(emptyStateText);
            }

            scrollbar.Remove();
            if (statList.Count > 8) {
                panel.Append(scrollbar);
            }
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);

            Player player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            if (panel != null && panel.ContainsPoint(Main.MouseScreen)) {
                player.mouseInterface = true;
            }

            var prog = player.GetModPlayer<AtlasProgressionPlayer>();
            string chosenClass = prog.ChosenClass ?? "";

            UpdateTabVisuals();
            classText.SetText($"Archetype: {(chosenClass == "" ? "None" : chosenClass)} (Lv. {prog.Level})");

            DamageClass dmgClass = chosenClass switch {
                "Warrior" => DamageClass.Melee,
                "Ranger" => DamageClass.Ranged,
                "Sorcerer" => DamageClass.Magic,
                "Summoner" => DamageClass.Summon,
                "Druid" => ModContent.GetInstance<DruidPrimalDamageClass>(),
                "Amazon" => ModContent.GetInstance<AmazonSpearDamageClass>(),
                "Barbarian" => ModContent.GetInstance<BarbarianDamageClass>(),
                "Spellblade" => ModContent.GetInstance<SpellbladeDamageClass>(),
                _ => DamageClass.Generic
            };

            float dmgMult = player.GetDamage(dmgClass).Multiplicative - 1f + player.GetDamage(dmgClass).Additive - 1f;
            float critChance = player.GetCritChance(dmgClass);
            float atkSpeed = player.GetAttackSpeed(dmgClass);
            float armorPen = player.GetArmorPenetration(DamageClass.Generic);

            var druidPassives = player.GetModPlayer<DruidPassivePlayer>();
            var amazonPassives = player.GetModPlayer<AmazonPassivePlayer>();
            var spellbladePassives = player.GetModPlayer<SpellbladePassivePlayer>();

            float subClassBonus = chosenClass switch {
                "Warrior" => prog.BonusYoyoDamage,
                "Ranger" => prog.BonusBowDamage,
                "Sorcerer" => prog.BonusTomeDamage,
                "Summoner" => prog.BonusWhipDamage,
                "Druid" => druidPassives.BonusClawScale,
                "Amazon" => amazonPassives.BonusImpaleDamage,
                "Spellblade" => spellbladePassives.BonusImbuementPower,
                _ => 0f
            };

            float activeMinions = 0f;
            int activeSentries = 0;
            if (chosenClass is "Summoner" or "Druid") {
                for (int i = 0; i < Main.maxProjectiles; i++) {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.owner == Main.myPlayer) {
                        if (p.minion) activeMinions += p.minionSlots;
                        if (p.sentry) activeSentries++;
                    }
                }
            }

            float evasionPct = MathHelper.Clamp(prog.EvasionChance * 100f, 0f, 75f);

            bool showDmg = Math.Abs(dmgMult) > 0.001f;
            bool showCrit = critChance > 0.001f;
            bool showSpeed = atkSpeed > 0.001f;
            bool showPen = armorPen > 0.001f;
            bool showSubClass = chosenClass != "" && Math.Abs(subClassBonus) > 0.001f;
            bool showMinions = (chosenClass is "Summoner" or "Druid") && (activeMinions > 0f || player.maxMinions > 0);
            bool showSentries = chosenClass == "Summoner" && activeSentries > 0;

            bool showLife = player.statLifeMax2 > 0;
            bool showDef = player.statDefense != 0;
            bool showDr = player.endurance > 0.001f;
            bool showEs = prog.MaxEnergyShield > 0 || prog.CurrentEnergyShield > 0f;
            bool showWard = prog.MaxWard > 0 || prog.CurrentWard > 0f;
            bool showEvade = evasionPct > 0.001f;
            bool showMove = player.moveSpeed > 0.001f;

            int signature = HashCode.Combine(
                activeTab,
                chosenClass,
                (showDmg ? 1 : 0) | (showCrit ? 2 : 0) | (showSpeed ? 4 : 0) | (showPen ? 8 : 0) |
                (showSubClass ? 16 : 0) | (showMinions ? 32 : 0) | (showSentries ? 64 : 0),
                (showLife ? 1 : 0) | (showDef ? 2 : 0) | (showDr ? 4 : 0) | (showEs ? 8 : 0) |
                (showWard ? 16 : 0) | (showEvade ? 32 : 0) | (showMove ? 64 : 0)
            );

            if (signature != lastLayoutSignature) {
                RebuildStatList(
                    showDmg, showCrit, showSpeed, showPen, showSubClass, showMinions, showSentries,
                    showLife, showDef, showDr, showEs, showWard, showEvade, showMove
                );
                lastLayoutSignature = signature;
            }

            if (showDmg) dmgText.SetText($"Class Damage: {dmgMult * 100f:+0.#;-0.#;0}%");
            if (showCrit) critText.SetText($"Crit Chance: {critChance:0.#}%");
            if (showSpeed) speedText.SetText($"Attack Speed: {atkSpeed * 100f:0.#}%");
            if (showPen) penText.SetText($"Armor Pen: {armorPen:0.#}");

            if (showSubClass) {
                string subLabel = chosenClass switch {
                    "Warrior" => "Bonus Yoyo Damage",
                    "Ranger" => "Bonus Bow Damage",
                    "Sorcerer" => "Bonus Tome Damage",
                    "Summoner" => "Bonus Whip Damage",
                    "Druid" => "Bonus Claw Reach",
                    "Amazon" => "Bonus Impale & Rupture",
                    "Spellblade" => "Bonus Imbuement Power",
                    _ => "Sub-Class Bonus"
                };
                subClassText.SetText($"{subLabel}: {subClassBonus * 100f:+0.#;-0.#;0}%");
            }

            if (showMinions) minionText.SetText($"Active Minions: {activeMinions:0.#} / {player.maxMinions}");
            if (showSentries) sentryText.SetText($"Active Sentries: {activeSentries} / {player.maxTurrets}");

            if (showLife) lifeText.SetText($"Max Life: {player.statLifeMax2}  |  Regen: {player.lifeRegen}");
            if (showDef) defText.SetText($"Defense: {player.statDefense}");
            if (showDr) drText.SetText($"Endurance (DR): {player.endurance * 100f:0.#}%");
            if (showEs) esText.SetText($"Energy Shield: {(int)prog.CurrentEnergyShield} / {prog.MaxEnergyShield}");
            if (showWard) wardText.SetText($"Spirit Ward: {(int)prog.CurrentWard} / {prog.MaxWard}");
            if (showEvade) evadeText.SetText($"Evasion Chance: {evasionPct:0.#}%");
            if (showMove) moveText.SetText($"Movement Speed: {player.moveSpeed * 100f:0.#}%");
        }

        public override void Draw(SpriteBatch spriteBatch) {
            base.Draw(spriteBatch);

            if (!string.IsNullOrEmpty(hoveredTooltip)) {
                var font = FontAssets.MouseText.Value;
                Vector2 textSize = font.MeasureString(hoveredTooltip) * 0.85f;
                int boxW = (int)textSize.X + 20;
                int boxH = (int)textSize.Y + 14;

                int x = Math.Clamp(Main.mouseX + 16, 12, Main.screenWidth - boxW - 12);
                int y = Math.Clamp(Main.mouseY + 16, 12, Main.screenHeight - boxH - 12);
                Rectangle bgRect = new Rectangle(x, y, boxW, boxH);

                AtlasUITheme.DrawSolidRect(spriteBatch, bgRect, AtlasUITheme.ObsidianBg);
                AtlasUITheme.DrawBorder(spriteBatch, bgRect, 2, AtlasUITheme.StoneBorderOuter);
                AtlasUITheme.DrawBorder(spriteBatch, new Rectangle(bgRect.X + 2, bgRect.Y + 2, bgRect.Width - 4, bgRect.Height - 4), 1, AtlasUITheme.GoldTrimDim);
                AtlasUITheme.DrawCornerAccents(spriteBatch, bgRect, 3, AtlasUITheme.GoldTrim);

                Utils.DrawBorderString(spriteBatch, hoveredTooltip, new Vector2(bgRect.X + 10, bgRect.Y + 7), AtlasUITheme.TextPrimary, 0.85f);
            }
        }
    }
}