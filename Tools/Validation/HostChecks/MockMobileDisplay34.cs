namespace RailSim{
 // Fake native Window boundary. Actual backend and asynchronous Android policy have separate checks.
 internal sealed class MobileDisplay {
  public MobileDisplayState34 State=new MobileDisplayState34(60,DisplayRequestStatus34.Unavailable);
  public int Attempts;public void Apply(int cap){Attempts++;UnityEngine.Application.targetFrameRate=cap;State=new MobileDisplayState34(cap,DisplayRequestStatus34.Pending);}
  public void Poll(){}public void Dispose(){}public void SetForeground(bool visible){}
 }
}
