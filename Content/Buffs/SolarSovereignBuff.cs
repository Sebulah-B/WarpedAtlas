using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace WarpedAtlas.Content.Buffs
{
    public class SolarSovereignBuff : ModBuff
    {
        // Uses vanilla's Inferno buff icon until you drop a 32x32 SolarSovereignBuff.png into Content/Assets/
        public override string Texture => "Terraria/Images/Buff_" + BuffID.Inferno;

        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.buffImmune[BuffID.OnFire] = true;
        }
    }
}