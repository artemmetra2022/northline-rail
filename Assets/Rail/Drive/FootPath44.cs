using System;

namespace RailSim
{
    internal interface IStudioWalk79 {
        int NearestDeck(float position);
        float Offset(float position);
        bool ClearForWalk(float s,float x);
    }
    // Track-relative coordinates. Movement is swept in short steps and slides along the consist.
    internal sealed class FootPath44
    {
        internal float S,X;
        internal IStudioWalk79 Studio79 {get;set;}
        readonly float front,tail,entry,last;
        readonly bool forest,coast,siding,yard;
        internal float YardEngine=float.NaN;
        internal bool Tram {get;set;}
        internal float ParkedFrom=float.NaN,ParkedTo,ParkedOffset;
        internal void Park(float from,float to,float offset=0){ParkedFrom=from;ParkedTo=to;ParkedOffset=offset;}
        public FootPath44(float nose,float rear,float door,bool local,bool coastal,bool side,float end=0,bool yardTrack=false){
            yard=yardTrack;
            front=nose;tail=rear;entry=door;forest=local;coast=coastal;siding=side;
            last=end>0?end:coast?CapePlan.End:Line.Terminus;
            S=door;X=Axis(S)+(yard&&S>=last-270?-3.35f:3.35f);
        }
        float Axis(float s)=>siding?MeetPlan.Offset(s):0;
        internal float Distance=> (float)Math.Sqrt((S-entry)*(S-entry)+(X-Axis(entry))*(X-Axis(entry)));
        internal bool CanBoard=>Distance<4.8f;
        static bool Deck(float s,float mark)=>s>=mark-186&&s<=mark+18;
        double GroveAngle(){
            // The same radial cut at each end intersects the two roads at
            // different distances. Account for the shorter inside arc.
            return (S-Junction45.GroveArc-(yard?Junction45.YardLoss:0))/(yard?Junction45.InnerRadius:Junction45.PlatformRadius)
                -(Junction45.GroveCentre-Junction45.GroveArc)/Junction45.PlatformRadius;
        }
        bool GroveDeck(){
            float lateral=X-(yard?4.1f:0);
            return Math.Abs(GroveAngle())<=.29&&(lateral>=1.83f&&lateral<=7.83f||
                lateral<=-6.11f&&lateral>=-12.11f);
        }
        internal bool OnDeck=>Studio79!=null?X>=ServicePlan.InnerEdge&&X<=9.98f&&Deck(S,Studio79.NearestDeck(S)):last==Junction45.Grove&&S>=Junction45.GroveArc?GroveDeck():X>=ServicePlan.InnerEdge&&(
            X<=9.98f&&(Deck(S,0)||Deck(S,Line.Terminus)) ||
            forest&&X<=ServicePlan.OuterEdge&&Deck(S,ServicePlan.Halt) ||
            last>=Junction45.Kamenka&&X<=9&&S>=Junction45.Kamenka-195&&S<=Junction45.Kamenka+25 ||
            last>=Junction45.Olkhovo&&X<=9.98f&&Math.Abs(S-Junction45.OakCentre)<=102 ||
            last>=Junction45.Yelovaya&&X<=7.58f&&Math.Abs(S-Junction45.FirCentre)<=157.5f ||
            coast&&X<=8.2f&&S>=CapePlan.End-186&&S<=CapePlan.End+21);
        internal float Surface{
            get{
                if(OnDeck){
                    if(last==Junction45.Grove&&S>=Junction45.GroveArc){
                        // The outermost 7 of the model's 87 intervals per half are ramps.
                        float rise=(float)Math.Min(1,(.29-Math.Abs(GroveAngle()))*87/(.29*7));
                        return -.72f+rise*(ServicePlan.DeckHeight+.72f);
                    }
                    return ServicePlan.DeckHeight;
                }
                if(last>=Junction45.Kamenka&&S>=Junction45.TunnelStart&&S<=Junction45.TunnelEnd&&Math.Abs(X)>=2.82f)return .01f;
                if(last>Junction45.Kamenka&&Junction45.NearSite(S,0)&&Math.Abs(X)>1.84f)return -.41f;
                float offset=Math.Abs(X);
                if(Studio79!=null)offset=Math.Min(offset,Math.Abs(X-Studio79.Offset(S)));
                else if(coast)offset=Math.Min(offset,Math.Abs(X-MeetPlan.Offset(S)));
                return -.12f-.6f*Math.Min(1,Math.Max(0,(offset-1.6f)/2.4f));
            }
        }
        bool Clear(float s,float x){
            if(Studio79!=null&&!Studio79.ClearForWalk(s,x))return false;
            if(last>=Junction45.Kamenka&&s>=Junction45.TunnelStart-2&&s<=Junction45.TunnelEnd+2&&Math.Abs(x)>3.72f)return false;
            if(last>=Junction45.Kamenka&&Math.Abs(s-7520)<31&&x>7.5f)return false;
            if(last>Junction45.Kamenka){
                if(Math.Abs(s-Junction45.OakCentre)<110&&(x>8.54f||x< -1.98f))return false;
                if(Math.Abs(s-Junction45.FirCentre)<162&&(x>7.35f||x< -1.98f))return false;
            }
            if(x< -12||x>14||s< -335||s>last+38)return false;
            if(Math.Abs(x+4.64f)<2.06f&&(Math.Abs(s-YardEngine)<23||Tram&&Math.Abs(s-67)<17.6f))return false;
            if(s>=ParkedFrom&&s<=ParkedTo&&Math.Abs(x-ParkedOffset)<2.08f)return false;
            if(s>=tail-.55f&&s<=front+.55f&&Math.Abs(x-Axis(s))<2.08f)return false;
            return true;
        }
        internal void Move(float ds,float dx){
            int count=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(ds),Math.Abs(dx))/.12f));
            for(int i=0;i<count;i++){
                if(Clear(S+ds/count,X))S+=ds/count;
                if(Clear(S,X+dx/count))X+=dx/count;
            }
        }
    }
}
