using System;
using System.Collections.Generic;
using UnityEngine;
using Cell=UnityEngine.Vector3Int;

internal sealed partial class DewLedger {
    // A nest's occupancy survives feeding, following and breeding. Removing
    // the animal retires its number even if the same species returns there.
    [Serializable] internal sealed class Nest {
        public Cell cell;
        public Piece species;
        public int key;
    }
    public List<Nest> nests=new List<Nest>();
    public int lured;
    internal bool Housed(int key){
        foreach(var n in nests)if(n.key==key)return true;
        return false;
    }
    public int penNumber;
    void ValidatePens(){
        nests??=new List<Nest>();
        penNumber&=0xfffff;
        var keys=new HashSet<int>();
        var cells=new HashSet<Cell>();
        for(int i=nests.Count-1;i>=0;i--){
            var pen=nests[i];
            if(pen!=null && cells.Count<ParcelLand.MaxPets && ((pen.key>>20)==(InkId.Plot<<4) ||
               WildPasture.Resident(pen.key) && (pen.key&7)==(int)pen.species-(int)Piece.Hare) &&
               pen.species>=Piece.Hare && pen.species<=Piece.Owl && !keys.Contains(pen.key) && cells.Add(pen.cell)){
                keys.Add(pen.key);continue;
            }
            nests.RemoveAt(i);
        }
        if(!WildPasture.Resident(lured) || keys.Contains(lured))lured=0;
        days.RemoveAll(a=>a.key>>24==InkId.Plot && !keys.Contains(a.key));
        for(int i=inkLives.Count-1;i>=0;i--){
            int id=inkLives[i].key;
            if(id>>24!=InkId.Plot || keys.Contains(id))continue;
            byAnimal.Remove(id);inkLives.RemoveAt(i);
        }
    }
    internal int Pen(Cell cell,Piece species){
        foreach(var entry in nests)
            if(entry.cell==cell && entry.species==species)return entry.key;
        int id;
        do{
            penNumber=(penNumber+1)&0xfffff;
            id=InkId.Of(InkId.Plot,0,penNumber);
        }while(nests.Exists(n=>n.key==id));
        nests.Add(new Nest{key=id,cell=cell,species=species});
        return id;
    }
    internal void ForgetPen(int key){
        nests.RemoveAll(n=>n.key==key);
        if(!WildPasture.Resident(key) && byAnimal.Remove(key,out var old))inkLives.Remove(old);
    }
}

internal sealed partial class AnimalDays {
    internal void Vacate(int key,Cell cell,ParcelLand.Edit edit){
        if(WildPasture.Resident(key) && edit!=null){
            edit.residents??=new Dictionary<Cell,int>();
            edit.residents[cell]=key;
        }
        Forget(key);
    }
    internal void ReturnToPen(Cell cell,Piece species,ParcelLand.Edit edit){
        if(edit?.residents==null || !edit.residents.TryGetValue(cell,out int key) ||
           (key&7)!=(int)species-(int)Piece.Hare || book.Housed(key))return;
        if(book.lured==key)book.lured=0;
        pasture.Withdraw(key);
        book.nests.Add(new DewLedger.Nest{key=key,cell=cell,species=species});
    }
    internal void CheckLand(ParcelLand land){
        for(int i=book.nests.Count-1;i>=0;i--){
            var n=book.nests[i];
            if(land.Get(n.cell).kind!=n.species)Forget(n.key);
        }
    }
    internal int Pen(Cell cell,Piece species)=>book.Pen(cell,species);
}
internal sealed partial class ParcelLand {
    // Derived from the host's nest ledger, or the size bit on a guest.
    // The personal key and routines stay on the host.
    internal readonly HashSet<Cell> wildHomes=new HashSet<Cell>();
    internal TileData ForVisitor(Cell q,TileData tile){
        if(!tile.Animal || !wildHomes.Contains(q))return tile;
        // Animals only need bit 0 for following. Bit 1 is used in transit
        // only and stripped before applying the tile in the guest world.
        return new TileData(tile.kind,tile.turn|2,tile.level,tile.start,tile.offset);
    }
    internal void SetFromHost(Cell q,TileData tile){
        if(tile.Animal && (tile.turn&2)!=0){
            wildHomes.Add(q);
            tile=new TileData(tile.kind,tile.turn&1,tile.level,tile.start,tile.offset);
        }else wildHomes.Remove(q);
        Set(q,tile);
    }
}
internal sealed partial class ParcelView {
    AnimalDays life;
    bool visiting;
    readonly Dictionary<Cell,AnimalDay> minds=new Dictionary<Cell,AnimalDay>();
    void Welcome(Cell cell,TileData tile){
        var kind=(AnimalKind)((int)tile.kind-(int)Piece.Hare);
        AnimalDay day;
        if(visiting){
            // A visitor watches a local portrayal. Never put the host's
            // animals or their ink into the visiting player's save.
            day=new AnimalDay();
            int hash=unchecked(cell.x*73856093^cell.y*19349663^cell.z*83492791);
            day.Identify(InkId.Of(13,0,hash&0xfffff),kind,hash);
        }else{
            day=life.Get(life.Pen(cell,tile.kind),kind);
            if(WildPasture.Resident(day.key))land.wildHomes.Add(cell);
        }
        minds[cell]=day;
    }
    void PenChange(Cell cell,TileData old,TileData tile){
        if(life==null)return;
        if(tile.kind==old.kind){
            if(tile.Animal && tile.level>old.level && minds.TryGetValue(cell,out var fed)){
                fed.hunger=0;fed.relief=1;
            }
            return;
        }
        if(minds.Remove(cell,out var retired) && !visiting){
            land.wildHomes.Remove(cell);
            life.Vacate(retired.key,cell,land.applying);
        }
        if(tile.Animal){
            if(!visiting)life.ReturnToPen(cell,tile.kind,land.applying);
            Welcome(cell,tile);
        }
    }
    void SettlePets(AnimalDays world,bool guest){
        if(world==life && guest==visiting)return;
        life=world;visiting=guest;minds.Clear();
        if(life==null)return;
        if(!visiting){land.wildHomes.Clear();life.CheckLand(land);}
        foreach(var pair in pets)Welcome(pair.Key,land.Get(pair.Key));
    }
    internal void SeekInk(InkSearch search){
        if(life==null || visiting)return;
        foreach(var pair in pets){
            var day=minds[pair.Key];
            int i=(int)day.kind;
            float growth=pair.Value.localScale.x/WildSize.Pet(i);
            search.Offer(pair.Value,DewLedger.Animals[i],day.key,WildSize.Centre(i)*growth,
                WildSize.Grip(WildSize.Radius(i)*growth));
        }
    }
}
