using WinterWalk;

static void Check(bool ok,string msg)
{
    if (!ok) throw new Exception(msg);
}

// A constant plane at the given slope, with the equipment initially down the fall line.
static float Run(RideProfile p,float degrees,float v,float input,float powder,float dt)
{
    var state = new RideModel();
    float angle=degrees*MathF.PI/180, side=0;
    for (int i=0; i<MathF.Round(12/dt); i++)
    {
        state.Steer(p,0,v,input,dt);
        state.Step(p,ref v,ref side,9.81f*MathF.Sin(angle),0,MathF.Cos(angle),input,false,powder,dt);
        Check(float.IsFinite(v) && v>=0 && v<=40 && side==0,"unstable speed");
    }
    return v;
}

foreach (var p in new[]{RideProfile.Skis,RideProfile.Board})
{
    float coast=Run(p,20,5,0,0,.02f);
    Check(coast>15 && coast<30,"20 degree speed");
    Check(Run(p,20,5,1,0,.02f)>coast,"tuck");
    Check(Run(p,20,5,0,90,.02f)<coast,"powder");
    Check(Run(p,0,24,-1,0,.02f)==0,"brake");
    // a full brake holds a steep run's speed (the half-size island's Slalom and Downhill stand on 25 to 40 degrees)
    Check(Run(p,36,12,-1,0,.02f)<12,"edge brake on 36 degrees");
    Check(Run(p,30,12,-1,0,.02f)==0,"edge brake stops on 30 degrees");
    Check(MathF.Abs(coast-Run(p,20,5,0,0,.01f))<.1f,"step independence");
    var m=new RideModel();
    Check(m.Land(2,1)>m.Land(11,.4f),"landing reward");
    float v=18, side=5;
    for(int i=0;i<100;i++)
    {
        float before=v*v+side*side;
        m.Steer(p,i<50 ? .6f : -.6f,v,-1,.02f);
        m.Step(p,ref v,ref side,0,0,1,-1,false,0,.02f);
        Check(v*v+side*side<=before && MathF.Abs(m.Edge)<=1,"energy gain");
    }
    Check(m.Edge<-.9f && m.Recovery==0,"edge transition and recovery");
}
var ski=new RideModel(); var board=new RideModel();
Check(ski.Steer(RideProfile.Skis,.6f,20,0,.02f)>board.Steer(RideProfile.Board,.6f,20,0,.02f),"equipment feel");
Console.WriteLine("Ride model tests passed");
Boughs.Run(args);
IceTests.Run(args.Length > 0 && args[0] == "ice");
