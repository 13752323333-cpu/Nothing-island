// Feng can suggest a single move. Start from the actual board every time
// so a creative solution, detour or undo never invalidates later hints.
internal sealed partial class BreezeTrial {
    float hintTime;
    string advice;
    int mark=-1;
    public bool CanAsk=>!Done && (Island==1 || Island==5 || Island==6);
    public string Suggestion=>hintTime>0 && !Done?advice:null;
    public int PointAt=>Suggestion!=null?mark:-1;
    internal Move Direction {get;private set;}
    void Suggest(){
        mark=-1;Direction=Move.None;hintTime=5.2f;
        if(Island==1){
            mark=Score;
            advice=mark==0?"试试左下的金镜。右上那面也会跟着转。":
                mark==1?"左上的青镜能把光送到右边。":"把右下青镜的光折进信封吧。";
        }else if(Island==5){
            mark=Continuation(Star,used);
            advice=mark<0?"再往前会断线。按空格退一步吧。":"我点亮了一颗小星。往那边绕，给回来的线留个口。";
        }else{
            Direction=NextStep(Left,Right);
            switch(Direction){
                case Move.Up:advice="一起往上走一步。按 W。";break;
                case Move.Down:advice="先退到下面一格。按 S。";break;
                case Move.Left:advice="金色的往左，蓝色的往右。按 A。";break;
                case Move.Right:advice="金色的往右，蓝色的往左。按 D。";break;
                default:advice="这条路走不通了。按空格退一步试试。";break;
            }
        }
    }
    // No more than ten edges. A route has to end at the red star.
    static int Continuation(int here,int spent){
        if(spent==(1<<Edges.Length)-1)return here==5?5:-1;
        for(int i=0;i<Edges.Length;i++){
            if((spent&(1<<i))!=0)continue;
            int next=Other(i,here);
            if(next>=0 && Continuation(next,spent|(1<<i))>=0)return next;
        }
        return -1;
    }
    internal static Move NextStep(int left,int right){
        // Four bits per side. Both travellers use the same wall test as
        // the live controls. A blocked traveller may wait for the other.
        int start=left|(right<<4),goal=15|(12<<4);
        if(start==goal)return Move.None;
        var keys=new Move[256];
        var queue=new int[256];
        queue[0]=start;keys[start]=Move.Undo;
        int count=1;
        for(int j=0;j<count;j++){
            int state=queue[j];
            for(int k=0;k<4;k++){
                int dx=k==1?1:k==2?-1:0;
                int dy=k==0?1:k==3?-1:0;
                int dest=Walk(state&15,dx,dy,false)|(Walk(state>>4,dx,dy,true)<<4);
                if(keys[dest]!=Move.None)continue;
                Move turn=k==0?Move.Up:k==1?Move.Right:k==2?Move.Left:Move.Down;
                keys[dest]=j==0?turn:keys[state];
                if(dest==goal)return keys[dest];
                queue[count++]=dest;
            }
        }
        return Move.Undo;
    }
}
