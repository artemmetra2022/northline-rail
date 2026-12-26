using System;
namespace RailSim
{
    internal static class Legacy27Fixtures
    {
        // Immutable bytes from the released 0.2.7 assembly, SHA-256 of source ZIP:
        // 15b0153d45a0cf19ee84d731b791b8015f75d0287c35b85ff9e0d5f6538152c3
        static readonly string[] data={"TkxSUwcAAABHAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAABah5RQAAAIABAAAAAM3MTD/NzEw/AAAAAAAAAQAAAAAsAQAAAAAAAAAA2Z+sQwAAAAC+q75CAAAAAAAAAAAAAQB4AAFbP5Y9AQQBvejPQsACAUMAcLY+AY2ddEPdAYNDAABwPgCKAACAPwAAgD8AAAAAAACAPwAAgD/Zn6xDABDzPQH///////////////////////////////////////////////8AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////EAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////8UExMTEhISEhEREREREREQEBAQEBAQEBAQ//////8gGhgYFxcXFhYWFhUVFRUUFBQUFBMTExMTExP/////JCAfHhwcGxsaGhkZGRgYGBcXFxcWFhYWFhUV//////8nJSQjIiEgIB8eHhwcGxsbGhoaGRkZGRgYGBj/////////LSknJiUkIyIhISAgHx8eHhwcHBsbGxoa//////////////8xLCkoJiUkJCMiIiEgICAfHx4eHhz///////////////////8uLCkoJyYlJCMjIiIhISAg//////////////////////////8tKykoJyYlJSQjI////////////////////////////////zAtKykoJyb///////////8BAAAAx4Y+00YisUAAACBBAAAAAAAAAACtAAAAAABi6J5b","TkxSUwcAAABHAAAAAAAAAAIAAAAAAAAAAAAAAAAAAAAABah5RQAAAIABAAAAAM3MTD/NzEw/AAAAAAAAAQAAAAAsAQAAAAAAAAAA6Ja1QwAAAAC+q75CAAAAAAAAAAAAAQB4AAHB20g+AQQBvejPQsACAUMAcLY+AY2ddEPdAYNDAABwPgCKAACAPwAAgD8AAAAAAACAPwAAgD/olrVD4OxgPwH///////////////////////////////////////////////8HBwcICAgICAgICAkJCQkJCQkJCQkJCgr/////////AgECAgIDAwMDBAQEBAQEBQUFBQUFBQYGBv////////8AAAAAAAAAAAAAAAABAQEBAgICAgIDAwMD//////8qJCIiIQAAAAAAAAAAAAAAAAAAAAAAAAAAAAH/////LSopKCcnJSUkJCMjIyIiIiEAAAAAAAAAAAAA//////8xLy4tLCsqKSkoKCcnJSUlJCQkIyMjIiIiIiL/////////NzMxMC8uLSwrKyopKSgoKCcnJSUlJSQk//////////////87NjMxMC8uLS0sKysqKikpKSgoKCf///////////////////84NjMyMTAvLi0tLCwrKyoq//////////////////////////83NTMyMTAvLi4tLf///////////////////////////////zo3NTMyMTD///////////8BAQEAx2YbbeBusEAAACBBAAAAAAAAAAAuBAAAHR3HmNCI"};
        internal static void Verify()
        {
            for(int i=0;i<2;i++){
                byte[] original=Convert.FromBase64String(data[i]);
                if(RunCodec.Decode(original,71,1+i,out var r,out var v)!=DecodeStatus.Good||v!=7||!Trip.TryRestore(r.Trip,out var t)
                 ||t.Journey!=JourneyId.Meet707||!r.View.Ultra||r.View.FrameCap!=120||r.View.Weather.Glass==null||r.View.Weather.Choice.Hour!=DayPart.Night
                 ||(i==0?(!t.Red||t.Traffic.WaitTicks!=173):(!t.Red||t.Traffic.EastThrow!=29))
                 ||Convert.ToBase64String(RunCodec.Encode(r,71,1+i,7))!=data[i])throw new InvalidOperationException("Released 0.2.7 dispatch checkpoint "+i);
            }
            Console.WriteLine("PASS: 2 golden binary files from released 0.2.7: rainy №707 blocked 173 ticks and point motor halfway (29/60 ticks); byte-identical v7 codec roundtrip.");
        }
    }
}
