namespace Abyss.Core
{
    public enum ItemId { RottingFang, SporeBurst, CorpseBloom, HollowBones, LarvalWings, Bloodstep, AbyssalWeight, GroundPound }
    public static class ItemBook
    {
        public static string Name(ItemId id)=>id switch{
            ItemId.RottingFang=>"ROTTING FANG",ItemId.SporeBurst=>"SPORE BURST",ItemId.CorpseBloom=>"CORPSE BLOOM",ItemId.HollowBones=>"HOLLOW BONES",ItemId.LarvalWings=>"LARVAL WINGS",ItemId.Bloodstep=>"BLOODSTEP",ItemId.AbyssalWeight=>"ABYSSAL WEIGHT",_=>"GROUND POUND"};
        public static string Effect(ItemId id)=>id switch{
            ItemId.RottingFang=>"Heavy strikes infect enemies. J + spores spread the rot.",ItemId.SporeBurst=>"Release spores around you over time to infect nearby creatures.",ItemId.CorpseBloom=>"Fallen enemies burst, damaging nearby creatures.",ItemId.HollowBones=>"Lighter gravity, but your vitality shrinks by one heart.",ItemId.LarvalWings=>"Gain a double jump and an extra air burst.",ItemId.Bloodstep=>"Dash farther and faster; the trail seeds spores.",ItemId.AbyssalWeight=>"Move slower, strike harder. Ground pounds create a broad shockwave.",_=>"Press S + J in the air to plunge and create a shockwave."};
        public static string Archetype(ItemId id)=>id switch{ItemId.RottingFang or ItemId.SporeBurst or ItemId.CorpseBloom=>"THE INFECTED",ItemId.HollowBones or ItemId.LarvalWings or ItemId.Bloodstep=>"THE ACROBAT",_=>"THE COLOSSUS"};
    }
}
