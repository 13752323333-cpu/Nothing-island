// Costs and ownership live in the same serialized ledger as picked plants.
// The island file can recover independently without refunding a purchase.
internal sealed partial class DewLedger {
    public int drawings;
    internal string BuyDrawing(int merchant,int id,bool plants)=>id<0 || id>=8?"没有这张图纸":Exchange(merchant,id+41,plants);
}

internal static class BuildingTrade {
    // Cottage, teahouse, bridge, paddock, allotment, orchard, lookout, trellis.
    internal static readonly int[] Seller={6,1,2,4,3,0,5,3};
    internal static readonly int[] Price={12,10,9,8,6,6,12,7};
    internal static readonly int[] First={1,0,3,2,3,1,2,0};
    internal static readonly int[] Second={2,1,2,0,0,3,1,3};
    internal static string Name(int id)=>ParcelLand.Name((Piece)(id+(int)Piece.Cottage));
    internal static string Merchant(int id)=>IslandFolk.Roles[id]+" "+IslandFolk.Names[id];
    internal static string Materials(int id)=>VillageMarket.Cost(id+41);
    internal static string Hint(int id)=>Merchant(Seller[id])+" 出售    ·    "+Materials(id);
    internal static int Stock(int merchant){
        for(int i=0;i<8;i++)if(Seller[i]==merchant)return i;
        return -1;
    }
}

internal sealed partial class ParcelLand {
    internal int plans;
    internal bool HasPlan(int id)=>id>=0 && id<8 && (plans&(1<<id))!=0;
}
